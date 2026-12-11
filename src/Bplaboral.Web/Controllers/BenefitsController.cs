using Bplaboral.Application.Authorization;
using Bplaboral.Application.Benefits;
using Bplaboral.Domain.Benefits;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>BEN-1…BEN-6: tenant-scoped benefit matrix for the default/latest Benefit period.</summary>
[Authorize(Policy = AuthorizationPolicies.BenefitsRead)]
public sealed class BenefitsController : Controller
{
    private readonly IServiceProvider services;

    public BenefitsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("beneficios/matriz")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? periodId = await service.GetDefaultPeriodIdAsync(cancellationToken);
        IReadOnlyList<BenefitView> rows = await service.ListAsync(periodId, cancellationToken);
        this.ViewBag.PeriodId = periodId;
        return this.View(rows);
    }

    [HttpPost("beneficios/matriz")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] long periodId,
        [FromForm] string name,
        [FromForm] decimal amount,
        [FromForm] int headcount,
        [FromForm] BenefitFrequency frequency,
        [FromForm] BenefitKind kind,
        [FromForm] decimal budget,
        CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        BenefitResult result = await service.CreateAsync(periodId, name, amount, headcount, frequency, kind, budget, cancellationToken);
        this.TempData["BenefitsMessage"] = result.Outcome == BenefitOutcome.Success
            ? "Beneficio guardado."
            : "No se pudo guardar el beneficio.";
        return this.RedirectToAction(nameof(this.Index));
    }
}