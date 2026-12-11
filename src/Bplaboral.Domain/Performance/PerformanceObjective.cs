namespace Bplaboral.Domain.Performance;

/// <summary>
/// One objective of an evaluation: up to 10 objectives whose weights sum to 200 at finalize
/// (legacy rule). Tasks carry the per-task quality rating (1–5); an unrated task blocks
/// finalize (DES-2).
/// </summary>
public sealed class PerformanceObjective
{
    public const int MaxNameLength = 200;

    private PerformanceObjective()
    {
    }

    private PerformanceObjective(long tenantId, long evaluationId, string name, int weight)
    {
        this.TenantId = tenantId;
        this.EvaluationId = evaluationId;
        this.Name = name;
        this.Weight = weight;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long EvaluationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Weight in points; all objectives together must total 200 at finalize.</summary>
    public int Weight { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public ICollection<PerformanceTask> Tasks { get; private set; } = [];

    public static PerformanceObjective Create(long tenantId, long evaluationId, string name, int weight)
    {
        Validate(tenantId, evaluationId, name, weight);
        return new PerformanceObjective(tenantId, evaluationId, name.Trim(), weight);
    }

    public void Update(string name, int weight)
    {
        Validate(this.TenantId, this.EvaluationId, name, weight);
        this.Name = name.Trim();
        this.Weight = weight;
    }

    private static void Validate(long tenantId, long evaluationId, string name, int weight)
    {
        if (tenantId <= 0 || evaluationId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("An objective name is required and must be at most 200 characters.", nameof(name));
        }

        if (weight is < 0 or > PerformanceScoreCalculator.ObjectiveWeightTotal)
        {
            throw new ArgumentOutOfRangeException(nameof(weight), "An objective weight must be within [0, 200].");
        }
    }
}