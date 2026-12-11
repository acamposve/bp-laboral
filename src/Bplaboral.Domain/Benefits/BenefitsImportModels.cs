namespace Bplaboral.Domain.Benefits;

/// <summary>Which legacy model a benefit row came from (BEN-8).</summary>
public enum BenefitImportSource
{
    /// <summary>The live benefit-calculation model kept by GE-5 (Slice 4 input).</summary>
    NewModel = 1,

    /// <summary>The old <c>matriz_beneficios_empresa*</c> model: archive only (BEN-8).</summary>
    OldModel = 2,
}

/// <summary>Why a legacy benefit row was quarantined instead of staged or archived (BEN-7).</summary>
public enum BenefitsQuarantineReason
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    UnknownSource = 5,
    InvalidName = 6,
    InvalidMoney = 7,
    InvalidHeadcount = 8,
    InvalidFrequency = 9,
    InvalidKind = 10,

    /// <summary>BEN-7: an orphan row whose period reference is absent.</summary>
    MissingPeriod = 11,
}

/// <summary>
/// A validated new-model benefit row held in staging. Merging staged rows into the live
/// <c>benefits</c> matrix is a separate, authorized step; the import never writes live rows.
/// </summary>
public sealed class BenefitsImportStagingRow
{
    public const int MaxNameLength = BenefitItem.MaxNameLength;

    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string LegacyRowId { get; private set; } = string.Empty;

    public long TenantId { get; private set; }

    /// <summary>Legacy period reference preserved for the later authorized merge.</summary>
    public string LegacyPeriodId { get; private set; } = string.Empty;

    public string LegacyPeriodName { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public int Headcount { get; private set; }

    /// <summary>BEN-3: periods per year, from the closed set.</summary>
    public int Frequency { get; private set; }

    /// <summary>BEN-6: 1 = fixed, 2 = occasional.</summary>
    public int Kind { get; private set; }

    public decimal Budget { get; private set; }

    public static BenefitsImportStagingRow Create(
        int rowNumber,
        string legacyRowId,
        long tenantId,
        string legacyPeriodId,
        string legacyPeriodName,
        string name,
        decimal amount,
        int headcount,
        int frequency,
        int kind,
        decimal budget)
    {
        return new BenefitsImportStagingRow
        {
            RowNumber = rowNumber,
            LegacyRowId = legacyRowId,
            TenantId = tenantId,
            LegacyPeriodId = legacyPeriodId,
            LegacyPeriodName = legacyPeriodName,
            Name = name,
            Amount = amount,
            Headcount = headcount,
            Frequency = frequency,
            Kind = kind,
            Budget = budget,
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}

/// <summary>Quarantined benefit row with a machine-readable reason (BEN-7).</summary>
public sealed class BenefitsQuarantineRecord
{
    public const int MaxRawPayloadLength = 4000;

    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string? LegacyRowId { get; private set; }

    public BenefitsQuarantineReason Reason { get; private set; }

    /// <summary>Raw row content, truncated. Synthetic in tests; never real PII.</summary>
    public string RawPayload { get; private set; } = string.Empty;

    public static BenefitsQuarantineRecord Create(
        int rowNumber,
        string? legacyRowId,
        BenefitsQuarantineReason reason,
        string rawPayload)
    {
        if (rowNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rowNumber), "Row number must be positive.");
        }

        return new BenefitsQuarantineRecord
        {
            RowNumber = rowNumber,
            LegacyRowId = string.IsNullOrWhiteSpace(legacyRowId) ? null : legacyRowId.Trim(),
            Reason = reason,
            RawPayload = rawPayload.Length <= MaxRawPayloadLength
                ? rawPayload
                : rawPayload[..MaxRawPayloadLength],
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}

/// <summary>
/// BEN-8: a row of the old <c>matriz_beneficios_empresa*</c> model, preserved as audit
/// reference only. The entity has no activation path: archived rows are never turned into
/// live benefit items and carry no tenant map (approved option A).
/// </summary>
public sealed class LegacyBenefitArchiveRow
{
    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string LegacyRowId { get; private set; } = string.Empty;

    /// <summary>Raw tenant reference; archived rows are audit-only and never tenant-activated.</summary>
    public string LegacyTenantId { get; private set; } = string.Empty;

    public string LegacyPeriodId { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string RawAmount { get; private set; } = string.Empty;

    public string RawHeadcount { get; private set; } = string.Empty;

    public string RawFrequency { get; private set; } = string.Empty;

    public string RawBudget { get; private set; } = string.Empty;

    public DateTimeOffset ArchivedAtUtc { get; private set; }

    public static LegacyBenefitArchiveRow Create(
        int rowNumber,
        string legacyRowId,
        string legacyTenantId,
        string legacyPeriodId,
        string name,
        string rawAmount,
        string rawHeadcount,
        string rawFrequency,
        string rawBudget,
        DateTimeOffset archivedAtUtc)
    {
        if (rowNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rowNumber));
        }

        if (string.IsNullOrWhiteSpace(legacyRowId))
        {
            throw new ArgumentException("A legacy row id is required for the archive.", nameof(legacyRowId));
        }

        return new LegacyBenefitArchiveRow
        {
            RowNumber = rowNumber,
            LegacyRowId = legacyRowId.Trim(),
            LegacyTenantId = legacyTenantId.Trim(),
            LegacyPeriodId = legacyPeriodId.Trim(),
            Name = name.Trim(),
            RawAmount = rawAmount.Trim(),
            RawHeadcount = rawHeadcount.Trim(),
            RawFrequency = rawFrequency.Trim(),
            RawBudget = rawBudget.Trim(),
            ArchivedAtUtc = archivedAtUtc,
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}