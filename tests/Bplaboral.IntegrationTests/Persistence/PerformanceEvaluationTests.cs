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
/// DES-1…DES-7 PostgreSQL tests: server-side finalize with DES-2 blocking, DES-7 uniqueness,
/// DES-6 salary snapshot and tenant scoping.
/// </summary>
public sealed class PerformanceEvaluationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Finalize_is_blocked_while_tasks_are_unrated_des2()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo sintético", 200, ["Tarea 1", "Tarea 2"])],
            [new IPerformanceEvaluationService.CompetencyInput("Liderazgo sintético", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        long evaluationId = created.Evaluation!.Id;

        Assert.Equal(PerformanceOutcome.UnratedTasks, (await service.FinalizeAsync(evaluationId)).Outcome);

        PerformanceEvaluationView? evaluation = await service.GetAsync(evaluationId);
        Assert.NotNull(evaluation);
        Assert.Equal(2, Assert.Single(evaluation.Objectives).Tasks.Count);
        PerformanceTaskView task = Assert.Single(evaluation.Objectives).Tasks[0];
        Assert.Equal(PerformanceOutcome.Success, (await service.RateTaskAsync(evaluationId, task.Id, 4)).Outcome);
        Assert.Equal(PerformanceOutcome.UnratedTasks, (await service.FinalizeAsync(evaluationId)).Outcome);
    }

    [SkippableFact]
    public async Task Finalize_computes_scores_server_side_and_locks_des1()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1", "Tarea 2"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        long evaluationId = created.Evaluation!.Id;
        PerformanceEvaluationView? view = await service.GetAsync(evaluationId);
        PerformanceObjectiveView objective = Assert.Single(view!.Objectives);
        long competencyId = Assert.Single(view.Competencies).Id;
        foreach (PerformanceTaskView task in objective.Tasks)
        {
            Assert.Equal(PerformanceOutcome.Success, (await service.RateTaskAsync(evaluationId, task.Id, 4)).Outcome);
        }

        await service.RateCompetencyAsync(evaluationId, competencyId, 5);

        PerformanceResult finalized = await service.FinalizeAsync(evaluationId);

        Assert.Equal(PerformanceOutcome.Success, finalized.Outcome);
        // 2 tasks × (200/2) × 4 = 800; competency 200 × 5 = 1000.
        Assert.Equal(800m, finalized.Evaluation!.ObjectiveScore);
        Assert.Equal(1000m, finalized.Evaluation!.CompetencyScore);
        Assert.Equal("Bueno", finalized.Evaluation!.CategoryLabel);
        // H-02/DES-6: the snapshot is the base salary, not the monthly income.
        Assert.Equal(1400m, finalized.Evaluation!.SalaryBaseSnapshot);

        // DES-1: locked. Rating after finalize is rejected.
        Assert.Equal(
            PerformanceOutcome.EvaluationFinalized,
            (await service.RateTaskAsync(evaluationId, objective.Tasks[0].Id, 5)).Outcome);
        Assert.Equal(PerformanceOutcome.EvaluationFinalized, (await service.FinalizeAsync(evaluationId)).Outcome);
    }

    [SkippableFact]
    public async Task One_evaluation_per_payroll_entry_per_period_des7()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        var objectives = new[] { new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"]) };
        var competencies = new[] { new IPerformanceEvaluationService.CompetencyInput("Competencia", 200) };

        Assert.Equal(PerformanceOutcome.Success, (await service.CreateAsync(periodId, payrollEntryId, objectives, competencies)).Outcome);
        Assert.Equal(PerformanceOutcome.EvaluationAlreadyExists, (await service.CreateAsync(periodId, payrollEntryId, objectives, competencies)).Outcome);
    }

    [SkippableFact]
    public async Task Evaluations_are_tenant_scoped()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente"));
        await context.SaveChangesAsync();
        (long periodId, long payrollEntryId) = await SeedAsync(context, 10);
        var ownerService = new PerformanceEvaluationService(context, Accessor(10), NowProvider());
        PerformanceResult created = await ownerService.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        long evaluationId = created.Evaluation!.Id;

        var otherService = new PerformanceEvaluationService(context, Accessor(11), NowProvider());
        Assert.Null(await otherService.GetAsync(evaluationId));
        Assert.Empty(await otherService.ListAsync());
        Assert.Equal(PerformanceOutcome.NotFound, (await otherService.RateTaskAsync(evaluationId, 1, 3)).Outcome);
        Assert.Equal(PerformanceOutcome.NotFound, (await otherService.FinalizeAsync(evaluationId)).Outcome);
    }

    [SkippableFact]
    public async Task Weights_must_sum_to_200_at_create()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());

        Assert.Equal(
            PerformanceOutcome.ObjectiveWeightsInvalid,
            (await service.CreateAsync(
                periodId,
                payrollEntryId,
                [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 100, ["Tarea 1"])],
                [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)])).Outcome);
        Assert.Equal(
            PerformanceOutcome.CompetencyWeightsInvalid,
            (await service.CreateAsync(
                periodId,
                payrollEntryId,
                [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
                [new IPerformanceEvaluationService.CompetencyInput("Competencia", 150)])).Outcome);
    }

    [SkippableFact]
    public async Task Failed_create_does_not_leave_a_partial_evaluation_h1()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());

        // The objective name is invalid and is rejected after the header has already been saved.
        PerformanceResult failed = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput(" ", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.InvalidInput, failed.Outcome);

        // H-01: nothing survives, so the DES-7 uniqueness check cannot block the retry.
        Assert.Equal(0, await context.PerformanceEvaluations.IgnoreQueryFilters().CountAsync());

        PerformanceResult retried = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, retried.Outcome);
        Assert.Equal(1, await context.PerformanceEvaluations.IgnoreQueryFilters().CountAsync());
    }

    private static async Task<(long PeriodId, long PayrollEntryId)> SeedAsync(BplaboralDbContext context, long tenantId)
    {
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético"));
        AppUser admin = AppUser.Create(tenantId, "admin@example.invalid", "admin@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(admin);
        await context.SaveChangesAsync();
        Company company = Company.Create(tenantId, admin.Id, "Empresa sintética", Now);
        context.Companies.Add(company);
        Department department = Department.Create(tenantId, "Departamento sintético", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(tenantId, department.Id, DepartmentCategory.Administrative, "Cargo sintético", createdAt: Now);
        context.JobRoles.Add(job);
        Period period = Period.Create(tenantId, PeriodKind.Evaluation, "Evaluación 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        PayrollEntry entry = PayrollEntry.Create(
            tenantId, period.Id, department.Id, job.Id, 1400m, 1500m, 18000m, 0m, Now);
        context.PayrollEntries.Add(entry);
        await context.SaveChangesAsync();
        return (period.Id, entry.Id);
    }

    private static ITenantContextAccessor Accessor(long tenantId) =>
        new FixedTenantAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer));

    private static TimeProvider NowProvider() => new FixedTimeProvider(Now);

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