using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T3-10: the indicator service over real PostgreSQL periods plus synthetic payroll/results
/// projections. Covers the approved catalog, as-of date, null policies, tenant scope and refusal
/// of anonymous/reference contexts. No worker identity or production data is involved.
/// </summary>
public sealed class IndicatorServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 16, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Indicators_use_the_approved_catalog_and_period_end_as_of_date()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (tenant, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(
            context,
            10,
            Results(
                period,
                45000m,
                ResultRow(1, 15000m, 1.0m),
                ResultRow(2, 18000m, 1.2m),
                ResultRow(3, 12000m, null)),
            Payroll(
                Entry(1, period.Id, 1000m, 15000m, 2),
                Entry(2, period.Id, 1200m, 18000m, 4),
                Entry(3, period.Id, 800m, 12000m, null)));

        IndicatorResult result = await service.GetAsync(period.Id);

        Assert.Equal(IndicatorOutcome.Success, result.Outcome);
        IndicatorView view = Assert.IsType<IndicatorView>(result.View);
        Assert.Equal(10, tenant.Id);
        Assert.Equal("2026-01", view.PeriodName);
        Assert.Equal("VEF", view.Currency);
        Assert.Equal(new DateOnly(2026, 1, 31), view.AsOfDate);
        Assert.Equal(8, view.Items.Count);
        Assert.Contains(view.Notes, note => note.Contains("divisa", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("3", Item(view, IndicatorCodes.Headcount).Value);
        Assert.Equal("3000.00", Item(view, IndicatorCodes.MonthlySalarySum).Value);
        Assert.Equal("1000.00", Item(view, IndicatorCodes.MonthlySalaryAverage).Value);
        Assert.Equal("800.00", Item(view, IndicatorCodes.MonthlySalaryMin).Value);
        Assert.Equal("1200.00", Item(view, IndicatorCodes.MonthlySalaryMax).Value);
        Assert.Equal("45000.00", Item(view, IndicatorCodes.AnnualCostTotal).Value);
        Assert.Equal("1.1000", Item(view, IndicatorCodes.CompaRatioAverage).Value);
        Assert.Equal("3.00", Item(view, IndicatorCodes.TenureAverageYears).Value);
        Assert.All(view.Items, item =>
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Definition));
            Assert.False(string.IsNullOrWhiteSpace(item.NullPolicy));
            Assert.False(string.IsNullOrWhiteSpace(item.Rounding));
            Assert.Null(item.NullReason);
        });
    }

    [SkippableFact]
    public async Task Empty_period_reports_the_approved_null_codes()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(
            context,
            10,
            Results(period, 0m),
            Payroll());

        IndicatorView view = Assert.IsType<IndicatorView>((await service.GetAsync(period.Id)).View);

        Assert.Equal("0", Item(view, IndicatorCodes.Headcount).Value);
        Assert.Equal("0.00", Item(view, IndicatorCodes.MonthlySalarySum).Value);
        Assert.Equal("0.00", Item(view, IndicatorCodes.AnnualCostTotal).Value);
        Assert.Null(Item(view, IndicatorCodes.MonthlySalaryAverage).Value);
        Assert.Equal(IndicatorNullReasons.NoJobs, Item(view, IndicatorCodes.MonthlySalaryAverage).NullReason);
        Assert.Equal(IndicatorNullReasons.NoJobs, Item(view, IndicatorCodes.MonthlySalaryMin).NullReason);
        Assert.Equal(IndicatorNullReasons.NoJobs, Item(view, IndicatorCodes.MonthlySalaryMax).NullReason);
        Assert.Equal(IndicatorNullReasons.NoComparableRows, Item(view, IndicatorCodes.CompaRatioAverage).NullReason);
        Assert.Equal(IndicatorNullReasons.NoTenureCaptured, Item(view, IndicatorCodes.TenureAverageYears).NullReason);
    }

    [SkippableFact]
    public async Task Non_payroll_period_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, period) = await SeedAsync(database, 10, PeriodKind.Benefit);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10, Results(period, 0m), Payroll());

        Assert.Equal(IndicatorOutcome.PeriodNotFound, (await service.GetAsync(period.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Reference_tenant_is_refused()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, period) = await SeedAsync(database, 83, PeriodKind.Payroll, TenantKind.ReferenceTest);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(83, TenantKind.ReferenceTest));
        var service = BuildService(
            context,
            83,
            Results(period, 0m),
            Payroll(),
            TenantKind.ReferenceTest);

        Assert.Equal(IndicatorOutcome.ReferenceTenant, (await service.GetAsync(period.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Anonymous_context_is_refused()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        var service = new IndicatorService(
            context,
            new FixedTenantAccessor(TenantContext.Anonymous),
            new FakeResults(new CompensationResult(CompensationResultOutcome.NotAuthenticated)),
            new FakePayroll([]));

        Assert.Equal(IndicatorOutcome.NotAuthenticated, (await service.GetAsync(1)).Outcome);
    }

    [SkippableFact]
    public async Task Another_tenants_period_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(11));
        var service = BuildService(context, 11, Results(period, 0m), Payroll());

        Assert.Equal(IndicatorOutcome.PeriodNotFound, (await service.GetAsync(period.Id)).Outcome);
    }

    private static IndicatorService BuildService(
        BplaboralDbContext context,
        long tenantId,
        CompensationResult result,
        IReadOnlyList<PayrollEntryView> rows,
        TenantKind kind = TenantKind.Customer)
    {
        return new IndicatorService(
            context,
            new FixedTenantAccessor(ContextFor(tenantId, kind)),
            new FakeResults(result),
            new FakePayroll(rows));
    }

    private static CompensationResult Results(Period period, decimal totalCost, params CompensationResultRow[] rows) =>
        new(
            CompensationResultOutcome.Success,
            new CompensationResultView(
                period.Id,
                period.Name,
                null,
                null,
                totalCost,
                "n/d",
                "n/d",
                "n/d",
                rows));

    private static CompensationResultRow ResultRow(long jobRoleId, decimal annualCost, decimal? compaRatio) =>
        new(
            jobRoleId,
            $"Cargo sintético {jobRoleId}",
            "Departamento sintético",
            annualCost,
            null,
            "n/d",
            null,
            null,
            null,
            compaRatio,
            "n/d",
            "n/d",
            "n/d",
            "n/d");

    private static IReadOnlyList<PayrollEntryView> Payroll(params PayrollEntryView[] rows) => rows;

    private static PayrollEntryView Entry(
        long id,
        long periodId,
        decimal monthlySalary,
        decimal annualPackage,
        int? tenureYears) =>
        new(
            id,
            periodId,
            "2026-01",
            id,
            $"Cargo sintético {id}",
            "Departamento sintético",
            monthlySalary,
            monthlySalary,
            annualPackage,
            0m,
            annualPackage / monthlySalary,
            false,
            tenureYears,
            true);

    private static IndicatorItem Item(IndicatorView view, string code) =>
        view.Items.Single(item => item.Code == code);

    private static async Task<(Tenant Tenant, Period Period)> SeedAsync(
        PostgresTestDatabase database,
        long tenantId,
        PeriodKind kind,
        TenantKind tenantKind = TenantKind.Customer)
    {
        await using BplaboralDbContext seed = database.CreateContext();
        Tenant tenant = tenantKind == TenantKind.Customer
            ? Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}", Now)
            : Tenant.CreateReferenceTest(tenantId, $"Referencia sintética {tenantId}", Now);
        seed.Tenants.Add(tenant);
        await seed.SaveChangesAsync();
        Period period = Period.Create(
            tenantId,
            kind,
            kind == PeriodKind.Payroll ? "2026-01" : "Beneficios 2026",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 31),
            Now);
        seed.Periods.Add(period);
        await seed.SaveChangesAsync();
        return (tenant, period);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private static TenantContext ContextFor(long tenantId, TenantKind kind = TenantKind.Customer) =>
        new(IsAuthenticated: true, IsPlatformAdmin: false, TenantId: tenantId, Kind: kind);

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FakeResults(CompensationResult result) : ICompensationResultService
    {
        public Task<CompensationResult> GetAsync(long periodId, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);

        public Task<CompensationResult> SetInputsAsync(
            long periodId,
            decimal sales,
            decimal budget,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakePayroll(IReadOnlyList<PayrollEntryView> rows) : IPayrollService
    {
        public Task<IReadOnlyList<PayrollEntryView>> ListAsync(
            long periodId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(rows);

        public Task<IReadOnlyList<PayrollEntryView>> ListIncludingInactiveAsync(
            long periodId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(rows);

        public Task<PayrollResult> DeactivateAsync(
            long entryId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> ReactivateAsync(
            long entryId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> CreateAsync(
            long periodId,
            long jobRoleId,
            decimal baseSalary,
            decimal monthlySalary,
            decimal annualPackage,
            decimal foreignCurrencyMonthly,
            int? tenureYears,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> UpdateAsync(
            long entryId,
            decimal baseSalary,
            decimal monthlySalary,
            decimal annualPackage,
            decimal foreignCurrencyMonthly,
            int? tenureYears,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}