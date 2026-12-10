using Bplaboral.Application.Authorization;
using Bplaboral.Application.Jobs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// T2-05: job (cargo) administration screens. Reads require Jobs.Read; mutations require
/// Jobs.Manage and are antiforgery-protected. All views and messages are in Spanish.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.JobsRead)]
public sealed class JobsController : Controller
{
    private readonly IServiceProvider services;

    public JobsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("cargos")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<JobAdminView> jobs = await service.ListAsync(cancellationToken);
        return this.View(jobs);
    }

    [HttpPost("cargos/crear")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] long departmentId,
        [FromForm] string name,
        [FromForm] int? score,
        [FromForm] string? grade,
        CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminResult result = await service.CreateAsync(departmentId, name, score, grade, cancellationToken);
        return result.Outcome switch
        {
            JobAdminOutcome.Success => this.RedirectToAction(nameof(this.Index)),
            JobAdminOutcome.NotFound => this.RedirectToActionWithError("El departamento indicado no existe."),
            JobAdminOutcome.DepartmentInactive => this.RedirectToActionWithError("El departamento está inactivo; actívalo antes de crear cargos."),
            JobAdminOutcome.DuplicateName => this.RedirectToActionWithError("Ya existe un cargo con ese nombre en el departamento."),
            JobAdminOutcome.InvalidScore => this.RedirectToActionWithError("La puntuación debe ser cero o positiva."),
            JobAdminOutcome.InvalidGrade => this.RedirectToActionWithError("El grado no puede superar 20 caracteres."),
            _ => this.RedirectToActionWithError("Nombre de cargo inválido."),
        };
    }

    [HttpPost("cargos/{jobId:long}/renombrar")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(long jobId, [FromForm] string name, CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminResult result = await service.RenameAsync(jobId, name, cancellationToken);
        return result.Outcome switch
        {
            JobAdminOutcome.Success => this.RedirectToAction(nameof(this.Index)),
            JobAdminOutcome.NotFound => this.RedirectToActionWithError("El cargo no existe."),
            JobAdminOutcome.DuplicateName => this.RedirectToActionWithError("Ya existe un cargo con ese nombre en el departamento."),
            _ => this.RedirectToActionWithError("Nombre de cargo inválido."),
        };
    }

    [HttpPost("cargos/{jobId:long}/puntuacion")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignScore(long jobId, [FromForm] int? score, CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminResult result = await service.AssignScoreAsync(jobId, score, cancellationToken);
        return result.Outcome switch
        {
            JobAdminOutcome.Success => this.RedirectToAction(nameof(this.Index)),
            JobAdminOutcome.NotFound => this.RedirectToActionWithError("El cargo no existe."),
            _ => this.RedirectToActionWithError("La puntuación debe ser cero o positiva."),
        };
    }

    [HttpPost("cargos/{jobId:long}/grado")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignGrade(long jobId, [FromForm] string? grade, CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminResult result = await service.AssignGradeAsync(jobId, grade, cancellationToken);
        return result.Outcome switch
        {
            JobAdminOutcome.Success => this.RedirectToAction(nameof(this.Index)),
            JobAdminOutcome.NotFound => this.RedirectToActionWithError("El cargo no existe."),
            _ => this.RedirectToActionWithError("El grado no puede superar 20 caracteres."),
        };
    }

    [HttpPost("cargos/{jobId:long}/desactivar")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long jobId, CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminResult result = await service.DeactivateAsync(jobId, cancellationToken);
        return result.Outcome == JobAdminOutcome.Success
            ? this.RedirectToAction(nameof(this.Index))
            : this.RedirectToActionWithError("El cargo no existe.");
    }

    private IActionResult RedirectToActionWithError(string message)
    {
        this.TempData["JobsMessage"] = message;
        return this.RedirectToAction(nameof(this.Index));
    }
}