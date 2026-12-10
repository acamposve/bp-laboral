using Bplaboral.Application.Authorization;
using Bplaboral.Application.Payroll;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>RES-1…RES-7: compensation results for a payroll period.</summary>
[Authorize(Policy = AuthorizationPolicies.ResultsRead)]
public sealed class CompensationResultsController : Controller
{
    private readonly IServiceProvider services;

    public CompensationResultsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("resultados")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IPeriodService? periods = this.services.GetService<IPeriodService>();
        if (periods is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<PeriodResult> rows = await periods.ListAsync(Domain.Payroll.PeriodKind.Payroll, cancellationToken);
        return this.View(rows.Select(row => row.Period!).Where(period => period is not null).ToArray());
    }

    [HttpGet("resultados/{periodId:long}")]
    public async Task<IActionResult> Show(long periodId, CancellationToken cancellationToken)
    {
        ICompensationResultService? service = this.services.GetService<ICompensationResultService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        CompensationResult result = await service.GetAsync(periodId, cancellationToken);
        return result.Outcome == CompensationResultOutcome.Success
            ? this.View(result.View)
            : this.NotFound();
    }

    [HttpPost("resultados/{periodId:long}/ventas-presupuesto")]
    [Authorize(Policy = AuthorizationPolicies.ResultsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetInputs(
        long periodId,
        [FromForm] decimal sales,
        [FromForm] decimal budget,
        CancellationToken cancellationToken)
    {
        ICompensationResultService? service = this.services.GetService<ICompensationResultService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        CompensationResult result = await service.SetInputsAsync(periodId, sales, budget, cancellationToken);
        this.TempData["ResultsMessage"] = result.Outcome == CompensationResultOutcome.Success
            ? "Ventas y presupuesto guardados."
            : "No se pudieron guardar los insumos.";
        return this.RedirectToAction(nameof(this.Show), new { periodId });
    }
}