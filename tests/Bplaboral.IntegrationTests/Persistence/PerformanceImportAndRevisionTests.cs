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
/// DES-8/DES-9 integration tests against PostgreSQL: finalize appends a normalized revision
/// (DES-8) and the staged legacy import quarantines orphan/misparented rows (DES-9).
/// All fixtures are synthetic (A-002).
/// </summary>
public sealed class PerformanceImportAndRevisionTests
{
    [SkippableFact]
    public async Task Finalize_appends_a_normalized_revision_des8()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), FixedTime());

        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1", "Tarea 2"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        long evaluationId = created.Evaluation!.Id;
        PerformanceEvaluationView? view = await service.GetAsync(evaluationId);
        long competencyId = Assert.Single(view!.Competencies).Id;
        foreach (PerformanceTaskView task in Assert.Single(view.Objectives).Tasks)
        {
            await service.RateTaskAsync(evaluationId, task.Id, 4);
        }

        await service.RateCompetencyAsync(evaluationId, competencyId, 5);
        Assert.Equal(PerformanceOutcome.Success, (await service.FinalizeAsync(evaluationId)).Outcome);

        await using BplaboralDbContext verify = database.CreateContext();
        PerformanceRevision revision = Assert.Single(
            await verify.PerformanceRevisions.IgnoreQueryFilters().ToListAsync());
        Assert.Equal(tenantId, revision.TenantId);
        Assert.Equal(evaluationId, revision.EvaluationId);
        Assert.Equal(1, revision.Sequence);
        Assert.Equal(800m, revision.ObjectiveScore);
        Assert.Equal(1000m, revision.CompetencyScore);
        Assert.Equal((int)PerformanceCategory.Good, revision.Category);
        Assert.Equal(1500m, revision.SalaryBaseSnapshot);
    }

    [SkippableFact]
    public async Task Import_stages_valid_rows_and_quarantines_orphans_des9()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        await context.SaveChangesAsync();
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,payrollEntryId,objectiveScore,competencyScore",
            $"p-1,{tenantId},{periodId},{payrollEntryId},800,1000",
            $"p-2,{tenantId},99999,{payrollEntryId},500,500",
            $"p-5,{tenantId},{periodId},99999,500,500",
            $"p-6,11,{periodId},{payrollEntryId},500,500",
            $"p-7,999,{periodId},{payrollEntryId},500,500",
            $"p-4,{tenantId},{periodId},{payrollEntryId},1200,100",
            "p-4,10,1,1,abc,100",
            ",10,1,1,100,100",
            $"p-1,{tenantId},{periodId},{payrollEntryId},100,100");
        PerformanceImportResult result = await service.ImportAsync(
            new MemoryStream(Encoding.UTF8.GetBytes(csv)));
        Assert.Equal(PerformanceImportOutcome.Success, result.Outcome);
        Assert.NotNull(result.Report);
        Assert.Equal(9, result.Report!.InputRows);
        Assert.Equal(1, result.Report.StagedRows);
        Assert.Equal(8, result.Report.QuarantinedRows);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.MissingPayrollEntry);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.MisparentedTenant);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.UnknownTenant);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.InvalidScore);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.MissingRowId);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.DuplicateRowId);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PerformanceQuarantineReason.InvalidScore);

        // The import never writes live evaluation rows.
        Assert.Equal(0, await context.PerformanceEvaluations.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Import_is_idempotent_by_checksum()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,payrollEntryId,objectiveScore,competencyScore",
            $"p-1,{tenantId},{periodId},{payrollEntryId},800,1000");
        PerformanceImportReport first = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        PerformanceImportReport second = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        Assert.True(second.WasIdempotentReplay);
        Assert.Equal(first.BatchId, second.BatchId);
        Assert.Equal(first.StagedRows, second.StagedRows);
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

    private static TimeProvider FixedTime() =>
        new FixedTimeProviderInstance();

    private sealed class FixedTimeProviderInstance : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    }

    private sealed class FixedTenantAccessorInstance(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}