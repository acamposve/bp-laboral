using System.ComponentModel.DataAnnotations;

namespace Bplaboral.Web.Models;

public sealed class ApiSignInRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Password { get; set; } = string.Empty;
}

public sealed record ApiIdentityView(
    long UserId,
    string DisplayName,
    IReadOnlyList<string> Roles);

public sealed record ApiTenantView(
    long? TenantId,
    string? Kind,
    bool IsPlatformAdmin,
    bool IsReference,
    bool IsReadOnly);

public sealed record ApiSessionView(
    ApiIdentityView Identity,
    ApiTenantView Tenant,
    IReadOnlyList<string> Permissions,
    string CsrfToken);

public sealed record ApiCsrfView(string Token);

public sealed record ApiSignOutView(string CsrfToken);