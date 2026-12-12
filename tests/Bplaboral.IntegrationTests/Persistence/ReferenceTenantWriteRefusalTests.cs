using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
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
/// A-003/D-06 second line of defence for the two F5 commands (<c>POST /api/v1/salary-bands/{category}</c>
/// and <c>POST /api/v1/results/{periodId}/inputs</c>). The HTTP middleware refuses a reference
/// tenant before model binding, so this suite pins the use case itself: a non-HTTP caller, or a
/// future pipeline change that moves the guard, must still hit a refusal that writes nothing.
/// Synthetic tenants only (<c>83</c> as the reference test tenant per A-003).
/// </summary>
public sealed class ReferenceTenantWriteRefusalTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Salary_band_parameters_refuse_a_reference_tenant_and_persist_nothing()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        SalaryBandService reference = CreateBandService(context, 83, TenantKind.ReferenceTest);
        AppUser actor = await context.AppUsers.IgnoreQueryFilters().SingleAsync();

        SalaryBandResult result = await reference.SetAsync(
            ValuationCategory.Administrative,
            1000m,
            0.5m,
            0.9m,
            12_000m,
            0.5m,
            0.9m,
            actor.Id);

        Assert.Equal(SalaryBandOutcome.ReferenceTenant, result.Outcome);
        Assert.Empty(await context.SalaryBandParameters.IgnoreQueryFilters().AsNoTracking().ToArrayAsync());
        Assert.Equal(SalaryBandOutcome.ReferenceTenant, (await reference.GetAsync(ValuationCategory.Administrative)).Outcome);
    }

    [SkippableFact]
    public async Task Result_inputs_refuse_a_reference_tenant_and_persist_nothing()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Period period = await SeedAsync(context);
        ICompensationResultService reference = CreateResultService(context, 83, TenantKind.ReferenceTest);

        CompensationResult result = await reference.SetInputsAsync(period.Id, 100_000m, 50_000m);

        Assert.Equal(CompensationResultOutcome.ReferenceTenant, result.Outcome);
        Assert.Empty(await context.CompensationPeriodInputs.IgnoreQueryFilters().AsNoTracking().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Negative_inputs_are_rejected_and_leave_the_stored_parameters_untouched()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Period period = await SeedAsync(context);
        ICompensationResultService customer = CreateResultService(context, 10, TenantKind.Customer);
        SalaryBandService bands = CreateBandService(context, 10, TenantKind.Customer);
        AppUser actor = await context.AppUsers.IgnoreQueryFilters().SingleAsync();

        Assert.Equal(
            CompensationResultOutcome.InvalidInput,
            (await customer.SetInputsAsync(period.Id, -1m, 10m)).Outcome);
        Assert.Equal(
            SalaryBandOutcome.InvalidParameters,
            (await bands.SetAsync(ValuationCategory.Administrative, 0m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id)).Outcome);

        Assert.Empty(await context.CompensationPeriodInputs.IgnoreQueryFilters().AsNoTracking().ToArrayAsync());
        Assert.Empty(await context.SalaryBandParameters.IgnoreQueryFilters().AsNoTracking().ToArrayAsync());
    }

    private static SalaryBandService CreateBandService(
        BplaboralDbContext context,
        long tenantId,
        TenantKind kind)
    {
        return new SalaryBandService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, tenantId, kind)),
            new FixedTimeProvider(Now));
    }

    private static ICompensationResultService CreateResultService(
        BplaboralDbContext context,
        long tenantId,
        TenantKind kind)
    {
        var accessor = new FixedTenantAccessor(new TenantContext(true, false, tenantId, kind));
        var time = new FixedTimeProvider(Now);
        return new CompensationResultService(
            context,
            accessor,
            new SalaryBandService(context, accessor, time),
            time);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    /// <summary>One customer tenant with a company, an administrative scale and a payroll period.</summary>
    private static async Task<Period> SeedAsync(BplaboralDbContext context)
    {
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        AppUser actor = AppUser.Create(
            10,
            "f5-commands@example.invalid",
            "f5-commands@example.invalid",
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
        context.SalaryScaleBands.Add(SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 100, 1000m)));
        await context.SaveChangesAsync();

        JobRole job = JobRole.Create(10, department.Id, DepartmentCategory.Administrative, "Analista sintético", null, null, Now);
        context.JobRoles.Add(job);
        Period period = Period.Create(10, PeriodKind.Payroll, "Nómina sintética", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        return period;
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