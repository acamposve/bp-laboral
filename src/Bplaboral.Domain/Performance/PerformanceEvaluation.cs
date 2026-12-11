using Bplaboral.Domain.Payroll;

namespace Bplaboral.Domain.Performance;

/// <summary>Lifecycle of an evaluation. DES-1: finalizing locks the evaluation.</summary>
public enum PerformanceEvaluationStatus
{
    Draft = 1,
    Finalized = 2,
}

/// <summary>
/// DES-1/DES-3/DES-6/DES-7: one evaluation of a payroll entry inside an Evaluation period.
/// The score is recomputed server-side at finalize and then locked (DES-1); scores persist
/// as numeric(7,2) (DES-3); the salary base is snapshotted at finalize time (DES-6); one
/// evaluation exists per payroll entry per period (DES-7, enforced by a unique index).
/// </summary>
public sealed class PerformanceEvaluation
{
    public const int MaxNoteLength = 1000;

    private PerformanceEvaluation()
    {
    }

    private PerformanceEvaluation(long tenantId, long periodId, long payrollEntryId, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.PayrollEntryId = payrollEntryId;
        this.Status = PerformanceEvaluationStatus.Draft;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    public long PayrollEntryId { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public Period? Period { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public PayrollEntry? PayrollEntry { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public ICollection<PerformanceObjective> Objectives { get; private set; } = [];

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public ICollection<PerformanceCompetency> Competencies { get; private set; } = [];

    public PerformanceEvaluationStatus Status { get; private set; }

    /// <summary>DES-3: numeric(7,2); null until the evaluation is finalized.</summary>
    public decimal? ObjectiveScore { get; private set; }

    /// <summary>DES-5: separate competency score; never combined with the objective score.</summary>
    public decimal? CompetencyScore { get; private set; }

    /// <summary>DES-6: salary base snapshot at evaluation time, 2 dp, server-side.</summary>
    public decimal? SalaryBaseSnapshot { get; private set; }

    public DateTimeOffset? FinalizedAtUtc { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static PerformanceEvaluation Create(
        long tenantId,
        long periodId,
        long payrollEntryId,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || periodId <= 0 || payrollEntryId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        return new PerformanceEvaluation(tenantId, periodId, payrollEntryId, now);
    }

    /// <summary>
    /// DES-1: finalize recomputes both scores server-side, snapshots the salary base (DES-6)
    /// and locks the evaluation. DES-2 blocking (unrated tasks) is enforced by the service,
    /// which owns the task rows.
    /// </summary>
    public void Finalize(
        decimal objectiveScore,
        decimal competencyScore,
        decimal salaryBaseSnapshot,
        DateTimeOffset now)
    {
        if (this.Status == PerformanceEvaluationStatus.Finalized)
        {
            throw new InvalidOperationException("The evaluation is already finalized and locked.");
        }

        if (objectiveScore < 0m || objectiveScore > PerformanceScoreCalculator.MaxScore
            || competencyScore < 0m || competencyScore > PerformanceScoreCalculator.MaxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(objectiveScore), "Scores must be within [0, 1000].");
        }

        if (salaryBaseSnapshot < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(salaryBaseSnapshot));
        }

        this.ObjectiveScore = PerformanceScoreCalculator.Round(objectiveScore);
        this.CompetencyScore = PerformanceScoreCalculator.Round(competencyScore);
        this.SalaryBaseSnapshot = PerformanceScoreCalculator.Round(salaryBaseSnapshot);
        this.Status = PerformanceEvaluationStatus.Finalized;
        this.FinalizedAtUtc = now;
        this.UpdatedAt = now;
    }

    public void Touch() => this.UpdatedAt = DateTimeOffset.UtcNow;
}