using Bplaboral.Application.Departments;
using Bplaboral.Application.Identity;
using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Users;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Users;

/// <summary>
/// Tenant-scoped user administration. Self-escalation, self-deactivation, cross-tenant IDs,
/// reference tenants and demotion of the last platform administrator are rejected. An empty
/// password on update preserves the existing hash.
/// </summary>
public sealed class UserAdministrationService : IUserAdministrationService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly ICurrentUserAccessor currentUserAccessor;
    private readonly IPasswordHasher passwordHasher;
    private readonly TimeProvider timeProvider;

    public UserAdministrationService(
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

    public async Task<IReadOnlyList<UserView>> ListAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, _, _) = this.Resolve();
        if (tenantId is null)
        {
            return [];
        }

        AppUser[] users = await this.context.AppUsers
            .IgnoreQueryFilters()
            .Where(user => user.TenantId == tenantId)
            .OrderBy(user => user.Email)
            .ToArrayAsync(cancellationToken);
        return users.Select(ToView).ToArray();
    }

    public async Task<UserAdministrationResult> CreateAsync(
        long actorUserId,
        string email,
        UserRole role,
        string password,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? currentUserId, UserAdministrationResult? error) = this.Resolve();
        if (error is not null || tenantId is null || currentUserId is null)
        {
            return error ?? new UserAdministrationResult(UserAdministrationOutcome.NotAuthenticated);
        }

        if (actorUserId != currentUserId)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        if (!CanAssignRole(actor.Role, role))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (!IsValidEmail(email))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.InvalidEmail);
        }

        if (!PasswordPolicy.IsAcceptable(password))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.WeakPassword);
        }

        string normalized = email.Trim().ToLowerInvariant();
        bool duplicate = await this.context.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(user => user.NormalizedEmail == normalized, cancellationToken);
        if (duplicate)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.DuplicateEmail);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        bool isTrial = role == UserRole.Trial;
        AppUser user = AppUser.Create(
            tenantId.Value,
            email.Trim(),
            normalized,
            this.passwordHasher.Hash(password),
            role,
            isTrial,
            isTrial ? now.AddDays(AppUser.TrialDays) : null,
            requiresPasswordReset: false,
            now);

        var strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                this.context.AppUsers.Add(user);
                await this.context.SaveChangesAsync(cancellationToken);
                this.context.UserManagementAudits.Add(UserManagementAudit.Create(
                    tenantId.Value,
                    actor.Id,
                    user.Id,
                    "UserCreated",
                    null,
                    role.ToString(),
                    now));
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new UserAdministrationResult(UserAdministrationOutcome.Success, ToView(user));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new UserAdministrationResult(UserAdministrationOutcome.DuplicateEmail);
            }
        });
    }

    public async Task<UserAdministrationResult> UpdateAsync(
        long actorUserId,
        long targetUserId,
        string email,
        UserRole role,
        UserStatus status,
        string? newPassword,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? currentUserId, UserAdministrationResult? error) = this.Resolve();
        if (error is not null || tenantId is null || currentUserId is null)
        {
            return error ?? new UserAdministrationResult(UserAdministrationOutcome.NotAuthenticated);
        }

        if (actorUserId != currentUserId)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        if (!Enum.IsDefined(role) || !Enum.IsDefined(status))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.InvalidRole);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        AppUser? target = await this.LoadTargetAsync(targetUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        if (target is null)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.NotFound);
        }

        bool self = actor.Id == target.Id;
        if (self && (target.Role != role || target.Status != status))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (target.Role == UserRole.PlatformAdmin && actor.Role != UserRole.PlatformAdmin)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (!CanAssignRole(actor.Role, role))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (target.Role == UserRole.PlatformAdmin
            && (role != UserRole.PlatformAdmin || status != UserStatus.Active)
            && await this.CountActivePlatformAdminsAsync(tenantId.Value, cancellationToken) <= 1)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.LastAdministrator);
        }

        if (!IsValidEmail(email))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.InvalidEmail);
        }

        string normalized = email.Trim().ToLowerInvariant();
        bool duplicate = await this.context.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(user => user.NormalizedEmail == normalized && user.Id != target.Id, cancellationToken);
        if (duplicate)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.DuplicateEmail);
        }

        if (!string.IsNullOrEmpty(newPassword) && !PasswordPolicy.IsAcceptable(newPassword))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.WeakPassword);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        string? oldRole = null;
        string? oldStatus = null;
        if (target.Role != role)
        {
            oldRole = target.Role.ToString();
            target.ChangeRole(role, now);
        }

        if (target.Status != status)
        {
            oldStatus = target.Status.ToString();
            if (status == UserStatus.Active)
            {
                target.Activate(now);
            }
            else
            {
                target.Deactivate(now);
            }
        }

        bool emailChanged = !string.Equals(target.NormalizedEmail, normalized, StringComparison.Ordinal);
        if (emailChanged)
        {
            target.ChangeEmail(email.Trim(), normalized, now);
        }

        if (!string.IsNullOrEmpty(newPassword))
        {
            target.ReplacePasswordHash(this.passwordHasher.Hash(newPassword), now);
        }

        if (oldRole is not null)
        {
            this.context.UserManagementAudits.Add(UserManagementAudit.Create(
                tenantId.Value, actor.Id, target.Id, "RoleChanged", oldRole, role.ToString(), now));
        }

        if (oldStatus is not null)
        {
            this.context.UserManagementAudits.Add(UserManagementAudit.Create(
                tenantId.Value, actor.Id, target.Id, "StatusChanged", oldStatus, status.ToString(), now));
        }

        if (emailChanged)
        {
            this.context.UserManagementAudits.Add(UserManagementAudit.Create(
                tenantId.Value, actor.Id, target.Id, "EmailChanged", null, null, now));
        }

        if (!string.IsNullOrEmpty(newPassword))
        {
            this.context.UserManagementAudits.Add(UserManagementAudit.Create(
                tenantId.Value, actor.Id, target.Id, "PasswordReset", null, null, now));
        }

        await this.context.SaveChangesAsync(cancellationToken);
        return new UserAdministrationResult(UserAdministrationOutcome.Success, ToView(target));
    }

    public async Task<UserAdministrationResult> DeactivateAsync(
        long actorUserId,
        long targetUserId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? currentUserId, UserAdministrationResult? error) = this.Resolve();
        if (error is not null || tenantId is null || currentUserId is null)
        {
            return error ?? new UserAdministrationResult(UserAdministrationOutcome.NotAuthenticated);
        }

        if (actorUserId != currentUserId)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        if (actorUserId == targetUserId)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        AppUser? target = await this.LoadTargetAsync(targetUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.UserNotInTenant);
        }

        if (target is null)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.NotFound);
        }

        if (target.Role == UserRole.PlatformAdmin && actor.Role != UserRole.PlatformAdmin)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (!CanManageTarget(actor.Role, target.Role))
        {
            return new UserAdministrationResult(UserAdministrationOutcome.Forbidden);
        }

        if (target.Role == UserRole.PlatformAdmin
            && await this.CountActivePlatformAdminsAsync(tenantId.Value, cancellationToken) <= 1)
        {
            return new UserAdministrationResult(UserAdministrationOutcome.LastAdministrator);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        target.Deactivate(now);
        this.context.UserManagementAudits.Add(UserManagementAudit.Create(
            tenantId.Value,
            actor.Id,
            target.Id,
            "UserDeactivated",
            UserStatus.Active.ToString(),
            UserStatus.Inactive.ToString(),
            now));
        await this.context.SaveChangesAsync(cancellationToken);
        return new UserAdministrationResult(UserAdministrationOutcome.Success, ToView(target));
    }

    private (long? TenantId, long? UserId, UserAdministrationResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null || this.currentUserAccessor.UserId is null)
        {
            return (null, null, new UserAdministrationResult(UserAdministrationOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, null, new UserAdministrationResult(UserAdministrationOutcome.ReferenceTenant));
        }

        return (current.TenantId, this.currentUserAccessor.UserId, null);
    }

    private async Task<AppUser?> LoadActorAsync(long actorUserId, long tenantId, CancellationToken cancellationToken)
    {
        AppUser? actor = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == actorUserId && candidate.TenantId == tenantId,
                cancellationToken);
        return actor is { Status: UserStatus.Active } ? actor : null;
    }

    private async Task<AppUser?> LoadTargetAsync(long targetUserId, long tenantId, CancellationToken cancellationToken)
    {
        return await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == targetUserId && candidate.TenantId == tenantId,
                cancellationToken);
    }

    private async Task<int> CountActivePlatformAdminsAsync(long tenantId, CancellationToken cancellationToken)
    {
        return await this.context.AppUsers
            .IgnoreQueryFilters()
            .CountAsync(
                user => user.TenantId == tenantId
                    && user.Role == UserRole.PlatformAdmin
                    && user.Status == UserStatus.Active,
                cancellationToken);
    }

    private static bool CanManageTarget(UserRole actorRole, UserRole targetRole)
    {
        return actorRole switch
        {
            UserRole.PlatformAdmin => true,
            // H-3: tenant administrators manage their tenant's staff but never a platform admin.
            UserRole.TenantAdmin => targetRole is UserRole.Trial or UserRole.Customer or UserRole.TenantAdmin,
            UserRole.Customer => targetRole is UserRole.Trial or UserRole.Customer,
            _ => false,
        };
    }

    private static bool CanAssignRole(UserRole actorRole, UserRole role)
    {
        return actorRole switch
        {
            UserRole.PlatformAdmin => role is UserRole.Trial or UserRole.Customer or UserRole.PlatformAdmin or UserRole.TenantAdmin,
            // H-3: tenant administrators can staff their tenant but cannot mint other
            // tenant administrators or platform roles.
            UserRole.TenantAdmin => role is UserRole.Trial or UserRole.Customer,
            UserRole.Customer => role is UserRole.Trial or UserRole.Customer,
            _ => false,
        };
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 320)
        {
            return false;
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static UserView ToView(AppUser user)
    {
        return new UserView(user.Id, user.Email, user.Role, user.Status, user.IsTrial, user.TrialEndsAtUtc);
    }
}