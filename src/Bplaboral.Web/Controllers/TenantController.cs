using Bplaboral.Application.Authorization;
using Bplaboral.Application.Tenancy;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Minimal authenticated endpoint used by Slice 1 to expose the resolved tenant context and
/// an antiforgery token. It returns no personal data and no tenant names.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
[Route("api/tenant")]
public sealed class TenantController : ControllerBase
{
    [HttpGet("context")]
    public IActionResult Context([FromServices] ITenantContextAccessor tenantContextAccessor)
    {
        ITenantContext tenant = tenantContextAccessor.Current;
        return this.Ok(new
        {
            tenantId = tenant.TenantId,
            kind = tenant.Kind?.ToString(),
            isPlatformAdmin = tenant.IsPlatformAdmin,
        });
    }

    [HttpGet("antiforgery")]
    public IActionResult Antiforgery([FromServices] IAntiforgery antiforgery)
    {
        AntiforgeryTokenSet tokens = antiforgery.GetAndStoreTokens(this.HttpContext);
        return this.Ok(new { token = tokens.RequestToken });
    }

    /// <summary>State-changing endpoint used to prove global antiforgery enforcement.</summary>
    [HttpPost("heartbeat")]
    public IActionResult Heartbeat()
    {
        return this.NoContent();
    }
}