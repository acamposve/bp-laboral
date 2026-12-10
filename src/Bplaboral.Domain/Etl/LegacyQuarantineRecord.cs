namespace Bplaboral.Domain.Etl;

/// <summary>Why a legacy row was quarantined instead of merged (T1-15).</summary>
public enum LegacyQuarantineReason
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    ZeroDate = 5,
    MalformedNumber = 6,
    UnknownCategory = 7,
    OrphanReference = 8,
    InvalidEncoding = 9,
}

/// <summary>
/// A legacy row that was rejected during import. The raw payload is preserved for audit
/// (synthetic data in tests; never passwords, secrets or real PII) and the reason is
/// machine-readable so the quarantine report can be reviewed and signed.
/// </summary>
public sealed class LegacyQuarantineRecord
{
    public const int MaxRawPayloadLength = 4000;

    public long Id { get; private set; }

    public long BatchId { get; private set; }

    /// <summary>1-based position of the row inside the input file (header excluded).</summary>
    public int RowNumber { get; private set; }

    /// <summary>Legacy row identifier when the row carried one; null when missing.</summary>
    public string? RowId { get; private set; }

    public LegacyQuarantineReason Reason { get; private set; }

    /// <summary>Raw row content, truncated to <see cref="MaxRawPayloadLength"/>. Synthetic in tests.</summary>
    public string RawPayload { get; private set; } = string.Empty;

    public DateTimeOffset QuarantinedAtUtc { get; private set; }

    public static LegacyQuarantineRecord Create(
        int rowNumber,
        string? rowId,
        LegacyQuarantineReason reason,
        string rawPayload,
        DateTimeOffset quarantinedAtUtc)
    {
        if (rowNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rowNumber), "Row number must be positive.");
        }

        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            throw new ArgumentException("Raw payload is required for traceability.", nameof(rawPayload));
        }

        return new LegacyQuarantineRecord
        {
            RowNumber = rowNumber,
            RowId = string.IsNullOrWhiteSpace(rowId) ? null : rowId,
            Reason = reason,
            RawPayload = rawPayload.Length <= MaxRawPayloadLength
                ? rawPayload
                : rawPayload[..MaxRawPayloadLength],
            QuarantinedAtUtc = quarantinedAtUtc,
        };
    }

    /// <summary>Attaches the record to a persisted batch (called by the import service).</summary>
    public void AttachToBatch(long batchId)
    {
        if (batchId <= 0)
        {
            throw new ArgumentException("Batch id must be positive.", nameof(batchId));
        }

        BatchId = batchId;
    }

#pragma warning disable CS8618 // EF Core materialization
    private LegacyQuarantineRecord()
    {
    }
#pragma warning restore CS8618
}