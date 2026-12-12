using Bplaboral.Application.Authorization;
using Bplaboral.Application.Payroll;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// RES-1…RES-7: compensation results for a payroll period. The results screens are the React
/// route <c>/app/resultados</c> (A-004/UI-6), so only the sales/budget input is kept here: it has
/// no <c>/api/v1</c> command yet and is therefore still the single authorized write path.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.ResultsRead)]
public sealed class CompensationResultsController : Controller
{
    private const string ResultsScreen = "/app/resultados";

    private readonly IServiceProvider services;

    public CompensationResultsController(IServiceProvider services)
    {
        this.services = services;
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
        return this.Redirect(ResultsScreen);
    }
}