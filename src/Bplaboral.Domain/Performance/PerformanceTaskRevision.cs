namespace Bplaboral.Domain.Performance;

/// <summary>
/// H-04/DES-8: one of the three legacy task reviews (<c>revision1…3_fecha/comentario</c>) as a
/// normalized child row. The legacy slots are per task, not per evaluation, so this table is
/// keyed by task and sequence 1–3. The evaluation-level <see cref="PerformanceRevision"/> keeps
/// its own role: the append-only snapshot written when an evaluation is finalized.
/// </summary>
public sealed class PerformanceTaskRevision
{
    public const int MaxCommentLength = 255;

    public const int MinSequence = 1;

    public const int MaxSequence = 3;

    private PerformanceTaskRevision()
    {
    }

    private PerformanceTaskRevision(
        long tenantId,
        long taskId,
        int sequence,
        DateOnly? reviewDate,
        string? comment,
        DateTimeOffset now)
    {
        this.TenantId = tenantId;
        this.TaskId = taskId;
        this.Sequence = sequence;
        this.ReviewDate = reviewDate;
        this.Comment = comment;
        this.CreatedAtUtc = now;
        this.UpdatedAtUtc = now;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long TaskId { get; private set; }

    /// <summary>1–3, mirroring the legacy revision slots.</summary>
    public int Sequence { get; private set; }

    public DateOnly? ReviewDate { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    /// <summary>An empty slot is not persisted, so clearing a review removes its row.</summary>
    public bool IsEmpty => this.ReviewDate is null && this.Comment is null;

    public static PerformanceTaskRevision Create(
        long tenantId,
        long taskId,
        int sequence,
        DateOnly? reviewDate,
        string? comment,
        DateTimeOffset now)
    {
        Validate(tenantId, taskId, sequence, comment);
        return new PerformanceTaskRevision(tenantId, taskId, sequence, reviewDate, NormalizeComment(comment), now);
    }

    public void Update(DateOnly? reviewDate, string? comment, DateTimeOffset now)
    {
        Validate(this.TenantId, this.TaskId, this.Sequence, comment);
        this.ReviewDate = reviewDate;
        this.Comment = NormalizeComment(comment);
        this.UpdatedAtUtc = now;
    }

    private static void Validate(long tenantId, long taskId, int sequence, string? comment)
    {
        if (tenantId <= 0 || taskId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (sequence is < MinSequence or > MaxSequence)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence), "A task revision sequence must be within 1–3.");
        }

        if (comment is not null && comment.Trim().Length > MaxCommentLength)
        {
            throw new ArgumentException("A revision comment must be at most 255 characters.", nameof(comment));
        }
    }

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
}