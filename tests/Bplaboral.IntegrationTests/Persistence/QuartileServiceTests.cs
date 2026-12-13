using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T3-11: the quartile service over real PostgreSQL periods and synthetic payroll. Covers the
/// approved fraction-of-maximum buckets, exact edges, department scope (no maximum leaks across
/// scope), tenant isolation and refusal of anonymous/reference contexts. No worker identity or
/// production data is involved.
/// </summary>
public sealed class QuartileServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 18, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Quartiles_use_the_scoped_maximum_and_approved_labels()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10);

        QuartileResult result = await service.GetAsync(seeded.Period.Id, null);

        Assert.Equal(QuartileOutcome.Success, result.Outcome);
        QuartileView view = Assert.IsType<QuartileView>(result.View);
        Assert.Equal(seeded.Period.Id, view.PeriodId);
        Assert.Equal("2026-01", view.PeriodName);
        Assert.Equal("VEF", view.Currency);
        Assert.Equal(new DateOnly(2026, 1, 31), view.AsOfDate);
        Assert.Null(view.DepartmentId);
        Assert.Null(view.DepartmentName);
        Assert.Equal("6000.00", view.MaxAnnualPackage);
        Assert.Equal(5, view.JobCount);
        Assert.Equal(5, view.ClassifiedCount);
        Assert.Null(view.NullReason);

        Assert.Equal(["Cuartil 1", "Cuartil 2", "Cuartil 3", "Cuartil 4"], view.Buckets.Select(bucket => bucket.Label));
        Assert.Equal([1, 1, 2, 1], view.Buckets.Select(bucket => bucket.Count));
        Assert.Equal(["20.00", "20.00", "40.00", "20.00"], view.Buckets.Select(bucket => bucket.PercentageOfJobs));
        Assert.DoesNotContain(view.Buckets, bucket =>
            bucket.Label.Contains("percentil", StringComparison.OrdinalIgnoreCase)
            || bucket.RangeLabel.Contains("percentil", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("percentil", view.Disclaimer, StringComparison.OrdinalIgnoreCase);

        QuartileJobView bottom = view.Jobs.Single(job => job.AnnualPackage == "1000.00");
        Assert.Equal("quartile_1", bottom.BucketCode);
        Assert.Equal("Cuartil 1", bottom.BucketLabel);
        Assert.Equal("16.67", bottom.PercentOfMax);
        Assert.Null(bottom.NullReason);

        QuartileJobView top = view.Jobs.Single(job => job.AnnualPackage == "6000.00");
        Assert.Equal("quartile_4", top.BucketCode);
        Assert.Equal("100.00", top.PercentOfMax);
    }

    [SkippableFact]
    public async Task Department_filter_recomputes_the_maximum_inside_the_scope()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10);

        QuartileView company = Assert.IsType<QuartileView>(
            (await service.GetAsync(seeded.Period.Id, null)).View);
        QuartileView sales = Assert.IsType<QuartileView>(
            (await service.GetAsync(seeded.Period.Id, seeded.Sales.Id)).View);

        Assert.Equal("6000.00", company.MaxAnnualPackage);
        Assert.Equal("4000.00", sales.MaxAnnualPackage);
        Assert.Equal(seeded.Sales.Id, sales.DepartmentId);
        Assert.Equal("Ventas sintéticas", sales.DepartmentName);
        Assert.Equal(4, sales.JobCount);
        Assert.Equal(4, sales.ClassifiedCount);
        Assert.Equal([0, 1, 1, 2], sales.Buckets.Select(bucket => bucket.Count));
        Assert.All(sales.Jobs, job => Assert.Equal("Ventas sintéticas", job.DepartmentName));

        // If the company maximum leaked into the department scope, 4000 would be Cuartil 3 and
        // 1000 would be Cuartil 1; the department maximum puts 4000 at the closed top edge.
        QuartileJobView topSales = sales.Jobs.Single(job => job.AnnualPackage == "4000.00");
        Assert.Equal("quartile_4", topSales.BucketCode);
        Assert.Equal("100.00", topSales.PercentOfMax);
        Assert.Equal("quartile_2", sales.Jobs.Single(job => job.AnnualPackage == "1000.00").BucketCode);
    }

    [SkippableFact]
    public async Task Foreign_department_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext seed = database.CreateContext();
        seed.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia sintética T3-11", Now));
        await seed.SaveChangesAsync();
        Department foreign = Department.Create(83, "Departamento de referencia sintético", DepartmentCategory.Administrative, Now);
        seed.Departments.Add(foreign);
        await seed.SaveChangesAsync();

        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10);

        Assert.Equal(
            QuartileOutcome.DepartmentNotFound,
            (await service.GetAsync(seeded.Period.Id, foreign.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Empty_period_reports_no_jobs_and_empty_buckets()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Payroll, withEntries: false);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10);

        QuartileView view = Assert.IsType<QuartileView>(
            (await service.GetAsync(seeded.Period.Id, null)).View);

        Assert.Null(view.MaxAnnualPackage);
        Assert.Equal(0, view.JobCount);
        Assert.Equal(0, view.ClassifiedCount);
        Assert.Equal(QuartileNullReasons.NoJobs, view.NullReason);
        Assert.Empty(view.Jobs);
        Assert.Equal([1, 2, 3, 4], view.Buckets.Select(bucket => bucket.Ordinal));
        Assert.All(view.Buckets, bucket =>
        {
            Assert.Equal(0, bucket.Count);
            Assert.Null(bucket.PercentageOfJobs);
        });
    }

    [SkippableFact]
    public async Task Non_payroll_period_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Benefit);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(context, 10);

        Assert.Equal(
            QuartileOutcome.PeriodNotFound,
            (await service.GetAsync(seeded.Period.Id, null)).Outcome);
    }

    [SkippableFact]
    public async Task Reference_tenant_is_refused()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 83, PeriodKind.Payroll, TenantKind.ReferenceTest);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(83, TenantKind.ReferenceTest));
        var service = BuildService(context, 83, TenantKind.ReferenceTest);

        Assert.Equal(
            QuartileOutcome.ReferenceTenant,
            (await service.GetAsync(seeded.Period.Id, null)).Outcome);
    }

    [SkippableFact]
    public async Task Anonymous_context_is_refused()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        var service = new QuartileService(context, new FixedTenantAccessor(TenantContext.Anonymous));

        Assert.Equal(
            QuartileOutcome.NotAuthenticated,
            (await service.GetAsync(1, null)).Outcome);
    }

    [SkippableFact]
    public async Task Another_tenants_period_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var seeded = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(11));
        var service = BuildService(context, 11);

        Assert.Equal(
            QuartileOutcome.PeriodNotFound,
            (await service.GetAsync(seeded.Period.Id, null)).Outcome);
    }

    private static QuartileService BuildService(
        BplaboralDbContext context,
        long tenantId,
        TenantKind kind = TenantKind.Customer) =>
        new(context, new FixedTenantAccessor(ContextFor(tenantId, kind)));

    private static async Task<(Tenant Tenant, Period Period, Department Sales, Department Operations, IReadOnlyList<JobRole> Jobs)>
        SeedAsync(
            PostgresTestDatabase database,
            long tenantId,
            PeriodKind kind,
            TenantKind tenantKind = TenantKind.Customer,
            bool withEntries = true)
    {
        await using BplaboralDbContext seed = database.CreateContext();
        Tenant tenant = tenantKind == TenantKind.Customer
            ? Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}", Now)
            : Tenant.CreateReferenceTest(tenantId, $"Referencia sintética {tenantId}", Now);
        seed.Tenants.Add(tenant);
        await seed.SaveChangesAsync();

        Department sales = Department.Create(tenantId, "Ventas sintéticas", DepartmentCategory.Administrative, Now);
        Department operations = Department.Create(tenantId, "Operaciones sintéticas", DepartmentCategory.Workshop, Now);
        seed.Departments.AddRange(sales, operations);
        await seed.SaveChangesAsync();

        JobRole[] jobs =
        [
            JobRole.Create(tenantId, sales.Id, sales.Category, "Cargo sintético 1", null, null, Now),
            JobRole.Create(tenantId, sales.Id, sales.Category, "Cargo sintético 2", null, null, Now),
            JobRole.Create(tenantId, sales.Id, sales.Category, "Cargo sintético 3", null, null, Now),
            JobRole.Create(tenantId, sales.Id, sales.Category, "Cargo sintético 4", null, null, Now),
            JobRole.Create(tenantId, operations.Id, operations.Category, "Cargo sintético 5", null, null, Now),
        ];
        seed.JobRoles.AddRange(jobs);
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

        if (withEntries && kind == PeriodKind.Payroll)
        {
            decimal[] annualPackages = [1000m, 2000m, 3000m, 4000m, 6000m];
            for (int index = 0; index < jobs.Length; index++)
            {
                JobRole job = jobs[index];
                decimal annualPackage = annualPackages[index];
                seed.PayrollEntries.Add(PayrollEntry.Create(
                    tenantId,
                    period.Id,
                    job.DepartmentId,
                    job.Id,
                    annualPackage / 10m,
                    annualPackage / 10m,
                    annualPackage,
                    0m,
                    Now,
                    tenureYears: 3));
            }

            await seed.SaveChangesAsync();
        }

        return (tenant, period, sales, operations, jobs);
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
}