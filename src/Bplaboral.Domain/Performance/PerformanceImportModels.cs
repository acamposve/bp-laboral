namespace Bplaboral.Domain.Performance;

/// <summary>Why a legacy performance row was quarantined instead of staged (DES-9, option A).</summary>
public enum PerformanceQuarantineReason
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    InvalidScore = 5,
    InvalidFormat = 6,

    /// <summary>DES-9: an orphan row whose period reference is absent or unknown.</summary>
    MissingPeriod = 7,

    /// <summary>DES-9: an orphan row whose payroll-entry reference is absent or unknown.</summary>
    MissingPayrollEntry = 8,

    /// <summary>DES-9: the row's tenant does not match its referenced period/entry tenant.</summary>
    MisparentedTenant = 9,
}

/// <summary>
/// A validated legacy performance row held in staging. Merging staged rows into the live
/// <c>performance_evaluations</c> table is a separate, authorized step (G-EVID); the import
/// never writes live evaluation rows.
/// </summary>
public sealed class PerformanceImportStagingRow
{
    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string LegacyRowId { get; private set; } = string.Empty;

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    public long PayrollEntryId { get; private set; }

    /// <summary>DES-3: numeric(7,2), objectives scored separately (DES-5).</summary>
    public decimal ObjectiveScore { get; private set; }

    /// <summary>DES-3: numeric(7,2), competencies scored separately (DES-5).</summary>
    public decimal CompetencyScore { get; private set; }

    public static PerformanceImportStagingRow Create(
        int rowNumber,
        string legacyRowId,
        long tenantId,
        long periodId,
        long payrollEntryId,
        decimal objectiveScore,
        decimal competencyScore)
    {
        if (string.IsNullOrWhiteSpace(legacyRowId))
        {
            throw new ArgumentException("Legacy row id is required.", nameof(legacyRowId));
        }

        if (tenantId <= 0)
        {
            throw new ArgumentException("Tenant id must be positive.", nameof(tenantId));
        }

        if (periodId <= 0)
        {
            throw new ArgumentException("Period id must be positive.", nameof(periodId));
        }

        if (payrollEntryId <= 0)
        {
            throw new ArgumentException("Payroll entry id must be positive.", nameof(payrollEntryId));
        }

        if (objectiveScore < 0 || objectiveScore > PerformanceScoreCalculator.MaxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(objectiveScore));
        }

        if (competencyScore < 0 || competencyScore > PerformanceScoreCalculator.MaxScore)
        {
            throw new ArgumentException("Competency score is out of range.", nameof(competencyScore));
        }

        return new PerformanceImportStagingRow
        {
            RowNumber = rowNumber,
            LegacyRowId = legacyRowId.Trim(),
            TenantId = tenantId,
            PeriodId = periodId,
            PayrollEntryId = payrollEntryId,
            ObjectiveScore = objectiveScore,
            CompetencyScore = competencyScore,
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}

/// <summary>Quarantined legacy performance row with a machine-readable reason (DES-9).</summary>
public sealed class PerformanceQuarantineRecord
{
    public const int MaxRawPayloadLength = 4000;

    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public string? LegacyRowId { get; private set; }

    public PerformanceQuarantineReason Reason { get; private set; }

    /// <summary>Raw row content, truncated. Synthetic in tests; never real PII.</summary>
    public string RawPayload { get; private set; } = string.Empty;

    public static PerformanceQuarantineRecord Create(
        int rowNumber,
        string? legacyRowId,
        PerformanceQuarantineReason reason,
        string rawPayload)
    {
        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            throw new ArgumentException("Raw payload is required.", nameof(rawPayload));
        }

        return new PerformanceQuarantineRecord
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