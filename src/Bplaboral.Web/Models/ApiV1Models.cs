using System.ComponentModel.DataAnnotations;

namespace Bplaboral.Web.Models;

public sealed class ApiSignInRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Trial registration of the React sign-up screen. It carries no tenant, role or trial length: the
/// server decides those (30-day trial, least-privilege claims), so the client cannot ask for more.
/// </summary>
public sealed class ApiRegisterRequest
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