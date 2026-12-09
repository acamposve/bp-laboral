using Bplaboral.Application.Authorization;

using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>Customer-only endpoint; reference/test principals are forbidden.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.CustomerTenant)]
[Route("api/customer")]
public sealed class CustomerController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return this.Ok(new { status = "customer" });
    }
}