using Bplaboral.Application.Authorization;

using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>Administrative endpoint for reference/test data. Customer principals are forbidden.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.ReferenceDataRead)]
[Route("api/reference")]
public sealed class ReferenceDataController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return this.Ok(new { status = "reference-admin" });
    }
}