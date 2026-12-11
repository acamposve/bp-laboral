using Bplaboral.Domain.Performance;

namespace Bplaboral.Application.Performance;

public sealed record PerformanceTaskView(
    long Id,
    long ObjectiveId,
    string Description,
    int? Quality);

public sealed record PerformanceObjectiveView(
    long Id,
    string Name,
    int Weight,
    IReadOnlyList<PerformanceTaskView> Tasks);

public sealed record PerformanceCompetencyView(
    long Id,
    string Name,
    int Weight,
    int? Rango);

public sealed record PerformanceEvaluationView(
    long Id,
    long PeriodId,
    string PeriodName,
    long PayrollEntryId,
    string Status,
    decimal? ObjectiveScore,
    decimal? CompetencyScore,
    decimal? SalaryBaseSnapshot,
    string? CategoryLabel,
    DateTimeOffset? FinalizedAtUtc,
    IReadOnlyList<PerformanceObjectiveView> Objectives,
    IReadOnlyList<PerformanceCompetencyView> Competencies);

public enum PerformanceOutcome
{
    Success = 0,
    NotFound = 1,
    InvalidInput = 2,
    NotAuthenticated = 3,
    ReferenceTenant = 4,
    PeriodNotFound = 5,
    PeriodClosed = 6,
    PayrollEntryNotFound = 7,
    EvaluationAlreadyExists = 8,
    EvaluationFinalized = 9,
    UnratedTasks = 10,
    ObjectiveWeightsInvalid = 11,
    CompetencyWeightsInvalid = 12,
    TooManyObjectives = 13,
    TooManyCompetencies = 14,
    ScoreOutOfRange = 15,
}

public sealed record PerformanceResult(PerformanceOutcome Outcome, PerformanceEvaluationView? Evaluation = null);

/// <summary>
/// DES-1…DES-7 use cases for the performance evaluation module. All operations are
/// tenant-scoped; finalize recomputes scores server-side and locks the evaluation (DES-1).
/// </summary>
public interface IPerformanceEvaluationService
{
    Task<IReadOnlyList<PerformanceEvaluationView>> ListAsync(CancellationToken cancellationToken = default);

    Task<PerformanceEvaluationView?> GetAsync(long id, CancellationToken cancellationToken = default);

    Task<PerformanceResult> CreateAsync(
        long periodId,
        long payrollEntryId,
        IReadOnlyList<ObjectiveInput> objectives,
        IReadOnlyList<CompetencyInput> competencies,
        CancellationToken cancellationToken = default);

    Task<PerformanceResult> RateTaskAsync(long evaluationId, long taskId, int quality, CancellationToken cancellationToken = default);

    Task<PerformanceResult> RateCompetencyAsync(long evaluationId, long competencyId, int rango, CancellationToken cancellationToken = default);

    Task<PerformanceResult> FinalizeAsync(long evaluationId, CancellationToken cancellationToken = default);

    public sealed record ObjectiveInput(string Name, int Weight, IReadOnlyList<string> TaskDescriptions);

    public sealed record CompetencyInput(string Name, int Weight);
}