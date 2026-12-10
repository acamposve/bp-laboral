using Bplaboral.Application.Authorization;
using Bplaboral.Application.Departments;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Read-only organizational chart (departments + jobs + reporting lines) for one tenant.
/// Requires Jobs.Read; no mutation, no formulas — structure only.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.JobsRead)]
public sealed class OrganizationController : Controller
{
    private readonly IServiceProvider services;

    public OrganizationController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("organigrama")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IOrganizationChartService? service = this.services.GetService<IOrganizationChartService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        OrganizationChartView chart = await service.GetAsync(cancellationToken);
        return this.View(chart);
    }
}