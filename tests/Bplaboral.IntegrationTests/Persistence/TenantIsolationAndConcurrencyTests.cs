using System.Text;

using Bplaboral.Application.Performance;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Performance;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Backend ETL consolidation: multi-tenant isolation for reference tenants 83/0/1 (A-003:
/// admin-only reference/test data), xmin optimistic concurrency on the performance aggregate,
/// and ETL staging/quarantine idempotency consolidation. All fixtures are synthetic (A-002).
/// </summary>
public sealed class TenantIsolationAndConcurrencyTests
{
    [SkippableFact]
    public async Task Customer_context_cannot_see_reference_tenants_83_0_1()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia 83"));
        context.Tenants.Add(Tenant.CreateReferenceTest(0, "Referencia 0"));
        context.Tenants.Add(Tenant.CreateReferenceTest(1, "Referencia 1"));
        await context.SaveChangesAsync();

        // A customer context scoped to tenant 10 must not see reference tenants.
        await using BplaboralDbContext customer = database.CreateContext(
            new TenantContext(true, IsPlatformAdmin: false, TenantId: 10, Kind: TenantKind.Customer));
        List<Tenant> visible = await customer.Tenants.ToListAsync();
        Assert.Equal([10L], visible.Select(tenant => tenant.Id));

        // Platform admin sees every tenant including 83/0/1.
        await using BplaboralDbContext admin = database.CreateContext(
            new TenantContext(true, IsPlatformAdmin: true, TenantId: 83, Kind: TenantKind.ReferenceTest));
        List<Tenant> adminVisible = await admin.Tenants.ToListAsync();
        Assert.Equal(4, adminVisible.Count);
    }

    [SkippableFact]
    public async Task Performance_evaluation_xmin_conflict_raises_concurrency_exception()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), FixedTime());
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        long evaluationId = created.Evaluation!.Id;

        // Two contexts load the same row; the second save must lose the xmin race.
        await using BplaboralDbContext first = database.CreateContext(Accessor(tenantId).Current);
        await using BplaboralDbContext second = database.CreateContext(Accessor(tenantId).Current);
        PerformanceEvaluation? winner = await first.PerformanceEvaluations
            .SingleOrDefaultAsync(candidate => candidate.Id == evaluationId && candidate.TenantId == tenantId);
        PerformanceEvaluation? loser = await second.PerformanceEvaluations
            .SingleOrDefaultAsync(candidate => candidate.Id == evaluationId && candidate.TenantId == tenantId);
        Assert.NotNull(winner);
        Assert.NotNull(loser);
        winner.Touch();
        await first.SaveChangesAsync();
        loser.Touch();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [SkippableFact]
    public async Task Performance_import_replay_does_not_duplicate_staging_or_quarantine()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,payrollEntryId,objectiveScore,competencyScore",
            $"p-1,{tenantId},{periodId},{payrollEntryId},800,1000",
            $"p-2,{tenantId},99999,{payrollEntryId},500,500");
        PerformanceImportReport first = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        PerformanceImportReport second = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        Assert.True(second.WasIdempotentReplay);
        Assert.Equal(first.BatchId, second.BatchId);

        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Equal(1, await verify.PerformanceImportStagingRows.IgnoreQueryFilters().CountAsync());
        Assert.Equal(1, await verify.PerformanceQuarantineRecords.IgnoreQueryFilters().CountAsync());
        Assert.Single(await verify.LegacyImportBatches.IgnoreQueryFilters().ToListAsync());
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(long PeriodId, long PayrollEntryId)> SeedAsync(BplaboralDbContext context, long tenantId)
    {
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético"));
        AppUser admin = AppUser.Create(
            tenantId, "admin@example.invalid", "admin@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false,
            new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.AppUsers.Add(admin);
        await context.SaveChangesAsync();
        Company company = Company.Create(tenantId, admin.Id, "Empresa sintética", new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.Companies.Add(company);
        Department department = Department.Create(tenantId, "Departamento sintético", DepartmentCategory.Administrative, new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(tenantId, department.Id, DepartmentCategory.Administrative, "Cargo sintético", createdAt: new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.JobRoles.Add(job);
        Period period = Period.Create(tenantId, PeriodKind.Evaluation, "Evaluación 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        PayrollEntry entry = PayrollEntry.Create(tenantId, period.Id, department.Id, job.Id, 1500m, 1500m, 18000m, 0m, new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        context.PayrollEntries.Add(entry);
        await context.SaveChangesAsync();
        return (period.Id, entry.Id);
    }

    private static ITenantContextAccessor Accessor(long tenantId) =>
        new FixedTenantAccessorInstance(new TenantContext(true, false, tenantId, TenantKind.Customer));

    private static TimeProvider FixedTime() => new FixedTimeProviderInstance();

    private sealed class FixedTimeProviderInstance : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    }

    private sealed class FixedTenantAccessorInstance(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}