using System.Globalization;

using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// T3-10: job-level indicators for one payroll period. The active tenant is resolved from claims,
/// reference/test tenants are refused, and every query carries an explicit tenant predicate. The
/// service reuses the results projection for the band-derived compa-ratio and the payroll read for
/// monthly salary and captured tenure, then delegates all arithmetic to the pure domain calculator.
/// </summary>
public sealed class IndicatorService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    ICompensationResultService compensationResultService,
    IPayrollService payrollService) : IIndicatorService
{
    private static readonly string[] Notes =
    [
        "Los montos locales están en VEF; la divisa mensual se excluye y no se convierte.",
        "La antigüedad usa los años completos capturados por fila; la fecha de corte es el fin del periodo.",
    ];

    public async Task<IndicatorResult> GetAsync(long periodId, CancellationToken cancellationToken = default)
    {
        IndicatorOutcome? guard = this.Resolve(out long tenantId);
        if (guard is not null)
        {
            return new IndicatorResult(guard.Value);
        }

        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == periodId && candidate.TenantId == tenantId,
                cancellationToken);
        if (period is null || period.Kind != PeriodKind.Payroll)
        {
            return new IndicatorResult(IndicatorOutcome.PeriodNotFound);
        }

        CompensationResult result = await compensationResultService.GetAsync(periodId, cancellationToken);
        if (result.Outcome != CompensationResultOutcome.Success || result.View is null)
        {
            IndicatorOutcome outcome = result.Outcome switch
            {
                CompensationResultOutcome.NotAuthenticated => IndicatorOutcome.NotAuthenticated,
                CompensationResultOutcome.ReferenceTenant => IndicatorOutcome.ReferenceTenant,
                _ => IndicatorOutcome.PeriodNotFound,
            };
            return new IndicatorResult(outcome);
        }

        IReadOnlyList<PayrollEntryView> payrollRows = await payrollService.ListAsync(periodId, cancellationToken);
        Dictionary<long, CompensationResultRow> resultByJob = result.View.Rows
            .ToDictionary(row => row.JobRoleId);

        var inputs = payrollRows
            .Select(row => new IndicatorInput(
                row.MonthlySalary,
                row.AnnualPackage,
                resultByJob.TryGetValue(row.JobRoleId, out CompensationResultRow? resultRow)
                    ? resultRow.CompaRatio
                    : null,
                row.TenureYears))
            .ToArray();

        IReadOnlyList<IndicatorValue> values = IndicatorCalculator.Calculate(inputs);
        var items = values
            .Select(value =>
            {
                IndicatorDefinition definition = IndicatorCatalog.Get(value.Code);
                return new IndicatorItem(
                    definition.Code,
                    definition.Label,
                    definition.Unit,
                    value.Value is null ? null : Format(value.Code, value.Value.Value),
                    value.NullReason,
                    definition.Definition,
                    definition.NullPolicy,
                    definition.Rounding);
            })
            .ToArray();

        return new IndicatorResult(
            IndicatorOutcome.Success,
            new IndicatorView(
                period.Id,
                period.Name,
                "VEF",
                period.EndDate,
                Notes,
                items));
    }

    private static string Format(string code, decimal value) =>
        code switch
        {
            IndicatorCodes.Headcount => value.ToString("0", CultureInfo.InvariantCulture),
            IndicatorCodes.CompaRatioAverage => value.ToString("0.0000", CultureInfo.InvariantCulture),
            IndicatorCodes.MonthlySalarySum
                or IndicatorCodes.MonthlySalaryAverage
                or IndicatorCodes.MonthlySalaryMin
                or IndicatorCodes.MonthlySalaryMax
                or IndicatorCodes.AnnualCostTotal
                or IndicatorCodes.TenureAverageYears => value.ToString("0.00", CultureInfo.InvariantCulture),
            _ => throw new ArgumentOutOfRangeException(nameof(code), "Unknown indicator code."),
        };

    private IndicatorOutcome? Resolve(out long tenantId)
    {
        tenantId = 0;
        ITenantContext current = tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is not long resolvedTenant)
        {
            return IndicatorOutcome.NotAuthenticated;
        }

        tenantId = resolvedTenant;
        if (current.Kind != TenantKind.Customer || tenantId <= 0 || tenantId is 0 or 1 or 83)
        {
            return IndicatorOutcome.ReferenceTenant;
        }

        return null;
    }
}