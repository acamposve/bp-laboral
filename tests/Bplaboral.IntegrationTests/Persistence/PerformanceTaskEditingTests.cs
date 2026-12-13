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
/// H-04 PostgreSQL tests: the legacy task fields (dates, logro, opinions, plan) and the three
/// dated reviews are preserved, and the legacy add/edit/delete operations stay inside a draft
/// evaluation. Synthetic data only.
/// </summary>
public sealed class PerformanceTaskEditingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Task_details_and_three_reviews_round_trip_h4()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceEvaluationView created = await CreateEvaluationAsync(service, periodId, payrollEntryId);
        long taskId = created.Objectives.Single().Tasks.Single().Id;

        PerformanceResult updated = await service.UpdateTaskAsync(
            created.Id,
            taskId,
            new IPerformanceEvaluationService.TaskDetailsInput(
                "Tarea editada",
                new DateOnly(2026, 1, 5),
                new DateOnly(2026, 1, 20),
                75,
                "Opinión del evaluado",
                "Opinión del supervisor",
                "Plan de mejora"),
            [
                new IPerformanceEvaluationService.TaskRevisionInput(1, new DateOnly(2026, 1, 10), "Revisión 1"),
                new IPerformanceEvaluationService.TaskRevisionInput(2, new DateOnly(2026, 1, 15), "Revisión 2"),
                new IPerformanceEvaluationService.TaskRevisionInput(3, new DateOnly(2026, 1, 18), "Revisión 3"),
            ]);

        Assert.Equal(PerformanceOutcome.Success, updated.Outcome);
        PerformanceTaskView task = updated.Evaluation!.Objectives.Single().Tasks.Single();
        Assert.Equal("Tarea editada", task.Description);
        Assert.Equal(new DateOnly(2026, 1, 5), task.StartDate);
        Assert.Equal(new DateOnly(2026, 1, 20), task.DueDate);
        Assert.Equal(75, task.AchievedPercent);
        Assert.Equal("Opinión del evaluado", task.EvaluatedOpinion);
        Assert.Equal("Opinión del supervisor", task.SupervisorOpinion);
        Assert.Equal("Plan de mejora", task.ImprovementPlan);
        Assert.Equal([1, 2, 3], task.Revisions.Select(revision => revision.Sequence).ToArray());

        // Editing a slot updates it; clearing a slot removes its row (the legacy screen emptied it).
        PerformanceResult edited = await service.UpdateTaskAsync(
            created.Id,
            taskId,
            new IPerformanceEvaluationService.TaskDetailsInput(
                "Tarea editada", null, null, 80, null, null, null),
            [
                new IPerformanceEvaluationService.TaskRevisionInput(2, new DateOnly(2026, 1, 16), "Revisión 2 bis"),
                new IPerformanceEvaluationService.TaskRevisionInput(3, null, null),
            ]);

        Assert.Equal(PerformanceOutcome.Success, edited.Outcome);
        PerformanceTaskView reloaded = edited.Evaluation!.Objectives.Single().Tasks.Single();
        Assert.Equal(80, reloaded.AchievedPercent);
        Assert.Equal(2, reloaded.Revisions.Count);
        Assert.Equal("Revisión 2 bis", reloaded.Revisions.Single(revision => revision.Sequence == 2).Comment);
    }

    [SkippableFact]
    public async Task Objectives_and_tasks_can_be_added_edited_and_deleted_h4()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceEvaluationView created = await CreateEvaluationAsync(service, periodId, payrollEntryId);

        PerformanceResult added = await service.AddObjectiveAsync(created.Id, "Objetivo 2", 50);
        Assert.Equal(PerformanceOutcome.Success, added.Outcome);
        long objectiveId = added.Evaluation!.Objectives.Single(objective => objective.Name == "Objetivo 2").Id;
        Assert.Equal(2, added.Evaluation.Objectives.Count);

        PerformanceResult renamed = await service.UpdateObjectiveAsync(created.Id, objectiveId, "Objetivo 2 bis", 60);
        Assert.Equal(PerformanceOutcome.Success, renamed.Outcome);
        Assert.Equal(60, renamed.Evaluation!.Objectives.Single(objective => objective.Id == objectiveId).Weight);

        PerformanceResult taskAdded = await service.AddTaskAsync(
            created.Id,
            objectiveId,
            "Tarea nueva",
            new DateOnly(2026, 2, 1),
            new DateOnly(2026, 2, 28));
        Assert.Equal(PerformanceOutcome.Success, taskAdded.Outcome);
        PerformanceObjectiveView objective = taskAdded.Evaluation!.Objectives.Single(candidate => candidate.Id == objectiveId);
        PerformanceTaskView task = Assert.Single(objective.Tasks);
        Assert.Equal(new DateOnly(2026, 2, 1), task.StartDate);

        PerformanceResult taskDeleted = await service.DeleteTaskAsync(created.Id, task.Id);
        Assert.Equal(PerformanceOutcome.Success, taskDeleted.Outcome);
        Assert.Empty(taskDeleted.Evaluation!.Objectives.Single(candidate => candidate.Id == objectiveId).Tasks);

        PerformanceResult objectiveDeleted = await service.DeleteObjectiveAsync(created.Id, objectiveId);
        Assert.Equal(PerformanceOutcome.Success, objectiveDeleted.Outcome);
        Assert.Single(objectiveDeleted.Evaluation!.Objectives);

        // The original objective and its task survive the sibling delete.
        Assert.Equal("Objetivo", objectiveDeleted.Evaluation.Objectives.Single().Name);
        Assert.Single(objectiveDeleted.Evaluation.Objectives.Single().Tasks);
    }

    [SkippableFact]
    public async Task Finalized_evaluation_rejects_structural_edits_h4()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceEvaluationView created = await CreateEvaluationAsync(service, periodId, payrollEntryId);
        PerformanceTaskView task = created.Objectives.Single().Tasks.Single();
        PerformanceCompetencyView competency = created.Competencies.Single();

        Assert.Equal(PerformanceOutcome.Success, (await service.RateTaskAsync(created.Id, task.Id, 4)).Outcome);
        Assert.Equal(PerformanceOutcome.Success, (await service.RateCompetencyAsync(created.Id, competency.Id, 5)).Outcome);
        Assert.Equal(PerformanceOutcome.Success, (await service.FinalizeAsync(created.Id)).Outcome);

        var details = new IPerformanceEvaluationService.TaskDetailsInput("Tarea bloqueada", null, null, null, null, null, null);
        Assert.Equal(
            PerformanceOutcome.EvaluationFinalized,
            (await service.UpdateTaskAsync(created.Id, task.Id, details, [])).Outcome);
        Assert.Equal(
            PerformanceOutcome.EvaluationFinalized,
            (await service.AddObjectiveAsync(created.Id, "Tarde", 0)).Outcome);
        Assert.Equal(
            PerformanceOutcome.EvaluationFinalized,
            (await service.DeleteTaskAsync(created.Id, task.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Invalid_task_details_are_rejected_h4()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), NowProvider());
        PerformanceEvaluationView created = await CreateEvaluationAsync(service, periodId, payrollEntryId);
        long taskId = created.Objectives.Single().Tasks.Single().Id;

        Assert.Equal(
            PerformanceOutcome.InvalidInput,
            (await service.UpdateTaskAsync(
                created.Id,
                taskId,
                new IPerformanceEvaluationService.TaskDetailsInput("Tarea", null, null, 101, null, null, null),
                [])).Outcome);

        Assert.Equal(
            PerformanceOutcome.InvalidInput,
            (await service.UpdateTaskAsync(
                created.Id,
                taskId,
                new IPerformanceEvaluationService.TaskDetailsInput(
                    "Tarea", new DateOnly(2026, 2, 10), new DateOnly(2026, 2, 1), null, null, null, null),
                [])).Outcome);

        Assert.Equal(
            PerformanceOutcome.InvalidInput,
            (await service.UpdateTaskAsync(
                created.Id,
                taskId,
                new IPerformanceEvaluationService.TaskDetailsInput("Tarea", null, null, null, null, null, null),
                [
                    new IPerformanceEvaluationService.TaskRevisionInput(1, null, "A"),
                    new IPerformanceEvaluationService.TaskRevisionInput(1, null, "B"),
                ])).Outcome);

        Assert.Equal(
            PerformanceOutcome.InvalidInput,
            (await service.UpdateTaskAsync(
                created.Id,
                taskId,
                new IPerformanceEvaluationService.TaskDetailsInput("Tarea", null, null, null, null, null, null),
                [new IPerformanceEvaluationService.TaskRevisionInput(4, null, "Fuera de rango")])).Outcome);

        Assert.Equal(
            PerformanceOutcome.InvalidInput,
            (await service.UpdateTaskAsync(
                created.Id,
                taskId,
                new IPerformanceEvaluationService.TaskDetailsInput("Tarea", null, null, null, null, null, null),
                [new IPerformanceEvaluationService.TaskRevisionInput(1, null, new string('x', 256))])).Outcome);
    }

    private static async Task<PerformanceEvaluationView> CreateEvaluationAsync(
        PerformanceEvaluationService service,
        long periodId,
        long payrollEntryId)
    {
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        return created.Evaluation!;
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
        PayrollEntry entry = PayrollEntry.Create(tenantId, period.Id, department.Id, job.Id, 1400m, 1500m, 18000m, 0m, Now);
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