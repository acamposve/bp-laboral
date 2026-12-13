using Bplaboral.Domain.Etl;

namespace Bplaboral.Domain.Payroll;

/// <summary>
/// Reason codes for the staged payroll/period legacy import (PER-4/PER-5, NOM-3/4/5).
/// </summary>
public enum PayrollQuarantineReason
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    InvalidFormat = 5,
    /// <summary>PER-4: the row's period overlaps an existing period or duplicates its name.</summary>
    OverlappingOrDuplicatePeriod = 6,
    /// <summary>PER-5: the legacy row has periodo = 0; imported with no period assigned.</summary>
    MissingPeriod = 7,
    /// <summary>NOM-4: legacy row violates base &lt;= monthly &lt;= annual; warned and quarantined.</summary>
    SalaryRangeViolation = 8,
    UnknownDepartment = 9,
    UnknownJobRole = 10,
}

/// <summary>
/// NOM-3/NOM-4/NOM-5: a staged legacy payroll row. Imported rows may carry a zero monthly
/// salary (factor null, flagged incomplete), truncated cents (precision_lost) and a
/// base/monthly/annual violation (warned, quarantined) — none of which is allowed for new input.
/// </summary>
public sealed class PayrollImportStagingRow
{
    public const int MaxLegacyKeyLength = 100;

    public long Id { get; private set; }
    public long BatchId { get; private set; }
    public int RowNumber { get; private set; }
    public string LegacyRowId { get; private set; } = string.Empty;
    public long TenantId { get; private set; }
    /// <summary>PER-5: 0 when the legacy row has periodo = 0 (no period assigned).</summary>
    public long PeriodId { get; private set; }
    public long DepartmentId { get; private set; }
    public long JobRoleId { get; private set; }
    /// <summary>Legacy <c>sueldo_base</c>: merit-increase base, kept apart from the monthly income.</summary>
    public decimal BaseSalary { get; private set; }
    public decimal MonthlySalary { get; private set; }
    public decimal AnnualPackage { get; private set; }
    public decimal ForeignCurrencyMonthly { get; private set; }
    /// <summary>NOM-3: true when the legacy monthly salary is 0 (factor stays null).</summary>
    public bool Incomplete { get; private set; }
    /// <summary>NOM-5: true when the legacy value had more than 2 decimal places.</summary>
    public bool PrecisionLost { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private PayrollImportStagingRow()
    {
    }

    public static PayrollImportStagingRow Create(
        int rowNumber,
        string legacyRowId,
        long tenantId,
        long periodId,
        long departmentId,
        long jobRoleId,
        decimal baseSalary,
        decimal monthlySalary,
        decimal annualPackage,
        decimal foreignCurrencyMonthly,
        bool precisionLost,
        DateTimeOffset now)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(legacyRowId) || legacyRowId.Trim().Length > 100)
        {
            throw new ArgumentException("A legacy row id is required and must be at most 100 characters.", nameof(legacyRowId));
        }

        if (periodId < 0 || departmentId <= 0 || jobRoleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(periodId));
        }

        if (baseSalary < 0m || monthlySalary < 0m || foreignCurrencyMonthly < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlySalary));
        }

        return new PayrollImportStagingRow(
            0,
            0,
            rowNumber,
            legacyRowId.Trim(),
            tenantId,
            periodId,
            departmentId,
            jobRoleId,
            baseSalary,
            monthlySalary,
            annualPackage,
            foreignCurrencyMonthly,
            incomplete: monthlySalary == 0m,
            precisionLost,
            now);
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;

    private PayrollImportStagingRow(
        long id,
        long batchId,
        int rowNumber,
        string legacyRowId,
        long tenantId,
        long periodId,
        long departmentId,
        long jobRoleId,
        decimal baseSalary,
        decimal monthlySalary,
        decimal annualPackage,
        decimal foreignCurrencyMonthly,
        bool incomplete,
        bool precisionLost,
        DateTimeOffset createdAt)
    {
        this.Id = id;
        this.BatchId = batchId;
        this.RowNumber = rowNumber;
        this.LegacyRowId = legacyRowId;
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.DepartmentId = departmentId;
        this.JobRoleId = jobRoleId;
        this.BaseSalary = baseSalary;
        this.MonthlySalary = monthlySalary;
        this.AnnualPackage = annualPackage;
        this.ForeignCurrencyMonthly = foreignCurrencyMonthly;
        this.Incomplete = incomplete;
        this.PrecisionLost = precisionLost;
        this.CreatedAt = createdAt;
    }
}

/// <summary>PER-4/NOM-4: a quarantined legacy payroll/period row with a machine-readable reason.</summary>
public sealed class PayrollQuarantineRecord
{
    public const int MaxRawPayloadLength = 4000;

    public long Id { get; private set; }
    public long BatchId { get; private set; }
    public int RowNumber { get; private set; }
    public string? LegacyRowId { get; private set; }
    public PayrollQuarantineReason Reason { get; private set; }
    public string RawPayload { get; private set; } = string.Empty;

    private PayrollQuarantineRecord()
    {
    }

    private PayrollQuarantineRecord(long id, long batchId, int rowNumber, string? legacyRowId, PayrollQuarantineReason reason, string rawPayload)
    {
        this.Id = id;
        this.BatchId = batchId;
        this.RowNumber = rowNumber;
        this.LegacyRowId = legacyRowId;
        this.Reason = reason;
        this.RawPayload = rawPayload;
    }

    public static PayrollQuarantineRecord Create(int rowNumber, string? legacyRowId, PayrollQuarantineReason reason, string rawPayload)
    {
        if (reason is < PayrollQuarantineReason.MissingRowId or > PayrollQuarantineReason.UnknownJobRole)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        if (string.IsNullOrEmpty(rawPayload))
        {
            throw new ArgumentException("A raw payload is required.", nameof(rawPayload));
        }

        return new PayrollQuarantineRecord(0, 0, rowNumber, legacyRowId, reason, rawPayload.Length <= MaxRawPayloadLength ? rawPayload : rawPayload[..MaxRawPayloadLength]);
    }

    public void AttachToBatch(long batchId) => this.BatchId = batchId;
}