using System.Security.Claims;

using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Web.Security;

/// <summary>
/// Reads tenant identity exclusively from the authenticated <see cref="ClaimsPrincipal"/>.
/// Missing or malformed claims yield an unresolved context; policies then deny access.
/// </summary>
public sealed class HttpTenantContextAccessor : ITenantContextAccessor
{
    private readonly IHttpContextAccessor httpContextAccessor;

    public HttpTenantContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;
    }

    public ITenantContext Current
    {
        get
        {
            ClaimsPrincipal? principal = this.httpContextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true)
            {
                return TenantContext.Anonymous;
            }

            bool isPlatformAdmin = principal.IsInRole(TenantClaimTypes.PlatformAdminRole)
                || principal.HasClaim(TenantClaimTypes.PlatformAdminClaim, "true");

            string? idValue = principal.FindFirstValue(TenantClaimTypes.TenantId);
            long? tenantId = long.TryParse(idValue, out long parsed) && parsed > 0 ? parsed : null;

            string? kindValue = principal.FindFirstValue(TenantClaimTypes.TenantKind);
            TenantKind? kind = Enum.TryParse(kindValue, ignoreCase: true, out TenantKind parsedKind)
                && Enum.IsDefined(parsedKind)
                ? parsedKind
                : null;

            return new TenantContext(
                IsAuthenticated: true,
                IsPlatformAdmin: isPlatformAdmin,
                TenantId: tenantId,
                Kind: kind);
        }
    }
}