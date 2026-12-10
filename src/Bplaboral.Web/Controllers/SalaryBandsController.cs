using Bplaboral.Application.Authorization;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>BAN-1…BAN-7: explicit tenant/category salary band parameters and exact preview.</summary>
[Authorize(Policy = AuthorizationPolicies.SalaryBandsRead)]
public sealed class SalaryBandsController : Controller
{
    private readonly IServiceProvider services;

    public SalaryBandsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("bandas")]
    public Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return this.Show(ValuationCategory.Administrative, cancellationToken);
    }

    [HttpGet("bandas/{category}")]
    public Task<IActionResult> Show(ValuationCategory category, CancellationToken cancellationToken)
    {
        ISalaryBandService? service = this.services.GetService<ISalaryBandService>();
        if (service is null)
        {
            return Task.FromResult<IActionResult>(this.StatusCode(StatusCodes.Status503ServiceUnavailable));
        }

        return this.ShowWithService(service, category, cancellationToken);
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
            return this.RedirectToAction(nameof(this.Show), new { category });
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
        return this.RedirectToAction(nameof(this.Show), new { category });
    }

    private async Task<IActionResult> ShowWithService(
        ISalaryBandService service,
        ValuationCategory category,
        CancellationToken cancellationToken)
    {
        SalaryBandResult result = await service.GetAsync(category, cancellationToken);
        return this.View("Index", new SalaryBandPageViewModel { Category = category, Result = result });
    }
}