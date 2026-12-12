using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Web.Models;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>Read-only effective identity, permissions and server-resolved tenant context.</summary>
[ApiController]
[Route("api/v1/session")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1SessionController : ControllerBase
{
    private readonly IAntiforgery antiforgery;

    public ApiV1SessionController(IAntiforgery antiforgery)
    {
        this.antiforgery = antiforgery;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiSessionView), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return this.Ok(BuildSession(this.HttpContext, this.antiforgery));
    }

    [HttpGet("tenant")]
    [ProducesResponseType(typeof(ApiTenantView), StatusCodes.Status200OK)]
    public IActionResult Tenant()
    {
        ApiSessionView session = BuildSession(this.HttpContext, this.antiforgery);
        return this.Ok(session.Tenant);
    }

    internal static ApiSessionView BuildSession(HttpContext context, IAntiforgery antiforgery)
    {
        ClaimsPrincipal user = context.User;
        string[] permissions = user.FindAll(TenantClaimTypes.Permission)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        string[] roles = user.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        long.TryParse(
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long userId);
        long? tenantId = long.TryParse(
            user.FindFirstValue(TenantClaimTypes.TenantId),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long parsedTenant)
            ? parsedTenant
            : null;
        string? kind = user.FindFirstValue(TenantClaimTypes.TenantKind);
        bool isPlatformAdmin = user.IsInRole(TenantClaimTypes.PlatformAdminRole);
        bool isReference = string.Equals(kind, "ReferenceTest", StringComparison.Ordinal);
        string token = antiforgery.GetAndStoreTokens(context).RequestToken ?? string.Empty;

        return new ApiSessionView(
            new ApiIdentityView(userId, userId.ToString(System.Globalization.CultureInfo.InvariantCulture), roles),
            new ApiTenantView(tenantId, kind, isPlatformAdmin, isReference, isReference),
            permissions,
            token);
    }
}