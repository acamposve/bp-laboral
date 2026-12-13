using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// RES-1…RES-7: company-wide results for one period. Bands are reused from the BAN service;
/// department scope is never applied to the aggregate. Zero/empty sales or budget are "n/d".
/// </summary>
public sealed class CompensationResultService : ICompensationResultService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly ISalaryBandService salaryBandService;
    private readonly TimeProvider timeProvider;

    public CompensationResultService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        ISalaryBandService salaryBandService,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.salaryBandService = salaryBandService;
        this.timeProvider = timeProvider;
    }

    public async Task<CompensationResult> GetAsync(long periodId, CancellationToken cancellationToken = default)
    {
        (long? tenantId, CompensationResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new CompensationResult(CompensationResultOutcome.NotAuthenticated);
        }

        Period? period = await this.context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new CompensationResult(CompensationResultOutcome.PeriodNotFound);
        }

        // No-tracking read: SetInputsAsync answers with this projection, and the input it just saved
        // is still tracked with the submitted decimal scale. Materializing from the database makes
        // the mutation answer identical to the read (numeric(18,2)).
        CompensationPeriodInput? input = await this.context.CompensationPeriodInputs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId && candidate.PeriodId == periodId, cancellationToken);
        PayrollEntry[] entries = await this.context.PayrollEntries
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(entry => entry.JobRole)
            .Include(entry => entry.Department)
            .Where(entry => entry.TenantId == tenantId && entry.PeriodId == periodId && entry.IsActive)
            .OrderBy(entry => entry.JobRoleId)
            .ToArrayAsync(cancellationToken);

        var bandCache = new Dictionary<ValuationCategory, SalaryBandCalculation?>();
        var rows = new List<CompensationResultRow>(entries.Length);
        decimal totalCost = 0m;
        foreach (PayrollEntry entry in entries)
        {
            ValuationCategory category = entry.JobRole?.Category == Bplaboral.Domain.Departments.DepartmentCategory.Administrative
                ? ValuationCategory.Administrative
                : ValuationCategory.Workshop;
            if (!bandCache.TryGetValue(category, out SalaryBandCalculation? calculation))
            {
                SalaryBandResult bandResult = await this.salaryBandService.GetAsync(category, cancellationToken);
                calculation = bandResult.Calculation;
                bandCache[category] = calculation;
            }

            JobValuation? valuation = await this.context.JobValuations
                .IgnoreQueryFilters()
                .Where(row => row.TenantId == tenantId && row.JobRoleId == entry.JobRoleId)
                .OrderByDescending(row => row.CreatedAt)
                .ThenByDescending(row => row.Id)
                .FirstOrDefaultAsync(cancellationToken);
            int? grade = int.TryParse(valuation?.Grade, out int parsed) ? parsed : null;
            SalaryBandRow? band = calculation?.Rows.FirstOrDefault(row => row.GradeOrdinal == grade);
            decimal annualCost = entry.AnnualPackage;
            totalCost += annualCost;

            rows.Add(new CompensationResultRow(
                entry.JobRoleId,
                entry.JobRole?.Name ?? string.Empty,
                entry.Department?.Name ?? string.Empty,
                annualCost,
                valuation?.Grade,
                CompensationResultCalculator.RangeBucket(annualCost, band?.AnnualMaximum),
                band?.AnnualMidpoint,
                band?.AnnualMaximum,
                CompensationResultCalculator.AbsoluteDifference(annualCost, band?.AnnualMidpoint),
                CompensationResultCalculator.CompaRatio(annualCost, band?.AnnualMidpoint),
                CompensationResultCalculator.Tenure(entry.TenureYears),
                SalesNotAvailable,
                SalesNotAvailable,
                CompensationResultCalculator.NotAvailable));
        }

        SalesComparison sales = CompensationResultCalculator.SalesDifference(totalCost, input?.Sales);
        decimal? budgetDifference = CompensationResultCalculator.BudgetDifference(totalCost, input?.Budget);
        string salesDifference = Format(sales.Difference);
        string salesRatio = sales.Ratio is null ? CompensationResultCalculator.NotAvailable : sales.Ratio.Value.ToString("P2", System.Globalization.CultureInfo.InvariantCulture);
        string budget = Format(budgetDifference);

        rows = rows.Select(row => row with
        {
            SalesDifference = salesDifference,
            SalesRatio = salesRatio,
            BudgetDifference = budget,
        }).ToList();

        return new CompensationResult(
            CompensationResultOutcome.Success,
            new CompensationResultView(
                period.Id,
                period.Name,
                input?.Sales,
                input?.Budget,
                totalCost,
                salesDifference,
                salesRatio,
                budget,
                rows));
    }

    public async Task<CompensationResult> SetInputsAsync(
        long periodId,
        decimal sales,
        decimal budget,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, CompensationResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new CompensationResult(CompensationResultOutcome.NotAuthenticated);
        }

        if (sales < 0m || budget < 0m)
        {
            return new CompensationResult(CompensationResultOutcome.InvalidInput);
        }

        Period? period = await this.context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new CompensationResult(CompensationResultOutcome.PeriodNotFound);
        }

        CompensationPeriodInput? input = await this.context.CompensationPeriodInputs
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId && candidate.PeriodId == periodId, cancellationToken);
        DateTimeOffset now = this.timeProvider.GetUtcNow();
        if (input is null)
        {
            this.context.CompensationPeriodInputs.Add(CompensationPeriodInput.Create(tenantId.Value, periodId, sales, budget, now));
        }
        else
        {
            input.Update(sales, budget, now);
        }

        await this.context.SaveChangesAsync(cancellationToken);
        return await this.GetAsync(periodId, cancellationToken);
    }

    private const string SalesNotAvailable = CompensationResultCalculator.NotAvailable;

    private (long? TenantId, CompensationResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, new CompensationResult(CompensationResultOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, new CompensationResult(CompensationResultOutcome.ReferenceTenant));
        }

        return (current.TenantId, null);
    }

    private static string Format(decimal? value)
    {
        return value is null ? CompensationResultCalculator.NotAvailable : value.Value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
    }
}