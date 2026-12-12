using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Infrastructure.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-09/T2-10 and BAN-1…BAN-7 PostgreSQL tests with synthetic jobs, scales and factors.
/// </summary>
public sealed class ValuationAndBandsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 20, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Detailed_valuation_computes_score_and_derives_grade_without_mutating_legacy_job()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, JobRole job) = await SeedAsync(context);
        var service = CreateValuationService(context, tenant.Id);
        Dictionary<string, int?> factors = ValuationFactorCatalog.For(ValuationCategory.Administrative)
            .ToDictionary(name => name, _ => (int?)10, StringComparer.Ordinal);

        ValuationSaveResult saved = await service.SaveDetailedAsync(job.Id, factors, acreditacion: true, actor.Id);

        Assert.Equal(ValuationSaveOutcome.Success, saved.Outcome);
        Assert.Equal(140, saved.Valuation!.CanonicalScore);
        Assert.Equal("2", saved.Valuation.Grade);
        Assert.Equal(ValuationProvenance.Detailed, saved.Valuation.Provenance);
        Assert.True(saved.Valuation.Acreditacion);
        Assert.NotNull(saved.Valuation.FactorsJson);
        JobRole storedJob = await context.JobRoles.IgnoreQueryFilters().SingleAsync(row => row.Id == job.Id);
        Assert.Null(storedJob.Score);
        Assert.Null(storedJob.Grade);
    }

    [SkippableFact]
    public async Task Scale_change_marks_grade_stale_and_recalculation_creates_an_audited_record()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, JobRole job) = await SeedAsync(context);
        var service = CreateValuationService(context, tenant.Id);
        Dictionary<string, int?> factors = ValuationFactorCatalog.For(ValuationCategory.Administrative)
            .ToDictionary(name => name, _ => (int?)10, StringComparer.Ordinal);
        ValuationSaveResult original = await service.SaveDetailedAsync(job.Id, factors, false, actor.Id);
        Assert.False(original.Valuation!.IsStale);

        SalaryScale scale = await context.SalaryScales.IgnoreQueryFilters().SingleAsync();
        SalaryScaleBand[] oldBands = await context.SalaryScaleBands.IgnoreQueryFilters()
            .Where(band => band.SalaryScaleId == scale.Id)
            .ToArrayAsync();
        context.SalaryScaleBands.RemoveRange(oldBands);
        context.SalaryScaleBands.Add(SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 300, 2000m)));
        scale.Touch(Now.AddDays(1));
        await context.SaveChangesAsync();

        JobValuationView? stale = await service.GetLatestAsync(job.Id);
        Assert.True(stale!.IsStale);
        Assert.Equal("2", stale.Grade);

        ValuationSaveResult recalculated = await service.RecalculateGradeAsync(stale.Id, actor.Id);
        Assert.Equal(ValuationSaveOutcome.Success, recalculated.Outcome);
        Assert.Equal(stale.Id, recalculated.Valuation!.RecalculatedFromId);
        Assert.Equal("1", recalculated.Valuation.Grade);
        Assert.False(recalculated.Valuation.IsStale);

        JobValuationView? latest = await service.GetLatestAsync(job.Id);
        Assert.False(latest!.IsStale);
        Assert.Equal(2, await context.JobValuations.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Direct_valuation_stores_explicit_provenance_and_no_factor_breakdown()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, JobRole job) = await SeedAsync(context);
        var service = CreateValuationService(context, tenant.Id);

        ValuationSaveResult saved = await service.SaveDirectAsync(job.Id, 150, acreditacion: false, actor.Id);

        Assert.Equal(ValuationSaveOutcome.Success, saved.Outcome);
        Assert.Null(saved.Valuation!.CanonicalScore);
        Assert.Equal(150, saved.Valuation.DirectScore);
        Assert.Equal(ValuationProvenance.Direct, saved.Valuation.Provenance);
        Assert.Null(saved.Valuation.FactorsJson);
        Assert.Equal("2", saved.Valuation.Grade);
    }

    [SkippableFact]
    public async Task Invalid_detailed_factors_are_rejected_without_a_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, JobRole job) = await SeedAsync(context);
        var service = CreateValuationService(context, tenant.Id);

        ValuationSaveResult saved = await service.SaveDetailedAsync(
            job.Id,
            new Dictionary<string, int?>(StringComparer.Ordinal) { ["F1"] = 10 },
            false,
            actor.Id);

        Assert.Equal(ValuationSaveOutcome.InvalidFactors, saved.Outcome);
        Assert.Empty(await context.JobValuations.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Bands_use_explicit_parameters_and_whole_category_population()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, _) = await SeedAsync(context);
        var service = new SalaryBandService(
            context,
            new FixedValuationTenantContextAccessor(new TenantContext(true, false, tenant.Id, TenantKind.Customer)),
            new FixedValuationTimeProvider(Now));

        SalaryBandResult saved = await service.SetAsync(ValuationCategory.Administrative, 1000m, 0.5m, 0.9m, 12000m, 0.5m, 0.9m, actor.Id);
        Assert.Equal(SalaryBandOutcome.Success, saved.Outcome);
        Assert.Equal(3, saved.Calculation!.Rows.Count);
        Assert.Equal(2, saved.Calculation.Population);
        Assert.Equal(1000m, saved.Calculation.Rows[0].MonthlyMinimum);
        Assert.Equal(3610m, saved.Calculation.Rows[0].MonthlyMaximum);
        Assert.Equal(12000m, saved.Calculation.Rows[0].AnnualMinimum);
    }

    [SkippableFact]
    public async Task Bands_require_explicit_parameters_and_never_apply_legacy_defaults()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor, _) = await SeedAsync(context);
        var service = new SalaryBandService(
            context,
            new FixedValuationTenantContextAccessor(new TenantContext(true, false, tenant.Id, TenantKind.Customer)),
            new FixedValuationTimeProvider(Now));

        Assert.Equal(SalaryBandOutcome.NotFound, (await service.GetAsync(ValuationCategory.Administrative)).Outcome);
    }

    private static ValuationDetailService CreateValuationService(BplaboralDbContext context, long tenantId)
    {
        return new ValuationDetailService(
            context,
            new FixedValuationTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedValuationTimeProvider(Now));
    }

    private static async Task<(Tenant Tenant, AppUser Actor, JobRole Job)> SeedAsync(BplaboralDbContext context)
    {
        Tenant tenant = Tenant.CreateCustomer(10, "Cliente sintético");
        AppUser actor = AppUser.Create(10, "valuation@example.invalid", "valuation@example.invalid", "synthetic-hash", UserRole.PlatformAdmin, false, null, false, Now);
        Department adminDepartment = Department.Create(10, "Administración", DepartmentCategory.Administrative, Now);
        Department workshopDepartment = Department.Create(10, "Taller", DepartmentCategory.Workshop, Now);
        context.Tenants.Add(tenant);
        context.AppUsers.Add(actor);
        context.Departments.AddRange(adminDepartment, workshopDepartment);
        await context.SaveChangesAsync();
        Company company = Company.Create(10, actor.Id, "Empresa sintética", Now);
        context.Companies.Add(company);
        await context.SaveChangesAsync();
        SalaryScale scale = SalaryScale.Create(company.Id, ScaleCategory.Administrative, Now);
        context.SalaryScales.Add(scale);
        await context.SaveChangesAsync();
        context.SalaryScaleBands.AddRange(
            SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 100, 1000m)),
            SalaryScaleBand.Create(scale.Id, new SalaryBand(101, 200, 1500m)),
            SalaryScaleBand.Create(scale.Id, new SalaryBand(201, 300, 2000m)));
        JobRole adminJob = JobRole.Create(10, adminDepartment.Id, DepartmentCategory.Administrative, "Analista", null, null, Now);
        JobRole adminJob2 = JobRole.Create(10, adminDepartment.Id, DepartmentCategory.Administrative, "Coordinador", null, null, Now);
        JobRole workshopJob = JobRole.Create(10, workshopDepartment.Id, DepartmentCategory.Workshop, "Operario", null, null, Now);
        context.JobRoles.AddRange(adminJob, adminJob2, workshopJob);
        await context.SaveChangesAsync();
        return (tenant, actor, adminJob);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedValuationTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedValuationTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}