using Bplaboral.Application.Performance;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Performance;

/// <summary>
/// DES-1…DES-7 use cases. Writes are transactional; finalize recomputes both scores
/// server-side (DES-1), blocks on unrated tasks (DES-2), snapshots the salary base
/// (DES-6) and locks the evaluation. One evaluation per payroll entry per period (DES-7).
/// </summary>
public sealed class PerformanceEvaluationService : IPerformanceEvaluationService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public PerformanceEvaluationService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<PerformanceEvaluationView>> ListAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return [];
        }

        return await this.context.PerformanceEvaluations
            .IgnoreQueryFilters()
            .Where(evaluation => evaluation.TenantId == tenantId)
            .OrderByDescending(evaluation => evaluation.CreatedAt)
            .Select(evaluation => new PerformanceEvaluationView(
                evaluation.Id,
                evaluation.PeriodId,
                evaluation.Period != null ? evaluation.Period.Name : string.Empty,
                evaluation.PayrollEntryId,
                evaluation.Status == PerformanceEvaluationStatus.Finalized ? "Finalizada" : "Borrador",
                evaluation.ObjectiveScore,
                evaluation.CompetencyScore,
                evaluation.SalaryBaseSnapshot,
                evaluation.ObjectiveScore != null
                    ? PerformanceScoreCalculator.CategoryLabel(PerformanceScoreCalculator.Categorize(evaluation.ObjectiveScore.Value))
                    : null,
                evaluation.FinalizedAtUtc,
                Array.Empty<PerformanceObjectiveView>(),
                Array.Empty<PerformanceCompetencyView>()))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<PerformanceEvaluationView?> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return null;
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(id, tenantId.Value, cancellationToken);
        return evaluation is null ? null : ToView(evaluation);
    }

    public async Task<PerformanceResult> CreateAsync(
        long periodId,
        long payrollEntryId,
        IReadOnlyList<IPerformanceEvaluationService.ObjectiveInput> objectives,
        IReadOnlyList<IPerformanceEvaluationService.CompetencyInput> competencies,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        if (objectives.Count is < 1 or > PerformanceScoreCalculator.MaxObjectives)
        {
            return new PerformanceResult(PerformanceOutcome.TooManyObjectives);
        }

        if (competencies.Count is < 1 or > PerformanceScoreCalculator.MaxCompetencies)
        {
            return new PerformanceResult(PerformanceOutcome.TooManyCompetencies);
        }

        if (objectives.Sum(objective => objective.Weight) != PerformanceScoreCalculator.ObjectiveWeightTotal)
        {
            return new PerformanceResult(PerformanceOutcome.ObjectiveWeightsInvalid);
        }

        if (competencies.Sum(competency => competency.Weight) != PerformanceScoreCalculator.CompetencyWeightTotal)
        {
            return new PerformanceResult(PerformanceOutcome.CompetencyWeightsInvalid);
        }

        Period? period = await this.context.Periods.IgnoreQueryFilters().SingleOrDefaultAsync(
            period => period.Id == periodId && period.TenantId == tenantId && period.Kind == PeriodKind.Evaluation,
            cancellationToken);
        if (period is null)
        {
            return new PerformanceResult(PerformanceOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            return new PerformanceResult(PerformanceOutcome.PeriodClosed);
        }

        PayrollEntry? payrollEntry = await this.context.PayrollEntries.IgnoreQueryFilters().SingleOrDefaultAsync(
            entry => entry.Id == payrollEntryId && entry.TenantId == tenantId,
            cancellationToken);
        if (payrollEntry is null)
        {
            return new PerformanceResult(PerformanceOutcome.PayrollEntryNotFound);
        }

        bool exists = await this.context.PerformanceEvaluations.IgnoreQueryFilters().AnyAsync(
            evaluation => evaluation.TenantId == tenantId
                && evaluation.PeriodId == periodId
                && evaluation.PayrollEntryId == payrollEntryId,
            cancellationToken);
        if (exists)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationAlreadyExists);
        }

        // H-01: the header, objectives, tasks and competencies are one aggregate. A validation
        // failure after the first SaveChanges must not leave a partial evaluation behind, because
        // the DES-7 uniqueness check would then block every retry for the same period and entry.
        IExecutionStrategy strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                PerformanceEvaluation evaluation = PerformanceEvaluation.Create(
                    tenantId.Value, periodId, payrollEntryId, this.timeProvider.GetUtcNow());
                this.context.PerformanceEvaluations.Add(evaluation);
                await this.context.SaveChangesAsync(cancellationToken);
                foreach (IPerformanceEvaluationService.ObjectiveInput objectiveInput in objectives)
                {
                    PerformanceObjective objective = PerformanceObjective.Create(
                        tenantId.Value, evaluation.Id, objectiveInput.Name, objectiveInput.Weight);
                    this.context.PerformanceObjectives.Add(objective);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                foreach (IPerformanceEvaluationService.ObjectiveInput objectiveInput in objectives)
                {
                    PerformanceObjective objective = this.context.PerformanceObjectives.Local
                        .First(candidate => candidate.EvaluationId == evaluation.Id && candidate.Name == objectiveInput.Name);
                    foreach (string taskDescription in objectiveInput.TaskDescriptions)
                    {
                        this.context.PerformanceTasks.Add(PerformanceTask.Create(tenantId.Value, objective.Id, taskDescription));
                    }
                }

                foreach (IPerformanceEvaluationService.CompetencyInput competencyInput in competencies)
                {
                    PerformanceCompetency competency = PerformanceCompetency.Create(
                        tenantId.Value, evaluation.Id, competencyInput.Name, competencyInput.Weight);
                    this.context.PerformanceCompetencies.Add(competency);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                PerformanceEvaluationView? reloaded = ToView(
                    (await this.LoadEvaluationWithDetailsAsync(evaluation.Id, tenantId.Value, cancellationToken))!);
                await transaction.CommitAsync(cancellationToken);
                return new PerformanceResult(PerformanceOutcome.Success, reloaded);
            }
            catch (ArgumentException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new PerformanceResult(PerformanceOutcome.InvalidInput);
            }
        });
    }

    public async Task<PerformanceResult> RateTaskAsync(long evaluationId, long taskId, int quality, CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceTask? task = evaluation.Objectives.SelectMany(objective => objective.Tasks)
            .SingleOrDefault(task => task.Id == taskId && task.TenantId == tenantId);
        if (task is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        try
        {
            task.Rate(quality);
            evaluation.Touch();
            await this.context.SaveChangesAsync(cancellationToken);
            return new PerformanceResult(PerformanceOutcome.Success, ToView(evaluation));
        }
        catch (ArgumentOutOfRangeException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> RateCompetencyAsync(long evaluationId, long competencyId, int rango, CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceCompetency? competency = evaluation.Competencies
            .SingleOrDefault(candidate => candidate.Id == competencyId && candidate.TenantId == tenantId);
        if (competency is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        try
        {
            competency.Rate(rango);
            evaluation.Touch();
            await this.context.SaveChangesAsync(cancellationToken);
            return new PerformanceResult(PerformanceOutcome.Success, ToView(evaluation));
        }
        catch (ArgumentOutOfRangeException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> FinalizeAsync(long evaluationId, CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        // DES-2: finalize is blocked while any task is unrated.
        if (evaluation.Objectives.SelectMany(objective => objective.Tasks).Any(task => task.Quality is null))
        {
            return new PerformanceResult(PerformanceOutcome.UnratedTasks);
        }

        // DES-5: every competency needs a rango before the competency score exists.
        if (evaluation.Competencies.Any(competency => competency.Rango is null))
        {
            return new PerformanceResult(PerformanceOutcome.UnratedTasks);
        }

        int objectiveWeightTotal = evaluation.Objectives.Sum(objective => objective.Weight);
        if (objectiveWeightTotal != PerformanceScoreCalculator.ObjectiveWeightTotal)
        {
            return new PerformanceResult(PerformanceOutcome.ObjectiveWeightsInvalid);
        }

        int competencyWeightTotal = evaluation.Competencies.Sum(competency => competency.Weight);
        if (competencyWeightTotal != PerformanceScoreCalculator.CompetencyWeightTotal)
        {
            return new PerformanceResult(PerformanceOutcome.CompetencyWeightsInvalid);
        }

        PayrollEntry? payrollEntry = await this.context.PayrollEntries.IgnoreQueryFilters().SingleOrDefaultAsync(
            entry => entry.Id == evaluation.PayrollEntryId && entry.TenantId == tenantId,
            cancellationToken);
        if (payrollEntry is null)
        {
            return new PerformanceResult(PerformanceOutcome.PayrollEntryNotFound);
        }

        try
        {
            var objectiveInputs = evaluation.Objectives
                .Select(objective => (objective.Weight, (IReadOnlyList<int>)objective.Tasks.Select(task => task.Quality!.Value).ToArray()))
                .ToArray();
            var competencyInputs = evaluation.Competencies
                .Select(competency => (competency.Weight, competency.Rango!.Value))
                .ToArray();
            decimal objectiveScore = PerformanceScoreCalculator.ObjectiveScore(objectiveInputs);
            decimal competencyScore = PerformanceScoreCalculator.CompetencyScore(competencyInputs);
            DateTimeOffset now = this.timeProvider.GetUtcNow();
            evaluation.Finalize(
                objectiveScore,
                competencyScore,
                payrollEntry.BaseSalary,
                now);

            // DES-8: each finalize appends a normalized revision row capturing the state.
            int nextSequence = await this.context.PerformanceRevisions.IgnoreQueryFilters()
                .Where(revision => revision.TenantId == tenantId.Value && revision.EvaluationId == evaluation.Id)
                .CountAsync(cancellationToken);
            this.context.PerformanceRevisions.Add(PerformanceRevision.Create(
                tenantId.Value,
                evaluation.Id,
                nextSequence + 1,
                objectiveScore,
                competencyScore,
                (int)PerformanceScoreCalculator.Categorize(objectiveScore),
                payrollEntry.BaseSalary,
                now));
            await this.context.SaveChangesAsync(cancellationToken);
            return new PerformanceResult(PerformanceOutcome.Success, ToView(evaluation));
        }
        catch (ArgumentException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> AddObjectiveAsync(
        long evaluationId,
        string name,
        int weight,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        if (evaluation.Objectives.Count >= PerformanceScoreCalculator.MaxObjectives)
        {
            return new PerformanceResult(PerformanceOutcome.TooManyObjectives);
        }

        try
        {
            PerformanceObjective objective = PerformanceObjective.Create(tenantId.Value, evaluationId, name, weight);
            this.context.PerformanceObjectives.Add(objective);
            await this.context.SaveChangesAsync(cancellationToken);
            return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
        }
        catch (ArgumentException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> UpdateObjectiveAsync(
        long evaluationId,
        long objectiveId,
        string name,
        int weight,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceObjective? objective = evaluation.Objectives.SingleOrDefault(candidate => candidate.Id == objectiveId);
        if (objective is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        try
        {
            objective.Update(name, weight);
            await this.context.SaveChangesAsync(cancellationToken);
            return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
        }
        catch (ArgumentException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> DeleteObjectiveAsync(
        long evaluationId,
        long objectiveId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceObjective? objective = evaluation.Objectives.SingleOrDefault(candidate => candidate.Id == objectiveId);
        if (objective is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        // H-04: the legacy delete removed the objective and its tasks; the FK cascade keeps that.
        this.context.PerformanceObjectives.Remove(objective);
        await this.context.SaveChangesAsync(cancellationToken);
        return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
    }

    public async Task<PerformanceResult> AddTaskAsync(
        long evaluationId,
        long objectiveId,
        string description,
        DateOnly? startDate,
        DateOnly? dueDate,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceObjective? objective = evaluation.Objectives.SingleOrDefault(candidate => candidate.Id == objectiveId);
        if (objective is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        try
        {
            PerformanceTask task = PerformanceTask.Create(tenantId.Value, objectiveId, description, startDate, dueDate);
            this.context.PerformanceTasks.Add(task);
            await this.context.SaveChangesAsync(cancellationToken);
            return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
        }
        catch (ArgumentException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> UpdateTaskAsync(
        long evaluationId,
        long taskId,
        IPerformanceEvaluationService.TaskDetailsInput details,
        IReadOnlyList<IPerformanceEvaluationService.TaskRevisionInput> revisions,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceTask? task = evaluation.Objectives.SelectMany(objective => objective.Tasks)
            .SingleOrDefault(candidate => candidate.Id == taskId);
        if (task is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        // H-04: a repeated sequence would make the 1–3 slot ambiguous; reject it before mutating.
        if (revisions.Select(revision => revision.Sequence).Distinct().Count() != revisions.Count)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }

        try
        {
            task.UpdateDetails(
                details.Description,
                details.StartDate,
                details.DueDate,
                details.AchievedPercent,
                details.EvaluatedOpinion,
                details.SupervisorOpinion,
                details.ImprovementPlan);

            DateTimeOffset now = this.timeProvider.GetUtcNow();
            foreach (IPerformanceEvaluationService.TaskRevisionInput input in revisions)
            {
                PerformanceTaskRevision? existing = task.Revisions.SingleOrDefault(
                    candidate => candidate.Sequence == input.Sequence);
                string? comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment;

                if (input.ReviewDate is null && comment is null)
                {
                    if (existing is not null)
                    {
                        this.context.PerformanceTaskRevisions.Remove(existing);
                    }

                    continue;
                }

                if (existing is null)
                {
                    this.context.PerformanceTaskRevisions.Add(PerformanceTaskRevision.Create(
                        tenantId.Value, task.Id, input.Sequence, input.ReviewDate, input.Comment, now));
                }
                else
                {
                    existing.Update(input.ReviewDate, input.Comment, now);
                }
            }

            // One SaveChanges keeps the task edit and its reviews atomic.
            await this.context.SaveChangesAsync(cancellationToken);
            return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
        }
        catch (ArgumentException)
        {
            return new PerformanceResult(PerformanceOutcome.InvalidInput);
        }
    }

    public async Task<PerformanceResult> DeleteTaskAsync(
        long evaluationId,
        long taskId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, PerformanceOutcome? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return new PerformanceResult(error ?? PerformanceOutcome.NotAuthenticated);
        }

        PerformanceEvaluation? evaluation = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId.Value, cancellationToken);
        if (evaluation is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        if (evaluation.Status == PerformanceEvaluationStatus.Finalized)
        {
            return new PerformanceResult(PerformanceOutcome.EvaluationFinalized);
        }

        PerformanceTask? task = evaluation.Objectives.SelectMany(objective => objective.Tasks)
            .SingleOrDefault(candidate => candidate.Id == taskId);
        if (task is null)
        {
            return new PerformanceResult(PerformanceOutcome.NotFound);
        }

        this.context.PerformanceTasks.Remove(task);
        await this.context.SaveChangesAsync(cancellationToken);
        return await this.ReloadedAsync(evaluationId, tenantId.Value, cancellationToken);
    }

    private async Task<PerformanceResult> ReloadedAsync(long evaluationId, long tenantId, CancellationToken cancellationToken)
    {
        PerformanceEvaluation? reloaded = await this.LoadEvaluationWithDetailsAsync(evaluationId, tenantId, cancellationToken);
        return reloaded is null
            ? new PerformanceResult(PerformanceOutcome.NotFound)
            : new PerformanceResult(PerformanceOutcome.Success, ToView(reloaded));
    }

    private Task<PerformanceEvaluation?> LoadEvaluationWithDetailsAsync(long id, long tenantId, CancellationToken cancellationToken)
    {
        return this.context.PerformanceEvaluations
            .IgnoreQueryFilters()
            .Include(evaluation => evaluation.Objectives)
                .ThenInclude(objective => objective.Tasks)
                    .ThenInclude(task => task.Revisions)
            .Include(evaluation => evaluation.Competencies)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.TenantId == tenantId, cancellationToken);
    }

    private (long? TenantId, PerformanceOutcome? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, PerformanceOutcome.NotAuthenticated);
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, PerformanceOutcome.ReferenceTenant);
        }

        return (current.TenantId, null);
    }

    private static PerformanceEvaluationView ToView(PerformanceEvaluation evaluation)
    {
        return new PerformanceEvaluationView(
            evaluation.Id,
            evaluation.PeriodId,
            evaluation.Period != null ? evaluation.Period.Name : string.Empty,
            evaluation.PayrollEntryId,
            evaluation.Status == PerformanceEvaluationStatus.Finalized ? "Finalizada" : "Borrador",
            evaluation.ObjectiveScore,
            evaluation.CompetencyScore,
            evaluation.SalaryBaseSnapshot,
            evaluation.ObjectiveScore != null
                ? PerformanceScoreCalculator.CategoryLabel(PerformanceScoreCalculator.Categorize(evaluation.ObjectiveScore.Value))
                : null,
            evaluation.FinalizedAtUtc,
            evaluation.Objectives
                .Select(objective => new PerformanceObjectiveView(
                    objective.Id,
                    objective.Name,
                    objective.Weight,
                    objective.Tasks
                        .Select(task => new PerformanceTaskView(
                            task.Id,
                            objective.Id,
                            task.Description,
                            task.Quality,
                            task.StartDate,
                            task.DueDate,
                            task.AchievedPercent,
                            task.EvaluatedOpinion,
                            task.SupervisorOpinion,
                            task.ImprovementPlan,
                            task.Revisions
                                .OrderBy(revision => revision.Sequence)
                                .Select(revision => new PerformanceTaskRevisionView(
                                    revision.Id, revision.Sequence, revision.ReviewDate, revision.Comment))
                                .ToArray()))
                        .ToArray()))
                .ToArray(),
            evaluation.Competencies
                .Select(competency => new PerformanceCompetencyView(
                    competency.Id, competency.Name, competency.Weight, competency.Rango))
                .ToArray());
    }
}