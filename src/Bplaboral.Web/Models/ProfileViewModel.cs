namespace Bplaboral.Web.Models;

/// <summary>Read-only profile screen data, taken from the authenticated principal's claims.</summary>
public sealed class ProfileViewModel
{
    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string TenantName { get; set; } = string.Empty;

    public string TenantKind { get; set; } = string.Empty;
}