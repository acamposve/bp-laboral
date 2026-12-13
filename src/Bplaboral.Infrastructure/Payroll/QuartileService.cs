using System.Globalization;

using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// T3-11: tenant-scoped quartiles for one payroll period with an optional department scope.
/// The active tenant is resolved from claims, reference/test tenants are refused, and every query
/// carries an explicit tenant predicate. The maximum annual package is always computed from the
/// requested scope, so a department filter cannot leak another department's maximum. All
/// arithmetic is delegated to the pure domain calculator; this service only formats the read model.
/// </summary>
public sealed class QuartileService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor) : IQuartileService
{
    private static readonly string[] Notes =
    [
        "El límite inferior de cada cuartil se incluye y el superior se excluye; el máximo del alcance pertenece al Cuartil 4.",
        "El máximo se calcula solo con las filas del tenant activo y, si se filtra por departamento, dentro de ese departamento.",
        "Los montos son VEF; la divisa mensual se excluye y no se convierte.",
        "La vista informa los cuatro cuartiles a la vez; el selector legado 99 = todos equivale al conjunto completo.",
        "Sin máximo positivo no se clasifica ninguna fila y se informa el motivo en lugar de dividir por cero.",
    ];

    public async Task<QuartileResult> GetAsync(
        long periodId,
        long? departmentId,
        CancellationToken cancellationToken = default)
    {
        QuartileOutcome? guard = this.Resolve(out long tenantId);
        if (guard is not null)
        {
            return new QuartileResult(guard.Value);
        }

        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == periodId && candidate.TenantId == tenantId,
                cancellationToken);
        if (period is null || period.Kind != PeriodKind.Payroll)
        {
            return new QuartileResult(QuartileOutcome.PeriodNotFound);
        }

        string? departmentName = null;
        if (departmentId is long scopeDepartmentId)
        {
            Bplaboral.Domain.Departments.Department? department = await context.Departments
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == scopeDepartmentId && candidate.TenantId == tenantId,
                    cancellationToken);
            if (department is null)
            {
                return new QuartileResult(QuartileOutcome.DepartmentNotFound);
            }

            departmentName = department.Name;
        }

        IQueryable<PayrollEntry> query = context.PayrollEntries
            .IgnoreQueryFilters()
            .Where(entry => entry.TenantId == tenantId && entry.PeriodId == period.Id && entry.IsActive);
        if (departmentId is long filterDepartmentId)
        {
            query = query.Where(entry => entry.DepartmentId == filterDepartmentId);
        }

        var entries = await query
            .AsNoTracking()
            .OrderBy(entry => entry.JobRoleId)
            .Select(entry => new
            {
                entry.JobRoleId,
                JobName = entry.JobRole != null ? entry.JobRole.Name : string.Empty,
                DepartmentName = entry.Department != null ? entry.Department.Name : string.Empty,
                entry.AnnualPackage,
            })
            .ToArrayAsync(cancellationToken);

        QuartileCalculation calculation = QuartileCalculator.Calculate(
            entries
                .Select(entry => new QuartileInput(entry.JobRoleId, entry.AnnualPackage))
                .ToArray());
        Dictionary<long, QuartileRow> rowsByJob = calculation.Rows
            .ToDictionary(row => row.JobRoleId);

        QuartileJobView[] jobs = entries
            .Select(entry =>
            {
                QuartileRow row = rowsByJob[entry.JobRoleId];
                QuartileBucketDefinition? bucket = row.BucketOrdinal is int ordinal
                    ? QuartileCatalog.All.Single(definition => definition.Ordinal == ordinal)
                    : null;
                return new QuartileJobView(
                    entry.JobRoleId,
                    entry.JobName,
                    entry.DepartmentName,
                    FormatMoney(entry.AnnualPackage),
                    row.PercentOfMax is null ? null : FormatPercent(row.PercentOfMax.Value),
                    bucket?.Code,
                    bucket?.Label,
                    row.NullReason);
            })
            .ToArray();

        QuartileBucketView[] buckets = QuartileCatalog.All
            .Select(definition =>
            {
                int count = calculation.Counts
                    .Single(candidate => candidate.BucketOrdinal == definition.Ordinal)
                    .Count;
                return new QuartileBucketView(
                    definition.Code,
                    definition.Label,
                    definition.RangeLabel,
                    definition.Ordinal,
                    count,
                    calculation.JobCount == 0
                        ? null
                        : FormatPercent(QuartileCalculator.Round(
                            count * 100m / calculation.JobCount,
                            QuartileCalculator.PercentDecimals)));
            })
            .ToArray();

        return new QuartileResult(
            QuartileOutcome.Success,
            new QuartileView(
                period.Id,
                period.Name,
                "VEF",
                period.EndDate,
                departmentId,
                departmentName,
                calculation.MaxAnnualPackage is null
                    ? null
                    : FormatMoney(calculation.MaxAnnualPackage.Value),
                calculation.JobCount,
                calculation.ClassifiedCount,
                calculation.NullReason,
                QuartileCatalog.Disclaimer,
                Notes,
                buckets,
                jobs));
    }

    private static string FormatMoney(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string FormatPercent(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private QuartileOutcome? Resolve(out long tenantId)
    {
        tenantId = 0;
        ITenantContext current = tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is not long resolvedTenant)
        {
            return QuartileOutcome.NotAuthenticated;
        }

        tenantId = resolvedTenant;
        if (current.Kind != TenantKind.Customer || tenantId <= 0 || tenantId is 0 or 1 or 83)
        {
            return QuartileOutcome.ReferenceTenant;
        }

        return null;
    }
}