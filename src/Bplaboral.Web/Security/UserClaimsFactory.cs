using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Web.Security;

/// <summary>
/// Builds the authenticated principal. Trial users receive only profile permissions; the
/// platform administrator receives the explicit permission claims for Slice 1 policies plus
/// the administrator role. No role grants an ordinary permission implicitly.
/// </summary>
public static class UserClaimsFactory
{
    public const string SessionIdClaim = "session_id";

    public const string SecurityStampClaim = "security_stamp";

    public static ClaimsPrincipal Create(AppUser user, Tenant tenant, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(tenant);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(TenantClaimTypes.TenantId, tenant.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(TenantClaimTypes.TenantKind, tenant.Kind.ToString()),
            new(SessionIdClaim, Guid.NewGuid().ToString("N")),
            new(SecurityStampClaim, user.SecurityStamp.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("auth_time", now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)),
        };

        if (user.Role == UserRole.PlatformAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
            foreach (PolicyDefinition policy in PolicyCatalog.All.Where(policy => !policy.PlatformAdminOnly))
            {
                claims.Add(new Claim(TenantClaimTypes.Permission, policy.Name));
            }
        }
        else if (user.Role == UserRole.TenantAdmin)
        {
            // H-3: tenant administrators operate their own tenant (users, departments,
            // documents, links, glossary, catalogs) with the tenant-scoped grants of the
            // signed D-07 catalog. They never receive the platform-admin role claim, so
            // PlatformAdmin keeps a single source of truth and reference data stays closed.
            foreach (PolicyDefinition policy in PolicyCatalog.All.Where(policy => !policy.PlatformAdminOnly))
            {
                claims.Add(new Claim(TenantClaimTypes.Permission, policy.Name));
            }
        }
        else
        {
            // Least privilege: trial and ordinary customer users can only manage their profile
            // until a later slice grants explicit company/catalog permissions.
            claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ProfileRead));
            claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ProfileUpdate));
            claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesCreate));
            claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesRead));
            claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesUpdate));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "BplaboralCookie"));
    }
}