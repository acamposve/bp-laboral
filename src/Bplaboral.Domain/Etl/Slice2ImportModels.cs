namespace Bplaboral.Domain.Etl;

public enum Slice2ImportEntityType
{
    Department = 1,
    Job = 2,
    Valuation = 3,
}

public enum Slice2QuarantineReason
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    UnknownEntity = 5,
    MissingParent = 6,
    InvalidCategory = 7,
    CategoryMismatch = 8,
    InvalidName = 9,
    InvalidScore = 10,
    InvalidEncoding = 11,
}

/// <summary>Validated Slice 2 legacy row held in staging before merge.</summary>
public sealed class Slice2ImportStagingRow
{
    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public Slice2ImportEntityType EntityType { get; private set; }

    public string LegacyRowId { get; private set; } = string.Empty;

    public long TenantId { get; private set; }

    public string? ParentLegacyRowId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int Category { get; private set; }

    public int? Score { get; private set; }

    public string? Grade { get; private set; }

    public bool Acreditacion { get; private set; }

    public static Slice2ImportStagingRow Create(
        int rowNumber,
        Slice2ImportEntityType entityType,
        string legacyRowId,
        long tenantId,
        string? parentLegacyRowId,
        string name,
        int category,
        int? score,
        string? grade,
        bool acreditacion)
    {
        return new Slice2ImportStagingRow
        {
            RowNumber = rowNumber,
            EntityType = entityType,
            LegacyRowId = legacyRowId,
            TenantId = tenantId,
            ParentLegacyRowId = parentLegacyRowId,
            Name = name,
            Category = category,
            Score = score,
            Grade = grade,
            Acreditacion = acreditacion,
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}

/// <summary>Quarantined Slice 2 row with a machine-readable reason.</summary>
public sealed class Slice2QuarantineRecord
{
    public long Id { get; private set; }

    public long BatchId { get; private set; }

    public int RowNumber { get; private set; }

    public Slice2ImportEntityType EntityType { get; private set; }

    public string? LegacyRowId { get; private set; }

    public Slice2QuarantineReason Reason { get; private set; }

    public string RawPayload { get; private set; } = string.Empty;

    public static Slice2QuarantineRecord Create(
        int rowNumber,
        Slice2ImportEntityType entityType,
        string? legacyRowId,
        Slice2QuarantineReason reason,
        string rawPayload)
    {
        return new Slice2QuarantineRecord
        {
            RowNumber = rowNumber,
            EntityType = entityType,
            LegacyRowId = string.IsNullOrWhiteSpace(legacyRowId) ? null : legacyRowId,
            Reason = reason,
            RawPayload = rawPayload.Length <= 4000 ? rawPayload : rawPayload[..4000],
        };
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}

/// <summary>Valuation imported from legacy; raw score/grade remain audit reference.</summary>
public sealed class ImportedValuation
{
    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long JobRoleId { get; private set; }

    public int LegacyScore { get; private set; }

    public string? LegacyGrade { get; private set; }

    public bool Acreditacion { get; private set; }

    public long SourceBatchId { get; private set; }

    public DateTimeOffset ImportedAtUtc { get; private set; }

    public static ImportedValuation Create(
        long tenantId,
        long jobRoleId,
        int legacyScore,
        string? legacyGrade,
        bool acreditacion,
        long batchId,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || jobRoleId <= 0 || legacyScore is < 0 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        return new ImportedValuation
        {
            TenantId = tenantId,
            JobRoleId = jobRoleId,
            LegacyScore = legacyScore,
            LegacyGrade = string.IsNullOrWhiteSpace(legacyGrade) ? null : legacyGrade.Trim(),
            Acreditacion = acreditacion,
            SourceBatchId = batchId,
            ImportedAtUtc = now,
        };
    }
}