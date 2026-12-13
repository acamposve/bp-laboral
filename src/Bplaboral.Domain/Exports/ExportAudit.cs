namespace Bplaboral.Domain.Exports;

/// <summary>Supported export datasets. Only CSV is approved (G-06 B).</summary>
public enum ExportKind
{
    Results = 1,
    Payroll = 2,
}

/// <summary>
/// Append-only download audit (T3-15). It records who exported which tenant/period dataset,
/// how many rows the file contained and the deterministic file name. It stores no file content,
/// salary value, worker identity, credential or other personal datum.
/// </summary>
public sealed class ExportAudit
{
    public const int MaxFileNameLength = 128;

    private ExportAudit()
    {
    }

    private ExportAudit(
        long tenantId,
        long actorUserId,
        ExportKind kind,
        long periodId,
        int rowCount,
        string fileName,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.ActorUserId = actorUserId;
        this.Kind = kind;
        this.PeriodId = periodId;
        this.RowCount = rowCount;
        this.FileName = fileName;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long ActorUserId { get; private set; }

    public ExportKind Kind { get; private set; }

    public long PeriodId { get; private set; }

    /// <summary>Number of data rows written; the header is not counted.</summary>
    public int RowCount { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public static ExportAudit Create(
        long tenantId,
        long actorUserId,
        ExportKind kind,
        long periodId,
        int rowCount,
        string fileName,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || actorUserId <= 0 || periodId <= 0)
        {
            throw new ArgumentException("Tenant, actor and period are required for an export audit row.");
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if (rowCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rowCount));
        }

        if (string.IsNullOrWhiteSpace(fileName) || fileName.Trim().Length > MaxFileNameLength)
        {
            throw new ArgumentException("A bounded export file name is required.", nameof(fileName));
        }

        return new ExportAudit(
            tenantId,
            actorUserId,
            kind,
            periodId,
            rowCount,
            fileName.Trim(),
            now);
    }
}