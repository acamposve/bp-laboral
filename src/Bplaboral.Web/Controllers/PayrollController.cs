using Bplaboral.Application.Authorization;
using Bplaboral.Application.Payroll;
using Bplaboral.Domain.Payroll;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// T2-09: payroll periods and entries. Reads require Payroll.Read; mutations require
/// Payroll.Manage and are antiforgery-protected. The factor is derived server-side
/// (NOM-1/NOM-2); the UI only displays it. All messages in Spanish.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.PayrollRead)]
public sealed class PayrollController : Controller
{
    private readonly IServiceProvider services;

    public PayrollController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("nominas")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IPeriodService? periods = this.services.GetService<IPeriodService>();
        if (periods is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<PeriodResult> rows = await periods.ListAsync(PeriodKind.Payroll, cancellationToken);
        List<PeriodView> model = [.. rows.Select(row => row.Period!).Where(view => view is not null)];
        return this.View(model);
    }

    [HttpGet("nominas/{periodId:long}")]
    public async Task<IActionResult> Entries(long periodId, CancellationToken cancellationToken)
    {
        IPayrollService? payroll = this.services.GetService<IPayrollService>();
        if (payroll is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<PayrollEntryView> entries = await payroll.ListAsync(periodId, cancellationToken);
        this.ViewBag.PeriodId = periodId;
        return this.View(entries);
    }

    [HttpPost("nominas/periodos/crear")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePeriod([FromForm] int kind, [FromForm] string name, [FromForm] DateOnly startDate, [FromForm] DateOnly endDate, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(PeriodKind), kind))
        {
            return this.RedirectWithIndexError("Tipo de periodo inválido.");
        }

        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PeriodResult result = await service.CreateAsync((PeriodKind)kind, name, startDate, endDate, cancellationToken);
        return result.Outcome switch
        {
            PeriodOutcome.Success => this.RedirectToAction(nameof(this.Index)),
            PeriodOutcome.DuplicateName => this.RedirectWithIndexError("Ya existe un periodo con ese nombre."),
            PeriodOutcome.Overlap => this.RedirectWithIndexError("El periodo se solapa con otro existente."),
            _ => this.RedirectWithIndexError("Rango de fechas inválido."),
        };
    }

    [HttpPost("nominas/{periodId:long}/entradas")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEntry(long periodId, [FromForm] long jobRoleId, [FromForm] decimal monthlySalary, [FromForm] decimal annualPackage, [FromForm] decimal foreignCurrencyMonthly, [FromForm] int? tenureYears, CancellationToken cancellationToken)
    {
        IPayrollService? payroll = this.services.GetService<IPayrollService>();
        if (payroll is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PayrollResult result = await payroll.CreateAsync(periodId, jobRoleId, monthlySalary, annualPackage, foreignCurrencyMonthly, tenureYears, cancellationToken);
        return result.Outcome switch
        {
            PayrollOutcome.Success => this.RedirectToAction(nameof(this.Entries), new { periodId }),
            PayrollOutcome.PeriodClosed => this.RedirectWithError(periodId, "El periodo está cerrado."),
            PayrollOutcome.PeriodNotFound => this.RedirectWithError(periodId, "El periodo no existe."),
            PayrollOutcome.JobNotFound => this.RedirectWithError(periodId, "El cargo no existe."),
            PayrollOutcome.DuplicateEntry => this.RedirectWithError(periodId, "Ya existe una entrada para ese cargo en el periodo."),
            _ => this.RedirectWithError(periodId, "Montos inválidos: el sueldo mensual debe ser positivo y el paquete anual mayor o igual."),
        };
    }

    [HttpPost("nominas/{periodId:long}/entradas/{entryId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEntry(long periodId, long entryId, [FromForm] decimal monthlySalary, [FromForm] decimal annualPackage, [FromForm] decimal foreignCurrencyMonthly, [FromForm] int? tenureYears, CancellationToken cancellationToken)
    {
        IPayrollService? payroll = this.services.GetService<IPayrollService>();
        if (payroll is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        PayrollResult result = await payroll.UpdateAsync(entryId, monthlySalary, annualPackage, foreignCurrencyMonthly, tenureYears, cancellationToken);
        return result.Outcome switch
        {
            PayrollOutcome.Success => this.RedirectToAction(nameof(this.Entries), new { periodId }),
            PayrollOutcome.PeriodClosed => this.RedirectWithError(periodId, "El periodo está cerrado."),
            _ => this.RedirectWithError(periodId, "Montos inválidos: el sueldo mensual debe ser positivo y el paquete anual mayor o igual."),
        };
    }

    [HttpPost("nominas/{periodId:long}/cerrar")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClosePeriod(long periodId, CancellationToken cancellationToken)
    {
        IPeriodService? periods = this.services.GetService<IPeriodService>();
        if (periods is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        await periods.CloseAsync(periodId, cancellationToken);
        return this.RedirectToAction(nameof(this.Index));
    }

    private IActionResult RedirectWithIndexError(string message)
    {
        this.TempData["PayrollMessage"] = message;
        return this.RedirectToAction(nameof(this.Index));
    }

    private IActionResult RedirectWithError(long periodId, string message)
    {
        this.TempData["PayrollMessage"] = message;
        return this.RedirectToAction(nameof(this.Entries), new { periodId });
    }
}