namespace Bplaboral.Application.Payroll;

/// <summary>Read model for one payroll entry row.</summary>
public sealed record PayrollEntryView(
    long Id,
    long PeriodId,
    string PeriodName,
    long JobRoleId,
    string JobName,
    string DepartmentName,
    decimal MonthlySalary,
    decimal AnnualPackage,
    decimal ForeignCurrencyMonthly,
    decimal Factor,
    bool FactorOutOfRange,
    int? TenureYears);

/// <summary>Outcome of a payroll mutation (NOM-1…NOM-7, FRE-3, FRE-5).</summary>
public enum PayrollOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    PeriodClosed = 2,
    JobNotFound = 3,
    InvalidAmounts = 4,
    DuplicateEntry = 5,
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

    Task<PayrollResult> CreateAsync(long periodId, long jobRoleId, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default);

    Task<PayrollResult> UpdateAsync(long entryId, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default);
}