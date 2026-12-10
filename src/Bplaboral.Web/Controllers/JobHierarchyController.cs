using Bplaboral.Application.Authorization;
using Bplaboral.Application.Jobs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Reporting-line editor for jobs (cargos). Reads require Jobs.Read; the mutation requires
/// Jobs.Manage and is antiforgery-protected. All messages in Spanish.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.JobsRead)]
public sealed class JobHierarchyController : Controller
{
    private readonly IServiceProvider services;

    public JobHierarchyController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("cargos/{jobId:long}/jerarquia")]
    public async Task<IActionResult> Edit(long jobId, CancellationToken cancellationToken)
    {
        IJobHierarchyService? service = this.services.GetService<IJobHierarchyService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobHierarchyView? view = await service.GetAsync(jobId, cancellationToken);
        if (view is null)
        {
            return this.NotFound();
        }

        return this.View(view);
    }

    [HttpPost("cargos/{jobId:long}/jerarquia")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(long jobId, [FromForm] long? parentJobId, CancellationToken cancellationToken)
    {
        IJobHierarchyService? service = this.services.GetService<IJobHierarchyService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobHierarchyResult result = await service.AssignAsync(jobId, parentJobId, cancellationToken);
        return result.Outcome switch
        {
            JobHierarchyOutcome.Success => this.RedirectToAction(nameof(this.Edit), new { jobId }),
            JobHierarchyOutcome.JobNotFound => this.RedirectWithError(jobId, "El cargo no existe."),
            JobHierarchyOutcome.ParentNotFound => this.RedirectWithError(jobId, "El cargo seleccionado no existe en este tenant."),
            JobHierarchyOutcome.SelfReference => this.RedirectWithError(jobId, "Un cargo no puede reportarse a sí mismo."),
            _ => this.RedirectWithError(jobId, "La asignación crearía un ciclo en la jerarquía."),
        };
    }

    private IActionResult RedirectWithError(long jobId, string message)
    {
        this.TempData["JobHierarchyMessage"] = message;
        return this.RedirectToAction(nameof(this.Edit), new { jobId });
    }
}