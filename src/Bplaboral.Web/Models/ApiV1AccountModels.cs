namespace Bplaboral.Web.Models;

/// <summary>
/// R-ACC: the authenticated user's own profile. It carries no tenant-editable data and no secret:
/// the password hash never leaves the server, and the view is the same one the session exposes.
/// </summary>
public sealed record ApiAccountProfileView(
    long UserId,
    string Email,
    string Role,
    string Status,
    bool IsTrial,
    string? TrialEndsAtUtc,
    long TenantId,
    string TenantKind);

public sealed record ApiAccountEmailRequest(string CurrentPassword, string Email);

public sealed record ApiAccountPasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>
/// Answer of a credential change: the renewed antiforgery token, because a successful change
/// rotates the security stamp and the current session is re-issued with a fresh ticket.
/// </summary>
public sealed record ApiAccountCredentialChanged(ApiAccountProfileView Profile, string CsrfToken);