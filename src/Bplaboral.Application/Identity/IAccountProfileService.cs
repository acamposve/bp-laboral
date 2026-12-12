using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Application.Identity;

/// <summary>
/// R-ACC (owner-approved 2026-08-12 in this turn): the account owner's own profile and credential
/// maintenance. Every mutation is scoped to the authenticated user — the caller supplies no user
/// identifier — and a credential change always requires the current password, so a hijacked session
/// cannot silently lock the owner out.
/// </summary>
public sealed record AccountProfileView(
    long UserId,
    string Email,
    UserRole Role,
    UserStatus Status,
    bool IsTrial,
    DateTimeOffset? TrialEndsAtUtc,
    long TenantId,
    TenantKind TenantKind);

public enum AccountProfileOutcome
{
    Success = 0,
    NotFound = 1,
    InvalidEmail = 2,
    DuplicateEmail = 3,
    InvalidCurrentPassword = 4,
    WeakPassword = 5,
    SamePassword = 6,
    NotAuthenticated = 7,
}

/// <summary>
/// Answer of the use case. <paramref name="User"/> and <paramref name="Tenant"/> travel with a
/// successful change so the caller can re-issue the authentication ticket without reaching into
/// persistence — the same shape as <see cref="LoginResult"/>.
/// </summary>
public sealed record AccountProfileResult(
    AccountProfileOutcome Outcome,
    AccountProfileView? Profile = null,
    AppUser? User = null,
    Tenant? Tenant = null);

public interface IAccountProfileService
{
    /// <summary>The profile of the authenticated user, including the tenant they are operating in.</summary>
    Task<AccountProfileResult> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the owner's e-mail address after re-authenticating with the current password. The
    /// security stamp rotates, so every other session issued before the change is revoked.
    /// </summary>
    Task<AccountProfileResult> ChangeEmailAsync(
        string currentPassword,
        string newEmail,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the owner's password after verifying the current one. The security stamp rotates,
    /// which revokes every other session; the caller re-issues the current session on success.
    /// </summary>
    Task<AccountProfileResult> ChangePasswordAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);
}