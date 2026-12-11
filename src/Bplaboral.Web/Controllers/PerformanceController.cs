using Bplaboral.Application.Authorization;
using Bplaboral.Application.Performance;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// DES-1…DES-7: tenant-scoped performance evaluations. Read is default-deny via
/// PerformanceRead; every mutation requires PerformanceManage and antiforgery.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.PerformanceRead)]
public sealed class PerformanceController : Controller
{
    private readonly IServiceProvider services;

    public PerformanceController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("desempeno/evaluaciones")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return this.View(await service.ListAsync(cancellationToken));
    }

    [HttpGet("desempeno/evaluaciones/{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PerformanceEvaluationView? evaluation = await service.GetAsync(id, cancellationToken);
        return evaluation is null ? this.NotFound() : this.View(evaluation);
    }

    [HttpGet("desempeno/evaluaciones/nueva")]
    public IActionResult Create()
    {
        return this.View();
    }

    [HttpPost("desempeno/evaluaciones/nueva")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] long periodId,
        [FromForm] long payrollEntryId,
        [FromForm] string objectiveName,
        [FromForm] int objectiveWeight,
        [FromForm] string taskDescriptions,
        [FromForm] string competencyName,
        [FromForm] int competencyWeight,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        string[] taskList = taskDescriptions
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();
        var objectives = new[]
        {
            new IPerformanceEvaluationService.ObjectiveInput(objectiveName, objectiveWeight, taskList),
        };
        var competencies = new[]
        {
            new IPerformanceEvaluationService.CompetencyInput(competencyName, competencyWeight),
        };
        PerformanceResult result = await service.CreateAsync(periodId, payrollEntryId, objectives, competencies, cancellationToken);
        this.TempData["PerformanceMessage"] = result.Outcome switch
        {
            PerformanceOutcome.Success => "Evaluación creada.",
            PerformanceOutcome.PeriodNotFound => "No existe el periodo de evaluación.",
            PerformanceOutcome.PeriodClosed => "El periodo está cerrado.",
            PerformanceOutcome.PayrollEntryNotFound => "No existe el registro de nómina.",
            PerformanceOutcome.EvaluationAlreadyExists => "Ya existe una evaluación para ese registro en el periodo.",
            PerformanceOutcome.ObjectiveWeightsInvalid => "Los pesos de objetivos deben sumar 200.",
            PerformanceOutcome.CompetencyWeightsInvalid => "Los pesos de competencias deben sumar 200.",
            _ => "No se pudo crear la evaluación.",
        };
        if (result.Outcome == PerformanceOutcome.Success && result.Evaluation is not null)
        {
            return this.RedirectToAction(nameof(this.Detail), new { id = result.Evaluation.Id });
        }

        return this.RedirectToAction(nameof(this.Create));
    }

    [HttpPost("desempeno/evaluaciones/{evaluationId:long}/tareas/{taskId:long}/calificar")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RateTask(long evaluationId, long taskId, [FromForm] int quality, CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PerformanceResult result = await service.RateTaskAsync(evaluationId, taskId, quality, cancellationToken);
        this.TempData["PerformanceMessage"] = result.Outcome == PerformanceOutcome.Success
            ? "Tarea calificada."
            : "No se pudo calificar la tarea.";
        return this.RedirectToAction(nameof(this.Detail), new { id = evaluationId });
    }

    [HttpPost("desempeno/evaluaciones/{evaluationId:long}/competencias/{competencyId:long}/calificar")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RateCompetency(long evaluationId, long competencyId, [FromForm] int rango, CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PerformanceResult result = await service.RateCompetencyAsync(evaluationId, competencyId, rango, cancellationToken);
        this.TempData["PerformanceMessage"] = result.Outcome == PerformanceOutcome.Success
            ? "Competencia calificada."
            : "No se pudo calificar la competencia.";
        return this.RedirectToAction(nameof(this.Detail), new { id = evaluationId });
    }

    [HttpPost("desempeno/evaluaciones/{id:long}/finalizar")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalize(long id, CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PerformanceResult result = await service.FinalizeAsync(id, cancellationToken);
        this.TempData["PerformanceMessage"] = result.Outcome switch
        {
            PerformanceOutcome.Success => "Evaluación finalizada y bloqueada.",
            PerformanceOutcome.UnratedTasks => "No se puede finalizar: hay tareas o competencias sin calificar.",
            PerformanceOutcome.ObjectiveWeightsInvalid => "No se puede finalizar: los pesos de objetivos no suman 200.",
            PerformanceOutcome.CompetencyWeightsInvalid => "No se puede finalizar: los pesos de competencias no suman 200.",
            PerformanceOutcome.EvaluationFinalized => "La evaluación ya está finalizada.",
            _ => "No se pudo finalizar la evaluación.",
        };
        return this.RedirectToAction(nameof(this.Detail), new { id });
    }
}