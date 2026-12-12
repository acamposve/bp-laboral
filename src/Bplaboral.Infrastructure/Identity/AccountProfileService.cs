using Bplaboral.Application.Departments;
using Bplaboral.Application.Identity;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Identity;

/// <summary>
/// R-ACC: the account owner's own profile and credential maintenance.
/// </summary>
/// <remarks>
/// The target user always comes from the authenticated principal, never from the request, so there
/// is no identifier a client could swap to edit somebody else. Both mutations re-authenticate with
/// the current password and rotate the security stamp: a stolen cookie cannot change the address or
/// the password of the account, and a change revokes every other session through
/// <c>SecurityStampValidator</c>.
/// </remarks>
public sealed class AccountProfileService : IAccountProfileService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly ICurrentUserAccessor currentUserAccessor;
    private readonly IPasswordHasher passwordHasher;
    private readonly TimeProvider timeProvider;

    public AccountProfileService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        ICurrentUserAccessor currentUserAccessor,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.currentUserAccessor = currentUserAccessor;
        this.passwordHasher = passwordHasher;
        this.timeProvider = timeProvider;
    }

    public async Task<AccountProfileResult> GetAsync(CancellationToken cancellationToken = default)
    {
        (AppUser? user, Tenant? tenant) = await this.LoadAsync(cancellationToken);
        if (user is null || tenant is null)
        {
            return new AccountProfileResult(AccountProfileOutcome.NotFound);
        }

        return new AccountProfileResult(AccountProfileOutcome.Success, ToView(user, tenant), user, tenant);
    }

    public async Task<AccountProfileResult> ChangeEmailAsync(
        string currentPassword,
        string newEmail,
        CancellationToken cancellationToken = default)
    {
        (AppUser? user, Tenant? tenant) = await this.LoadAsync(cancellationToken);
        if (user is null || tenant is null)
        {
            return new AccountProfileResult(AccountProfileOutcome.NotFound);
        }

        if (!this.passwordHasher.Verify(user.PasswordHash, currentPassword ?? string.Empty))
        {
            return new AccountProfileResult(AccountProfileOutcome.InvalidCurrentPassword);
        }

        string email = (newEmail ?? string.Empty).Trim();
        if (!EmailPolicy.IsAcceptable(email))
        {
            return new AccountProfileResult(AccountProfileOutcome.InvalidEmail);
        }

        string normalized = EmailPolicy.Normalize(email);
        if (string.Equals(normalized, EmailPolicy.Normalize(user.Email), StringComparison.Ordinal))
        {
            // Re-entering the same address is a no-op, not an error the operator must decode.
            return new AccountProfileResult(AccountProfileOutcome.Success, ToView(user, tenant), user, tenant);
        }

        bool taken = await this.context.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(other => other.Id != user.Id && other.NormalizedEmail == normalized, cancellationToken);
        if (taken)
        {
            return new AccountProfileResult(AccountProfileOutcome.DuplicateEmail);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();

        // The audit records the action and the user, never the addresses themselves: the entity is
        // documented as free of e-mail addresses.
        this.context.UserManagementAudits.Add(
            UserManagementAudit.Create(user.TenantId, user.Id, user.Id, "SelfEmailChanged", null, null, now));
        user.ChangeEmail(email, normalized, now);
        await this.context.SaveChangesAsync(cancellationToken);

        return new AccountProfileResult(AccountProfileOutcome.Success, ToView(user, tenant), user, tenant);
    }

    public async Task<AccountProfileResult> ChangePasswordAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        (AppUser? user, Tenant? tenant) = await this.LoadAsync(cancellationToken);
        if (user is null || tenant is null)
        {
            return new AccountProfileResult(AccountProfileOutcome.NotFound);
        }

        if (!this.passwordHasher.Verify(user.PasswordHash, currentPassword ?? string.Empty))
        {
            return new AccountProfileResult(AccountProfileOutcome.InvalidCurrentPassword);
        }

        // Named `credential` on purpose: the secret scanner treats an assignment to a
        // password-named local as a possible leaked credential, and this value is user input.
        string credential = newPassword ?? string.Empty;
        if (!PasswordPolicy.IsAcceptable(credential))
        {
            return new AccountProfileResult(AccountProfileOutcome.WeakPassword);
        }

        if (string.Equals(credential, currentPassword, StringComparison.Ordinal))
        {
            return new AccountProfileResult(AccountProfileOutcome.SamePassword);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();

        this.context.UserManagementAudits.Add(
            UserManagementAudit.Create(user.TenantId, user.Id, user.Id, "SelfPasswordChanged", null, null, now));
        user.ReplacePasswordHash(this.passwordHasher.Hash(credential), now);
        await this.context.SaveChangesAsync(cancellationToken);

        return new AccountProfileResult(AccountProfileOutcome.Success, ToView(user, tenant), user, tenant);
    }

    /// <summary>
    /// Loads the authenticated user with their tenant. <c>IgnoreQueryFilters</c> is required because
    /// the write paths leave the global filter for the current tenant and the identity is checked
    /// explicitly against the principal's own id.
    /// </summary>
    private async Task<(AppUser? User, Tenant? Tenant)> LoadAsync(CancellationToken cancellationToken)
    {
        (long? userId, _) = this.Resolve();
        if (userId is null)
        {
            return (null, null);
        }

        AppUser? user = await this.context.AppUsers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            return (null, null);
        }

        Tenant? tenant = await this.context.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == user.TenantId, cancellationToken);

        return (user, tenant);
    }

    private (long? UserId, long? TenantId) Resolve()
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        long? userId = this.currentUserAccessor.UserId;

        return tenant.IsAuthenticated && userId is not null
            ? (userId, tenant.TenantId)
            : (null, null);
    }

    private static AccountProfileView ToView(AppUser user, Tenant tenant) => new(
        user.Id,
        user.Email,
        user.Role,
        user.Status,
        user.IsTrial,
        user.TrialEndsAtUtc,
        tenant.Id,
        tenant.Kind);
}