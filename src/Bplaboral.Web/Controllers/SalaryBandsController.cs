using Bplaboral.Application.Authorization;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// BAN-4…BAN-7: explicit tenant/category salary-band parameters. The preview screen is the React
/// route <c>/app/bandas</c> (A-004/UI-6), so only the mutation is kept here: it has no
/// <c>/api/v1</c> command yet and is therefore still the single authorized write path. A
/// successful save posts-redirects-get to the React screen; the SPA renders its own Spanish
/// message from the response status instead of the Razor flash state.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.SalaryBandsRead)]
public sealed class SalaryBandsController : Controller
{
    private const string BandsScreen = "/app/bandas";

    private readonly IServiceProvider services;

    public SalaryBandsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpPost("bandas/{category}")]
    [Authorize(Policy = AuthorizationPolicies.SalaryBandsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        ValuationCategory category,
        [FromForm] decimal minimumSalary,
        [FromForm] decimal growthPercent,
        [FromForm] decimal progressionPercent,
        [FromForm] decimal annualMinimumSalary,
        [FromForm] decimal annualGrowthPercent,
        [FromForm] decimal annualProgressionPercent,
        CancellationToken cancellationToken)
    {
        ISalaryBandService? service = this.services.GetService<ISalaryBandService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (growthPercent < 0m || progressionPercent < 0m
            || annualGrowthPercent < 0m || annualProgressionPercent < 0m)
        {
            this.TempData["BandsMessage"] = "Los porcentajes no pueden ser negativos.";
            return this.Redirect(BandsScreen);
        }

        SalaryBandResult result = await service.SetAsync(
            category,
            minimumSalary,
            growthPercent / 100m,
            progressionPercent / 100m,
            annualMinimumSalary,
            annualGrowthPercent / 100m,
            annualProgressionPercent / 100m,
            cancellationToken);
        this.TempData["BandsMessage"] = result.Outcome == SalaryBandOutcome.Success
            ? "Parámetros de bandas guardados."
            : result.Outcome == SalaryBandOutcome.ScaleMissing
                ? "La escala de la categoría no tiene grados configurados."
                : "No se pudieron guardar los parámetros.";
        return this.Redirect(BandsScreen);
    }
}