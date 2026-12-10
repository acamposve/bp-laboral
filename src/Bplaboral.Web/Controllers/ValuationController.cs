using System.Globalization;
using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Jobs;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// T2-09/T2-10: detailed and direct valuation screens. Score is computed in server; grade is
/// derived from the company/category scale; acreditacion is independent.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.ValuationRead)]
public sealed class ValuationController : Controller
{
    private readonly IServiceProvider services;

    public ValuationController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("valoracion")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IJobAdminService? jobs = this.services.GetService<IJobAdminService>();
        if (jobs is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<JobAdminView> rows = await jobs.ListAsync(cancellationToken);
        return this.View(rows);
    }

    [HttpGet("valoracion/{jobRoleId:long}")]
    public async Task<IActionResult> Edit(long jobRoleId, CancellationToken cancellationToken)
    {
        IJobAdminService? jobs = this.services.GetService<IJobAdminService>();
        IValuationDetailService? valuations = this.services.GetService<IValuationDetailService>();
        if (jobs is null || valuations is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        JobAdminView? job = (await jobs.ListAsync(cancellationToken)).SingleOrDefault(candidate => candidate.Id == jobRoleId);
        if (job is null)
        {
            return this.NotFound();
        }

        ValuationCategory category = job.Category == Bplaboral.Domain.Departments.DepartmentCategory.Administrative
            ? ValuationCategory.Administrative
            : ValuationCategory.Workshop;
        IReadOnlyList<string> factorNames = ValuationFactorCatalog.For(category);
        JobValuationView? latest = await valuations.GetLatestAsync(jobRoleId, cancellationToken);
        return this.View(new ValuationFormViewModel
        {
            Job = job,
            FactorNames = factorNames,
            Latest = latest,
            Factors = factorNames.ToDictionary(name => name, _ => string.Empty, StringComparer.Ordinal),
        });
    }

    [HttpPost("valoracion/{jobRoleId:long}/detallada")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDetailed(
        long jobRoleId,
        [FromForm] Dictionary<string, string> factors,
        [FromForm] bool acreditacion,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? valuations = this.services.GetService<IValuationDetailService>();
        if (valuations is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        var parsed = new Dictionary<string, int?>(StringComparer.Ordinal);
        foreach ((string key, string value) in factors)
        {
            parsed[key] = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
                ? number
                : null;
        }

        ValuationSaveResult result = await valuations.SaveDetailedAsync(
            jobRoleId,
            parsed,
            acreditacion,
            actorId.Value,
            cancellationToken);
        if (result.Outcome != ValuationSaveOutcome.Success)
        {
            this.TempData["ValuationMessage"] = MessageFor(result);
            return this.RedirectToAction(nameof(this.Edit), new { jobRoleId });
        }

        this.TempData["ValuationMessage"] = "Valoración detallada guardada.";
        return this.RedirectToAction(nameof(this.Edit), new { jobRoleId });
    }

    [HttpPost("valoracion/{jobRoleId:long}/recalcular")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recalculate(
        long jobRoleId,
        [FromForm] long valuationId,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? valuations = this.services.GetService<IValuationDetailService>();
        if (valuations is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        ValuationSaveResult result = await valuations.RecalculateGradeAsync(
            valuationId,
            actorId.Value,
            cancellationToken);
        this.TempData["ValuationMessage"] = result.Outcome == ValuationSaveOutcome.Success
            ? "Grado recalculado contra la escala vigente."
            : MessageFor(result);
        return this.RedirectToAction(nameof(this.Edit), new { jobRoleId });
    }

    [HttpPost("valoracion/{jobRoleId:long}/directa")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDirect(
        long jobRoleId,
        [FromForm] int score,
        [FromForm] bool acreditacion,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? valuations = this.services.GetService<IValuationDetailService>();
        if (valuations is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        ValuationSaveResult result = await valuations.SaveDirectAsync(
            jobRoleId,
            score,
            acreditacion,
            actorId.Value,
            cancellationToken);
        this.TempData["ValuationMessage"] = result.Outcome == ValuationSaveOutcome.Success
            ? "Valoración directa guardada."
            : MessageFor(result);
        return this.RedirectToAction(nameof(this.Edit), new { jobRoleId });
    }

    private long? CurrentUserId()
    {
        return long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out long userId)
            ? userId
            : null;
    }

    private static string MessageFor(ValuationSaveResult result)
    {
        return result.Outcome switch
        {
            ValuationSaveOutcome.JobNotFound => "El cargo no existe.",
            ValuationSaveOutcome.CompanyMissing => "La empresa no está configurada.",
            ValuationSaveOutcome.ScaleMissing => "La escala de la categoría no está configurada.",
            ValuationSaveOutcome.InvalidFactors => "Los factores no son válidos para la categoría.",
            ValuationSaveOutcome.InvalidScore => "La puntuación directa debe estar entre 0 y 1000.",
            ValuationSaveOutcome.InvalidActor => "El usuario no pertenece a la empresa.",
            _ => "No se pudo guardar la valoración.",
        };
    }
}