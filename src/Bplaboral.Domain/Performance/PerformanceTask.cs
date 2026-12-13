namespace Bplaboral.Domain.Performance;

/// <summary>
/// One task of an objective. The task weight is derived server-side at finalize
/// (objective weight / task count, DES-2); the quality rating is 1–5 and null while
/// unrated. DES-2: any unrated task blocks finalize.
/// </summary>
/// <remarks>
/// H-04: the legacy task row also carried the planned dates, the achieved percentage, the
/// evaluated/supervisor opinions, the improvement plan and three dated reviews. Those fields are
/// preserved here (reviews live in <see cref="PerformanceTaskRevision"/>); the unused legacy
/// <c>resultado</c> column is deliberately not recreated.
/// </remarks>
public sealed class PerformanceTask
{
    public const int MaxDescriptionLength = 500;

    public const int MaxOpinionLength = 255;

    public const int MinAchievedPercent = 0;

    public const int MaxAchievedPercent = 100;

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

    /// <summary>H-04: planned start date (legacy <c>fecha_inicio</c>).</summary>
    public DateOnly? StartDate { get; private set; }

    /// <summary>H-04: planned delivery date (legacy <c>fecha_entrega</c>).</summary>
    public DateOnly? DueDate { get; private set; }

    /// <summary>H-04: percentage achieved, 0–100 (legacy <c>logrado</c>).</summary>
    public int? AchievedPercent { get; private set; }

    /// <summary>H-04: the evaluated person's opinion (legacy <c>opinion</c>).</summary>
    public string? EvaluatedOpinion { get; private set; }

    /// <summary>H-04: the supervisor's opinion (legacy <c>opinion2</c>).</summary>
    public string? SupervisorOpinion { get; private set; }

    /// <summary>H-04: the improvement plan (legacy <c>plan</c>).</summary>
    public string? ImprovementPlan { get; private set; }

    /// <summary>EF navigation; the three legacy review slots (H-04/DES-8).</summary>
    public ICollection<PerformanceTaskRevision> Revisions { get; private set; } = [];

    public static PerformanceTask Create(
        long tenantId,
        long objectiveId,
        string description,
        DateOnly? startDate = null,
        DateOnly? dueDate = null)
    {
        Validate(tenantId, objectiveId, description);
        ValidateDates(startDate, dueDate);
        return new PerformanceTask(tenantId, objectiveId, description.Trim())
        {
            StartDate = startDate,
            DueDate = dueDate,
        };
    }

    /// <summary>H-04: edits every legacy task field except the quality rating, which keeps DES-2 validation.</summary>
    public void UpdateDetails(
        string description,
        DateOnly? startDate,
        DateOnly? dueDate,
        int? achievedPercent,
        string? evaluatedOpinion,
        string? supervisorOpinion,
        string? improvementPlan)
    {
        Validate(this.TenantId, this.ObjectiveId, description);
        ValidateDates(startDate, dueDate);

        if (achievedPercent is < MinAchievedPercent or > MaxAchievedPercent)
        {
            throw new ArgumentOutOfRangeException(nameof(achievedPercent), "The achieved percentage must be within 0–100.");
        }

        this.Description = description.Trim();
        this.StartDate = startDate;
        this.DueDate = dueDate;
        this.AchievedPercent = achievedPercent;
        this.EvaluatedOpinion = NormalizeText(evaluatedOpinion, nameof(evaluatedOpinion));
        this.SupervisorOpinion = NormalizeText(supervisorOpinion, nameof(supervisorOpinion));
        this.ImprovementPlan = NormalizeText(improvementPlan, nameof(improvementPlan));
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
            throw new ArgumentException("A task description is required and must be at most 500 characters.", nameof(description));
        }
    }

    private static void ValidateDates(DateOnly? startDate, DateOnly? dueDate)
    {
        if (startDate is not null && dueDate is not null && dueDate < startDate)
        {
            throw new ArgumentException("The delivery date must not be earlier than the start date.", nameof(dueDate));
        }
    }

    private static string? NormalizeText(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxOpinionLength)
        {
            throw new ArgumentException("Task text fields must be at most 255 characters.", parameterName);
        }

        return trimmed;
    }
}