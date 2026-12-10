namespace Bplaboral.Domain.Etl;

/// <summary>Lifecycle of one legacy import batch (T1-15).</summary>
public enum LegacyImportBatchStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
}

/// <summary>
/// One deterministic import run of a legacy source file. A batch is identified by its
/// source table plus the SHA-256 of the raw input, so re-importing the same file is
/// idempotent: the stored report is returned and no row is written twice.
/// </summary>
public sealed class LegacyImportBatch
{
    public long Id { get; private set; }

    public Guid BatchId { get; private set; }

    /// <summary>Logical legacy table being imported (e.g. <c>departamentos</c>).</summary>
    public string SourceTable { get; private set; } = string.Empty;

    /// <summary>SHA-256 of the raw input payload; the idempotency key together with SourceTable.</summary>
    public string InputSha256 { get; private set; } = string.Empty;

    public LegacyImportBatchStatus Status { get; private set; }

    public int InputRows { get; private set; }

    public int AcceptedRows { get; private set; }

    public int QuarantinedRows { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    /// <summary>Creates a batch in the Pending state. InputSha256 must be a 64-hex digest.</summary>
    public static LegacyImportBatch Start(string sourceTable, string inputSha256, DateTimeOffset startedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(sourceTable))
        {
            throw new ArgumentException("Source table is required.", nameof(sourceTable));
        }

        if (string.IsNullOrWhiteSpace(inputSha256) || inputSha256.Length != 64 || inputSha256.Any(c => !Uri.IsHexDigit(c)))
        {
            throw new ArgumentException("Input SHA-256 must be a 64-character hex digest.", nameof(inputSha256));
        }

        return new LegacyImportBatch
        {
            BatchId = Guid.NewGuid(),
            SourceTable = sourceTable,
            InputSha256 = inputSha256.ToLowerInvariant(),
            Status = LegacyImportBatchStatus.Pending,
            StartedAtUtc = startedAtUtc,
        };
    }

    public void Complete(int inputRows, int acceptedRows, int quarantinedRows, DateTimeOffset completedAtUtc)
    {
        if (inputRows < 0 || acceptedRows < 0 || quarantinedRows < 0 || acceptedRows + quarantinedRows != inputRows)
        {
            throw new ArgumentException("Row counts must be non-negative and accepted + quarantined must equal input rows.");
        }

        InputRows = inputRows;
        AcceptedRows = acceptedRows;
        QuarantinedRows = quarantinedRows;
        Status = LegacyImportBatchStatus.Completed;
        CompletedAtUtc = completedAtUtc;
    }

    public void Fail(DateTimeOffset failedAtUtc)
    {
        Status = LegacyImportBatchStatus.Failed;
        CompletedAtUtc = failedAtUtc;
    }
}