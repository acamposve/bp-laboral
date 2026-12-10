namespace Bplaboral.Domain.Etl;

/// <summary>
/// A validated legacy row held in staging before the merge. Staging keeps the import
/// restart-safe: rows are written first, validated, and only merged when the whole batch
/// passes validation.
/// </summary>
public sealed class LegacyImportStagingRow
{
    public const int MaxLabelLength = 200;

    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string RowId { get; private set; } = string.Empty;

    public long TenantId { get; private set; }

    public string ReferenceId { get; private set; } = string.Empty;

    public DateOnly RecordDate { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>Legacy category: 1 = administrativo, 2 = planta/taller. Anything else is quarantined.</summary>
    public int Category { get; private set; }

    public string Label { get; private set; } = string.Empty;

    public static LegacyImportStagingRow Create(
        string rowId,
        long tenantId,
        string referenceId,
        DateOnly recordDate,
        decimal amount,
        int category,
        string label)
    {
        if (string.IsNullOrWhiteSpace(rowId))
        {
            throw new ArgumentException("Row id is required.", nameof(rowId));
        }

        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId), "Tenant id must be positive.");
        }

        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new ArgumentException("Reference id is required.", nameof(referenceId));
        }

        if (label.Length > MaxLabelLength)
        {
            throw new ArgumentException($"Label must be at most {MaxLabelLength} characters.", nameof(label));
        }

        return new LegacyImportStagingRow
        {
            RowId = rowId,
            TenantId = tenantId,
            ReferenceId = referenceId,
            RecordDate = recordDate,
            Amount = amount,
            Category = category,
            Label = label,
        };
    }

    /// <summary>Attaches the row to a persisted batch (called by the import service).</summary>
    public void AttachToBatch(long batchId)
    {
        if (batchId <= 0)
        {
            throw new ArgumentException("Batch id must be positive.", nameof(batchId));
        }

        BatchId = batchId;
    }

#pragma warning disable CS8618 // EF Core materialization
    private LegacyImportStagingRow()
    {
    }
#pragma warning restore CS8618
}