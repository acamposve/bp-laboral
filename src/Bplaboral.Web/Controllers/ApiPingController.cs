using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// F0 contract anchor (ADR 0003): a single synthetic, unauthenticated endpoint that anchors
/// the /api/v1 OpenAPI document so the SPA's TypeScript client types can be generated.
/// It carries no business behavior and returns no real data (A-002).
/// </summary>
[ApiController]
[Route("api/v1/ping")]
public sealed class ApiPingController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Ping()
    {
        return Ok(new { status = "ok" });
    }
}