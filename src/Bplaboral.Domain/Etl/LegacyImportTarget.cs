namespace Bplaboral.Domain.Etl;

/// <summary>
/// Merged result of a legacy import: one validated row per (tenant, reference). Tenant-scoped;
/// reference tenants 83/0/1 never appear here because the pipeline quarantines them.
/// </summary>
public sealed class LegacyImportTarget
{
    public const int MaxLabelLength = 200;

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string ReferenceId { get; private set; } = string.Empty;

    public DateOnly RecordDate { get; private set; }

    public decimal Amount { get; private set; }

    public int Category { get; private set; }

    public string Label { get; private set; } = string.Empty;

    public long SourceBatchId { get; private set; }

    public DateTimeOffset MergedAtUtc { get; private set; }

#pragma warning disable CS8618 // EF Core materialization
    private LegacyImportTarget()
    {
    }
#pragma warning restore CS8618

    public static LegacyImportTarget FromStaging(LegacyImportStagingRow row, long batchId, DateTimeOffset mergedAtUtc)
    {
        return new LegacyImportTarget
        {
            TenantId = row.TenantId,
            ReferenceId = row.ReferenceId,
            RecordDate = row.RecordDate,
            Amount = row.Amount,
            Category = row.Category,
            Label = row.Label,
            SourceBatchId = batchId,
            MergedAtUtc = mergedAtUtc,
        };
    }
}