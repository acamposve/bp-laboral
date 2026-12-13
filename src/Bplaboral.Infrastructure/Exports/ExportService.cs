using System.Globalization;

using Bplaboral.Application.Departments;
using Bplaboral.Application.Exports;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Exports;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Exports;

/// <summary>
/// T3-15 / G-06 B: tenant-scoped CSV projections with an explicit allowlist and one append-only
/// audit row per successful request. Results and payroll are job-level only (G-01 A); no worker
/// identity, document, email or credential is exported. The active tenant and actor come from the
/// authenticated context, never from the request.
/// </summary>
public sealed class ExportService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    ICurrentUserAccessor currentUserAccessor,
    ICompensationResultService compensationResultService,
    IPayrollService payrollService,
    TimeProvider timeProvider) : IExportService
{
    private static readonly ExportColumn[] ResultsColumns =
    [
        new("periodo", ExportColumnKind.Text),
        new("cargo", ExportColumnKind.Text),
        new("departamento", ExportColumnKind.Text),
        new("costo_anual", ExportColumnKind.Money),
        new("grado", ExportColumnKind.Text),
        new("rango", ExportColumnKind.Text),
        new("compa_ratio", ExportColumnKind.Decimal),
        new("diferencia_absoluta", ExportColumnKind.Money),
        new("antiguedad", ExportColumnKind.Text),
        new("diferencia_presupuesto", ExportColumnKind.Text),
        new("diferencia_ventas", ExportColumnKind.Text),
        new("ratio_ventas", ExportColumnKind.Text),
    ];

    private static readonly ExportColumn[] PayrollColumns =
    [
        new("periodo", ExportColumnKind.Text),
        new("cargo", ExportColumnKind.Text),
        new("departamento", ExportColumnKind.Text),
        new("sueldo_base", ExportColumnKind.Money),
        new("salario_mensual", ExportColumnKind.Money),
        new("paquete_anual", ExportColumnKind.Money),
        new("divisa_mensual", ExportColumnKind.Money),
        new("factor", ExportColumnKind.Decimal),
        new("factor_fuera_rango", ExportColumnKind.Boolean),
        new("antiguedad", ExportColumnKind.Integer),
    ];

    public async Task<ExportResult> ResultsAsync(long periodId, CancellationToken cancellationToken = default)
    {
        ExportOutcome? guard = this.Resolve(out long tenantId, out long actorUserId);
        if (guard is not null)
        {
            return new ExportResult(guard.Value);
        }

        Period? period = await this.FindPayrollPeriodAsync(tenantId, periodId, cancellationToken);
        if (period is null)
        {
            return new ExportResult(ExportOutcome.PeriodNotFound);
        }

        CompensationResult result = await compensationResultService.GetAsync(periodId, cancellationToken);
        if (result.Outcome != CompensationResultOutcome.Success || result.View is null)
        {
            ExportOutcome outcome = result.Outcome switch
            {
                CompensationResultOutcome.NotAuthenticated => ExportOutcome.NotAuthenticated,
                CompensationResultOutcome.ReferenceTenant => ExportOutcome.ReferenceTenant,
                _ => ExportOutcome.PeriodNotFound,
            };
            return new ExportResult(outcome);
        }

        ExportTable table = BuildResultsTable(result.View, periodId);
        await this.RecordAuditAsync(tenantId, actorUserId, ExportKind.Results, periodId, table, cancellationToken);
        return new ExportResult(ExportOutcome.Success, table);
    }

    public async Task<ExportResult> PayrollAsync(long periodId, CancellationToken cancellationToken = default)
    {
        ExportOutcome? guard = this.Resolve(out long tenantId, out long actorUserId);
        if (guard is not null)
        {
            return new ExportResult(guard.Value);
        }

        Period? period = await this.FindPayrollPeriodAsync(tenantId, periodId, cancellationToken);
        if (period is null)
        {
            return new ExportResult(ExportOutcome.PeriodNotFound);
        }

        IReadOnlyList<PayrollEntryView> rows = await payrollService.ListAsync(periodId, cancellationToken);
        ExportTable table = BuildPayrollTable(rows, period.Name, periodId);
        await this.RecordAuditAsync(tenantId, actorUserId, ExportKind.Payroll, periodId, table, cancellationToken);
        return new ExportResult(ExportOutcome.Success, table);
    }

    private static ExportTable BuildResultsTable(CompensationResultView view, long periodId)
    {
        IReadOnlyList<IReadOnlyList<string>> rows = view.Rows
            .Select(row => (IReadOnlyList<string>)new[]
            {
                view.PeriodName,
                row.JobName,
                row.DepartmentName,
                row.AnnualCost.ToString("0.00", CultureInfo.InvariantCulture),
                row.Grade ?? string.Empty,
                row.RangeBucket,
                row.CompaRatio?.ToString("0.0000", CultureInfo.InvariantCulture) ?? string.Empty,
                row.AbsoluteDifference?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty,
                row.Tenure,
                row.BudgetDifference,
                row.SalesDifference,
                row.SalesRatio,
            })
            .ToArray();

        return new ExportTable($"resultados-{periodId}.csv", ResultsColumns, rows);
    }

    private static ExportTable BuildPayrollTable(
        IReadOnlyList<PayrollEntryView> rows,
        string periodName,
        long periodId)
    {
        IReadOnlyList<IReadOnlyList<string>> projected = rows
            .Select(row => (IReadOnlyList<string>)new[]
            {
                string.IsNullOrWhiteSpace(row.PeriodName) ? periodName : row.PeriodName,
                row.JobName,
                row.DepartmentName,
                row.BaseSalary.ToString("0.00", CultureInfo.InvariantCulture),
                row.MonthlySalary.ToString("0.00", CultureInfo.InvariantCulture),
                row.AnnualPackage.ToString("0.00", CultureInfo.InvariantCulture),
                row.ForeignCurrencyMonthly.ToString("0.00", CultureInfo.InvariantCulture),
                row.Factor.ToString("0.00", CultureInfo.InvariantCulture),
                row.FactorOutOfRange ? "true" : "false",
                row.TenureYears?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            })
            .ToArray();

        return new ExportTable($"nomina-{periodId}.csv", PayrollColumns, projected);
    }

    private async Task<Period?> FindPayrollPeriodAsync(
        long tenantId,
        long periodId,
        CancellationToken cancellationToken)
    {
        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == periodId && candidate.TenantId == tenantId,
                cancellationToken);
        return period is { Kind: PeriodKind.Payroll } ? period : null;
    }

    private async Task RecordAuditAsync(
        long tenantId,
        long actorUserId,
        ExportKind kind,
        long periodId,
        ExportTable table,
        CancellationToken cancellationToken)
    {
        context.ExportAudits.Add(
            ExportAudit.Create(
                tenantId,
                actorUserId,
                kind,
                periodId,
                table.Rows.Count,
                table.FileName,
                timeProvider.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
    }

    private ExportOutcome? Resolve(out long tenantId, out long actorUserId)
    {
        tenantId = 0;
        actorUserId = 0;
        ITenantContext current = tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is not long resolvedTenant)
        {
            return ExportOutcome.NotAuthenticated;
        }

        tenantId = resolvedTenant;
        if (current.Kind != TenantKind.Customer || tenantId <= 0 || tenantId is 0 or 1 or 83)
        {
            return ExportOutcome.ReferenceTenant;
        }

        long? actor = currentUserAccessor.UserId;
        if (actor is null or <= 0)
        {
            return ExportOutcome.NotAuthenticated;
        }

        actorUserId = actor.Value;
        return null;
    }
}