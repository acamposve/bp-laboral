using Bplaboral.Application.Authorization;
using Bplaboral.Application.Jobs;
using Bplaboral.Domain.Departments;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// T2-07: job-description editor. Reads require Jobs.Read; mutations require Jobs.Manage and
/// are antiforgery-protected. Admin/workshop forms render only the relevant sections; all
/// text is plain (Razor encodes it, no HTML injection).
/// </summary>
[Authorize(Policy = AuthorizationPolicies.JobsRead)]
public sealed class JobDescriptionsController : Controller
{
    private readonly IServiceProvider services;

    public JobDescriptionsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("cargos/{jobId:long}/descripcion")]
    public async Task<IActionResult> Edit(long jobId, CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobDescriptionView? description = await service.GetAsync(jobId, cancellationToken);
        if (description is null)
        {
            return this.NotFound();
        }

        return this.View(description);
    }

    [HttpPost("cargos/{jobId:long}/descripcion/seccion")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSection(long jobId, [FromForm] int section, [FromForm] List<string> texts, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(JobDescriptionSection), section))
        {
            return this.RedirectToJobNotFound(jobId);
        }

        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobDescriptionResult result = await service.SaveSectionAsync(
            jobId,
            (JobDescriptionSection)section,
            texts,
            cancellationToken);
        return result.Outcome switch
        {
            JobDescriptionOutcome.Success => this.RedirectToAction(nameof(this.Edit), new { jobId }),
            JobDescriptionOutcome.JobNotFound => this.RedirectToJobNotFound(jobId),
            JobDescriptionOutcome.TooManyItems => this.RedirectWithError(jobId, "Demasiados elementos en la sección."),
            JobDescriptionOutcome.InvalidText => this.RedirectWithError(jobId, $"Cada elemento no puede superar {JobDescriptionItem.MaxTextLength} caracteres."),
            _ => this.RedirectWithError(jobId, "Sección inválida."),
        };
    }

    [HttpPost("cargos/{jobId:long}/descripcion/completar")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkComplete(long jobId, CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobDescriptionResult result = await service.MarkCompleteAsync(jobId, cancellationToken);
        return result.Outcome switch
        {
            JobDescriptionOutcome.Success => this.RedirectToAction(nameof(this.Edit), new { jobId }),
            JobDescriptionOutcome.MissingRequired => this.RedirectWithError(jobId, "Faltan secciones obligatorias antes de marcar como completa."),
            _ => this.RedirectToJobNotFound(jobId),
        };
    }

    [HttpPost("cargos/{jobId:long}/descripcion/borrador")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkDraft(long jobId, CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobDescriptionResult result = await service.MarkDraftAsync(jobId, cancellationToken);
        return result.Outcome == JobDescriptionOutcome.Success
            ? this.RedirectToAction(nameof(this.Edit), new { jobId })
            : this.RedirectToJobNotFound(jobId);
    }

    private IActionResult RedirectToJobNotFound(long jobId)
    {
        this.TempData["JobDescriptionMessage"] = "El cargo no existe.";
        return this.RedirectToAction(nameof(this.Edit), new { jobId });
    }

    private IActionResult RedirectWithError(long jobId, string message)
    {
        this.TempData["JobDescriptionMessage"] = message;
        return this.RedirectToAction(nameof(this.Edit), new { jobId });
    }
}