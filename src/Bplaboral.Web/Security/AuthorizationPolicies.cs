namespace Bplaboral.Web.Security;

/// <summary>Claim and role names issued by the identity layer (T1-05) after login.</summary>
public static class TenantClaimTypes
{
    public const string TenantId = "tenant_id";
    public const string TenantKind = "tenant_kind";
    public const string PlatformAdminRole = "PlatformAdmin";
    public const string PlatformAdminClaim = "platform_admin";
}

/// <summary>Canonical policy names for Slice 1 and later slices.</summary>
public static class AuthorizationPolicies
{
    public const string PlatformReferenceDataRead = "Platform.ReferenceData.Read";
    public const string CustomerTenant = "Tenant.Customer";
}