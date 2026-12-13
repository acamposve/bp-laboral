using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Infrastructure.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// RES-1…RES-7 PostgreSQL coverage: bands reused, half-open buckets, absolute/compa-ratio,
/// sales/budget "n/d", whole-year tenure and company-wide population. Synthetic data only.
/// </summary>
public sealed class CompensationResultsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 20, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Results_reuse_bands_and_report_compa_ratio_sales_and_tenure()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Period period = await SeedAsync(context);
        var service = CreateService(context);
        await service.SetInputsAsync(period.Id, 100_000m, 50_000m);

        CompensationResult result = await service.GetAsync(period.Id);

        Assert.Equal(CompensationResultOutcome.Success, result.Outcome);
        CompensationResultView view = result.View!;
        Assert.Equal(12_000m, view.TotalCost);
        Assert.Equal("88,000.00", view.SalesDifference);
        Assert.Equal("88.00 %", view.SalesRatio);
        Assert.Equal("38,000.00", view.BudgetDifference);
        CompensationResultRow row = Assert.Single(view.Rows);
        Assert.Equal("1", row.Grade);
        Assert.Equal("20–<40 %", row.RangeBucket);
        Assert.Equal(-10_800m, row.AbsoluteDifference);
        Assert.Equal(0.5263m, Math.Round(row.CompaRatio!.Value, 4));
        Assert.Equal("7", row.Tenure);
    }

    [SkippableFact]
    public async Task Zero_sales_and_budget_are_not_available_not_zero()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Period period = await SeedAsync(context);
        var service = CreateService(context);

        await service.SetInputsAsync(period.Id, 0m, 0m);
        CompensationResult result = await service.GetAsync(period.Id);

        Assert.Equal("n/d", result.View!.SalesDifference);
        Assert.Equal("n/d", result.View.SalesRatio);
        Assert.Equal("n/d", result.View.BudgetDifference);
        Assert.All(result.View.Rows, row => Assert.Equal("n/d", row.SalesDifference));
        Assert.All(result.View.Rows, row => Assert.Equal("n/d", row.BudgetDifference));
    }

    private static ICompensationResultService CreateService(BplaboralDbContext context)
    {
        var accessor = new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer));
        var time = new FixedTimeProvider(Now);
        return new CompensationResultService(
            context,
            accessor,
            new SalaryBandService(context, accessor, time),
            time);
    }

    private static async Task<Period> SeedAsync(BplaboralDbContext context)
    {
        Tenant tenant = Tenant.CreateCustomer(10, "Cliente sintético");
        AppUser actor = AppUser.Create(10, "results@example.invalid", "results@example.invalid", "synthetic-hash", UserRole.PlatformAdmin, false, null, false, Now);
        Department department = Department.Create(10, "Administración", DepartmentCategory.Administrative, Now);
        context.Tenants.Add(tenant);
        context.AppUsers.Add(actor);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        Company company = Company.Create(10, actor.Id, "Empresa sintética", Now);
        context.Companies.Add(company);
        await context.SaveChangesAsync();
        SalaryScale scale = SalaryScale.Create(company.Id, ScaleCategory.Administrative, Now);
        context.SalaryScales.Add(scale);
        await context.SaveChangesAsync();
        context.SalaryScaleBands.Add(SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 100, 1000m)));
        context.SalaryBandParameters.Add(SalaryBandParameter.Create(10, ValuationCategory.Administrative, 1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, Now));
        Period period = Period.Create(10, PeriodKind.Payroll, "Diciembre", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, DepartmentCategory.Administrative, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();
        context.JobValuations.Add(JobValuation.CreateDirect(10, company.Id, job.Id, ValuationCategory.Administrative, 50, "1", GradeDerivationStatus.Derived, false, actor.Id, Now, 1));
        context.PayrollEntries.Add(PayrollEntry.Create(10, period.Id, department.Id, job.Id, 1000m, 1000m, 12_000m, 0m, Now, tenureYears: 7));
        await context.SaveChangesAsync();
        return period;
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}