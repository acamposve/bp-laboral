namespace Bplaboral.Domain.Performance;

/// <summary>
/// DES-5 (option A): one competency of an evaluation, up to 10, weights totalling 200.
/// <c>Rango</c> is the 1–5 rating (the same scale as task quality); the per-competency
/// result is <c>peso × rango</c> and the competency score is the sum (max 1,000).
/// Competency and objective scores are reported separately; no combined total exists.
/// </summary>
public sealed class PerformanceCompetency
{
    public const int MaxNameLength = 200;

    private PerformanceCompetency()
    {
    }

    private PerformanceCompetency(long tenantId, long evaluationId, string name, int weight)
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

    /// <summary>Weight in points; all competencies together must total 200 at finalize (DES-5).</summary>
    public int Weight { get; private set; }

    /// <summary>DES-5: the 1–5 rating; null while unrated. The legacy data never had one.</summary>
    public int? Rango { get; private set; }

    public static PerformanceCompetency Create(long tenantId, long evaluationId, string name, int weight)
    {
        Validate(tenantId, evaluationId, name, weight);
        return new PerformanceCompetency(tenantId, evaluationId, name.Trim(), weight);
    }

    public void Update(string name, int weight)
    {
        Validate(this.TenantId, this.EvaluationId, name, weight);
        this.Name = name.Trim();
        this.Weight = weight;
    }

    public void Rate(int rango)
    {
        if (rango is < 1 or > PerformanceScoreCalculator.MaxRating)
        {
            throw new ArgumentOutOfRangeException(nameof(rango), "Rango must be within 1–5.");
        }

        this.Rango = rango;
    }

    private static void Validate(long tenantId, long evaluationId, string name, int weight)
    {
        if (tenantId <= 0 || evaluationId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A competency name is required and must be at most 200 characters.", nameof(name));
        }

        if (weight is < 0 or > PerformanceScoreCalculator.CompetencyWeightTotal)
        {
            throw new ArgumentOutOfRangeException(nameof(weight), "A competency weight must be within [0, 200].");
        }
    }
}