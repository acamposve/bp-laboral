namespace Bplaboral.Domain.Performance;

/// <summary>
/// DES-8 (option A): a normalized child row capturing one finalized state of an evaluation.
/// Each finalize appends a new revision; the live row keeps only the current state.
/// </summary>
public sealed class PerformanceRevision
{
    public const int MaxCommentLength = 500;

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long EvaluationId { get; private set; }

    /// <summary>1-based sequence within the evaluation.</summary>
    public int Sequence { get; private set; }

    /// <summary>DES-3: numeric(7,2), objectives scored separately (DES-5).</summary>
    public decimal ObjectiveScore { get; private set; }

    /// <summary>DES-3: numeric(7,2), competencies scored separately (DES-5).</summary>
    public decimal CompetencyScore { get; private set; }

    /// <summary>DES-4 category at revision time.</summary>
    public int Category { get; private set; }

    /// <summary>DES-6: salary base snapshot at finalize, 2 dp.</summary>
    public decimal SalaryBaseSnapshot { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static PerformanceRevision Create(
        long tenantId,
        long evaluationId,
        int sequence,
        decimal objectiveScore,
        decimal competencyScore,
        int category,
        decimal salaryBaseSnapshot,
        DateTimeOffset createdAtUtc,
        string? comment = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentException("Tenant id must be positive.", nameof(tenantId));
        }

        if (evaluationId <= 0)
        {
            throw new ArgumentException("Evaluation id must be positive.", nameof(evaluationId));
        }

        if (sequence <= 0)
        {
            throw new ArgumentException("Sequence must be positive.", nameof(sequence));
        }

        if (objectiveScore < 0 || objectiveScore > PerformanceScoreCalculator.MaxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(objectiveScore));
        }

        if (competencyScore < 0 || competencyScore > PerformanceScoreCalculator.MaxScore)
        {
            throw new ArgumentException("Competency score is out of range.", nameof(competencyScore));
        }

        if (salaryBaseSnapshot < 0)
        {
            throw new ArgumentException("Salary snapshot cannot be negative.", nameof(salaryBaseSnapshot));
        }

        if (comment is not null && comment.Length > MaxCommentLength)
        {
            throw new ArgumentException($"Comment cannot exceed {MaxCommentLength} characters.", nameof(comment));
        }

        return new PerformanceRevision
        {
            TenantId = tenantId,
            EvaluationId = evaluationId,
            Sequence = sequence,
            ObjectiveScore = objectiveScore,
            CompetencyScore = competencyScore,
            Category = (int)PerformanceScoreCalculator.Categorize(objectiveScore),
            SalaryBaseSnapshot = salaryBaseSnapshot,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAtUtc = createdAtUtc,
        };
    }

    public void AttachToBatch(long evaluationId) => this.EvaluationId = evaluationId;
}