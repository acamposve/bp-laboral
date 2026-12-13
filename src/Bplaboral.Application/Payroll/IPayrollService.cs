namespace Bplaboral.Application.Payroll;

/// <summary>Read model for one payroll entry row.</summary>
public sealed record PayrollEntryView(
    long Id,
    long PeriodId,
    string PeriodName,
    long JobRoleId,
    string JobName,
    string DepartmentName,
    decimal BaseSalary,
    decimal MonthlySalary,
    decimal AnnualPackage,
    decimal ForeignCurrencyMonthly,
    decimal Factor,
    bool FactorOutOfRange,
    int? TenureYears,
    bool IsActive);

/// <summary>Outcome of a payroll mutation (NOM-1…NOM-7, FRE-3, FRE-5).</summary>
public enum PayrollOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    PeriodClosed = 2,
    JobNotFound = 3,
    InvalidAmounts = 4,
    DuplicateEntry = 5,
    InvalidPeriodKind = 6,
    EntryInactive = 7,
    EntryNotFound = 8,
}

/// <summary>Result envelope for payroll mutations.</summary>
public sealed record PayrollResult(PayrollOutcome Outcome, PayrollEntryView? Entry = null);

/// <summary>
/// T2-09: tenant-scoped payroll entries. The factor is derived server-side (NOM-1/NOM-2);
/// client totals are ignored; closed periods reject new entries (NOM-7 snapshot semantics).
/// </summary>
public interface IPayrollService
{
    Task<IReadOnlyList<PayrollEntryView>> ListAsync(long periodId, CancellationToken cancellationToken = default);

    /// <summary>M-12: includes deactivated entries so an administrator can reactivate them.</summary>
    Task<IReadOnlyList<PayrollEntryView>> ListIncludingInactiveAsync(long periodId, CancellationToken cancellationToken = default);

    Task<PayrollResult> CreateAsync(long periodId, long jobRoleId, decimal baseSalary, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default);

    Task<PayrollResult> UpdateAsync(long entryId, decimal baseSalary, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default);

    /// <summary>M-12: replaces the legacy destructive delete with a logical deactivation.</summary>
    Task<PayrollResult> DeactivateAsync(long entryId, CancellationToken cancellationToken = default);

    Task<PayrollResult> ReactivateAsync(long entryId, CancellationToken cancellationToken = default);
}