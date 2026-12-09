namespace Bplaboral.Web.Security;

/// <summary>Claim and role names issued by the identity layer (T1-05) after login.</summary>
public static class TenantClaimTypes
{
    public const string TenantId = "tenant_id";
    public const string TenantKind = "tenant_kind";
    public const string Permission = "permission";
    public const string PlatformAdminRole = "PlatformAdmin";
    public const string PlatformAdminClaim = "platform_admin";
}