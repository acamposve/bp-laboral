namespace Bplaboral.Domain.Performance;

/// <summary>
/// One task of an objective. The task weight is derived server-side at finalize
/// (objective weight / task count, DES-2); the quality rating is 1–5 and null while
/// unrated. DES-2: any unrated task blocks finalize.
/// </summary>
public sealed class PerformanceTask
{
    public const int MaxDescriptionLength = 500;

    private PerformanceTask()
    {
    }

    private PerformanceTask(long tenantId, long objectiveId, string description)
    {
        this.TenantId = tenantId;
        this.ObjectiveId = objectiveId;
        this.Description = description;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long ObjectiveId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    /// <summary>DES-2: null while unrated; finalize is blocked while any task is unrated.</summary>
    public int? Quality { get; private set; }

    public static PerformanceTask Create(long tenantId, long objectiveId, string description)
    {
        Validate(tenantId, objectiveId, description);
        return new PerformanceTask(tenantId, objectiveId, description.Trim());
    }

    public void Update(string description)
    {
        Validate(this.TenantId, this.ObjectiveId, description);
        this.Description = description.Trim();
    }

    /// <summary>Rate the task 1–5. A finalized evaluation can never be mutated (DES-1 lock is enforced by the service).</summary>
    public void Rate(int quality)
    {
        if (quality is < 1 or > PerformanceScoreCalculator.MaxRating)
        {
            throw new ArgumentOutOfRangeException(nameof(quality), "Quality must be within 1–5.");
        }

        this.Quality = quality;
    }

    private static void Validate(long tenantId, long objectiveId, string description)
    {
        if (tenantId <= 0 || objectiveId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > MaxDescriptionLength)
        {
            throw new ArgumentException("A task description is required and must be at most 200 characters.", nameof(description));
        }
    }
}