using System.Globalization;

using Bplaboral.Application.Benefits;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Infrastructure.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// F6 contract: a mutation answer must carry the <em>persisted</em> representation of every money
/// value, so <c>POST</c> and <c>GET</c> cannot disagree. EF keeps the submitted decimal scale in
/// memory (<c>120000</c>) while the column is <c>numeric(18,2)</c> (<c>120000.00</c>); the store
/// also rounds a value with more decimals than the column keeps. Each case below submits a value
/// whose in-memory scale differs from the stored one and asserts that the use case answers with
/// what a fresh read returns. Synthetic data only.
/// </summary>
public sealed class MutationResponseScaleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Band_parameters_answer_with_the_persisted_scale()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);

        AppUser actor = await context.AppUsers.IgnoreQueryFilters().SingleAsync();
        SalaryBandResult result = await CreateBandService(context).SetAsync(
            ValuationCategory.Administrative,
            1000m,      // numeric(18,2) → 1000.00
            0.5m,       // numeric(18,4) → 0.5000
            0.9m,
            12_000m,
            0.5m,
            0.9m,
            actor.Id);

        Assert.Equal(SalaryBandOutcome.Success, result.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        SalaryBandParameter stored = await fresh.SalaryBandParameters
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(candidate => candidate.TenantId == 10 && candidate.Category == ValuationCategory.Administrative);

        Assert.Equal(Scaled(stored.MinimumSalary), Scaled(result.Parameters!.MinimumSalary));
        Assert.Equal(Scaled(stored.GrowthRate), Scaled(result.Parameters.GrowthRate));
        Assert.Equal(Scaled(stored.AnnualMinimumSalary), Scaled(result.Parameters.AnnualMinimumSalary));
        Assert.Equal("1000.00", Scaled(result.Parameters.MinimumSalary));
        Assert.Equal("0.5000", Scaled(result.Parameters.GrowthRate));
    }

    [SkippableFact]
    public async Task Result_inputs_answer_with_the_persisted_scale_and_match_the_read()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Period period, _, _, _) = await SeedAsync(context);
        var service = CreateResultService(context);

        CompensationResult written = await service.SetInputsAsync(period.Id, 120_000m, 60_000m);

        Assert.Equal(CompensationResultOutcome.Success, written.Outcome);
        Assert.Equal("120000.00", Scaled(written.View!.Sales!.Value));
        Assert.Equal("60000.00", Scaled(written.View.Budget!.Value));

        // The answer is the same document the read returns, so a client cannot observe a difference.
        CompensationResult read = await CreateResultService(database.CreateContext()).GetAsync(period.Id);
        Assert.Equal(Scaled(read.View!.Sales!.Value), Scaled(written.View.Sales!.Value));
        Assert.Equal(read.View.SalesDifference, written.View.SalesDifference);
        Assert.Equal(read.View.SalesRatio, written.View.SalesRatio);
        Assert.Equal(read.View.BudgetDifference, written.View.BudgetDifference);
    }

    [SkippableFact]
    public async Task A_value_the_store_rounds_is_answered_as_stored()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Period period, _, _, _) = await SeedAsync(context);
        var service = CreateResultService(context);

        // numeric(18,2) cannot keep three decimals: the answer must not echo 99999.999.
        CompensationResult written = await service.SetInputsAsync(period.Id, 99_999.999m, 50_000.005m);

        Assert.Equal(CompensationResultOutcome.Success, written.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        CompensationPeriodInput stored = await fresh.CompensationPeriodInputs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(candidate => candidate.TenantId == 10 && candidate.PeriodId == period.Id);

        Assert.Equal(Scaled(stored.Sales), Scaled(written.View!.Sales!.Value));
        Assert.Equal(Scaled(stored.Budget), Scaled(written.View.Budget!.Value));
    }

    [SkippableFact]
    public async Task Benefit_answer_uses_the_persisted_scale()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (_, Period benefitPeriod, _, _) = await SeedAsync(context);
        var service = new BenefitService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer)),
            new FixedCurrentUserAccessor(7),
            new FixedTimeProvider(Now));

        BenefitResult created = await service.CreateAsync(
            benefitPeriod.Id, "Beneficio sintético",
            100m,
            2,
            BenefitFrequency.Monthly,
            BenefitKind.Fixed,
            3000m);

        Assert.Equal(BenefitOutcome.Success, created.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        BenefitItem stored = await fresh.Benefits.IgnoreQueryFilters().AsNoTracking().SingleAsync();
        Assert.Equal(Scaled(stored.Amount), Scaled(created.Item!.Amount));
        Assert.Equal("100.00", Scaled(created.Item.Amount));

        BenefitResult updated = await service.UpdateAsync(
            created.Item.Id,
            "Beneficio sintético",
            150.5m,
            2,
            BenefitFrequency.Monthly,
            BenefitKind.Fixed,
            3000m);
        Assert.Equal(BenefitOutcome.Success, updated.Outcome);
        Assert.Equal("150.50", Scaled(updated.Item!.Amount));
    }

    [SkippableFact]
    public async Task Payroll_entry_answer_uses_the_persisted_scale()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Period period, _, Department _, JobRole job) = await SeedAsync(context);
        var service = CreatePayrollService(context);

        PayrollResult created = await service.CreateAsync(period.Id, job.Id, 1000m, 1000m, 15_000m, 0m, null);

        Assert.Equal(PayrollOutcome.Success, created.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        PayrollEntry stored = await fresh.PayrollEntries.IgnoreQueryFilters().AsNoTracking().SingleAsync();
        Assert.Equal(Scaled(stored.MonthlySalary), Scaled(created.Entry!.MonthlySalary));
        Assert.Equal(Scaled(stored.Factor), Scaled(created.Entry.Factor));
        Assert.Equal("1000.00", Scaled(created.Entry.MonthlySalary));
        // numeric(9,2) factor: annual_package / monthly_salary (NOM-1/NOM-2).
        Assert.Equal("15.00", Scaled(created.Entry.Factor));

        PayrollResult updated = await service.UpdateAsync(created.Entry.Id, 1200m, 1200m, 18_000m, 0m, 3);
        Assert.Equal(PayrollOutcome.Success, updated.Outcome);
        Assert.Equal("1200.00", Scaled(updated.Entry!.MonthlySalary));
        Assert.Equal("18000.00", Scaled(updated.Entry.AnnualPackage));
    }

    /// <summary>The invariant decimal text of a value, including its scale.</summary>
    private static string Scaled(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static SalaryBandService CreateBandService(BplaboralDbContext context)
    {
        return new SalaryBandService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer)),
            new FixedTimeProvider(Now));
    }

    private static ICompensationResultService CreateResultService(BplaboralDbContext context)
    {
        var accessor = new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer));
        var time = new FixedTimeProvider(Now);
        return new CompensationResultService(context, accessor, new SalaryBandService(context, accessor, time), time);
    }

    private static IPayrollService CreatePayrollService(BplaboralDbContext context)
    {
        return new PayrollService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer)),
            new FixedCurrentUserAccessor(7),
            new FixedTimeProvider(Now));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    /// <summary>
    /// One synthetic tenant with a company, an administrative scale and one open period per kind
    /// that the cases below write to (payroll entries and benefits are period-kind scoped).
    /// </summary>
    private static async Task<(Period PayrollPeriod, Period BenefitPeriod, Department Department, JobRole Job)> SeedAsync(
        BplaboralDbContext context)
    {
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        AppUser actor = AppUser.Create(
            10,
            "f6-scale@example.invalid",
            "f6-scale@example.invalid",
            "synthetic-hash",
            UserRole.Customer,
            false,
            null,
            false,
            Now);
        Department department = Department.Create(10, "Administración sintética", DepartmentCategory.Administrative, Now);
        context.Tenants.Add(customer);
        context.AppUsers.Add(actor);
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        Company company = Company.Create(10, actor.Id, "Empresa sintética", Now);
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        SalaryScale scale = SalaryScale.Create(company.Id, ScaleCategory.Administrative, Now);
        context.SalaryScales.Add(scale);
        await context.SaveChangesAsync();
        context.SalaryScaleBands.AddRange(
            SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 100, 1000m)),
            SalaryScaleBand.Create(scale.Id, new SalaryBand(101, 200, 1500m)));
        await context.SaveChangesAsync();

        JobRole job = JobRole.Create(10, department.Id, DepartmentCategory.Administrative, "Analista sintético", null, null, Now);
        context.JobRoles.Add(job);
        Period payrollPeriod = Period.Create(10, PeriodKind.Payroll, "Nómina sintética", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Now);
        Period benefitPeriod = Period.Create(10, PeriodKind.Benefit, "Beneficios sintéticos", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.AddRange(payrollPeriod, benefitPeriod);
        await context.SaveChangesAsync();
        return (payrollPeriod, benefitPeriod, department, job);
    }

    private sealed class FixedCurrentUserAccessor(long userId)
        : Bplaboral.Application.Departments.ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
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