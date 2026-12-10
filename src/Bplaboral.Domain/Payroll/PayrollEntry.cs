namespace Bplaboral.Domain.Payroll;

/// <summary>
/// T2-09 (approved NOM-1…NOM-7, FRE-3, FRE-5, GE-6): one payroll entry for a job in a
/// period. Amounts are <c>numeric(18,2)</c> (GE-6); the payroll factor is derived
/// server-side as <c>annual_package / monthly_salary</c>, half-up to 2 dp (NOM-1/NOM-2);
/// foreign-currency pay is a separate component, never converted (FRE-5). The factor is
/// recomputed whenever the amounts change; client totals are ignored.
/// </summary>
public sealed class PayrollEntry
{
    /// <summary>NOM-2: half-up rounding at 2 decimals, applied once at persistence.</summary>
    public const int FactorDecimalPlaces = 2;

    private PayrollEntry()
    {
    }

    private PayrollEntry(
        long tenantId,
        long periodId,
        long departmentId,
        long jobRoleId,
        decimal baseSalary,
        decimal monthlySalary,
        decimal annualPackage,
        decimal foreignCurrencyMonthly,
        decimal factor,
        bool factorOutOfRange,
        int? tenureYears,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.DepartmentId = departmentId;
        this.JobRoleId = jobRoleId;
        this.MonthlySalary = monthlySalary;
        this.AnnualPackage = annualPackage;
        this.ForeignCurrencyMonthly = foreignCurrencyMonthly;
        this.Factor = factor;
        this.FactorOutOfRange = factorOutOfRange;
        this.TenureYears = tenureYears;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    public long DepartmentId { get; private set; }

    public long JobRoleId { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public Bplaboral.Domain.Departments.JobRole? JobRole { get; private set; }

    public Bplaboral.Domain.Departments.Department? Department { get; private set; }

    public Period? Period { get; private set; }

    /// <summary>NOM-1: server-derived decimal(9,2), recomputed when the amounts change.</summary>
    public decimal MonthlySalary { get; private set; }

    public decimal AnnualPackage { get; private set; }

    /// <summary>FRE-5: separate foreign-currency monthly component; excluded from local totals, never converted.</summary>
    public decimal ForeignCurrencyMonthly { get; private set; }

    /// <summary>NOM-1/NOM-2: annual_package / monthly_salary, half-up at 2 dp, computed server-side.</summary>
    public decimal Factor { get; private set; }

    /// <summary>FRE-3: warning flag when the factor falls outside [12, 18].</summary>
    public bool FactorOutOfRange { get; private set; }

    /// <summary>RES-6: whole years; null means not captured ("n/d").</summary>
    public int? TenureYears { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>NOM-2: half-up rounding to 2 decimal places, away from zero on exact halves.</summary>
    public static decimal RoundFactor(decimal raw)
    {
        // Half-up: add half of the last kept digit before truncating toward negative infinity.
        return decimal.Floor((raw * 100m) + 0.5m) / 100m;
    }

    /// <summary>NOM-1/NOM-2: the canonical server-side factor derivation.</summary>
    public static (decimal Factor, bool OutOfRange) DeriveFactor(decimal monthlySalary, decimal annualPackage)
    {
        if (monthlySalary == 0m)
        {
            // NOM-3: zero monthly salary is rejected for new input by the service; this
            // derivation path is only reached with a validated positive salary.
            throw new ArgumentOutOfRangeException(nameof(monthlySalary));
        }

        decimal raw = annualPackage / monthlySalary;
        decimal rounded = RoundFactor(raw);
        bool outOfRange = rounded < 12m || rounded > 18m;
        return (rounded, outOfRange);
    }

    public void SetTenureYears(int? tenureYears)
    {
        if (tenureYears is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenureYears));
        }

        this.TenureYears = tenureYears;
        this.Touch();
    }

    public void UpdateAmounts(decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly)
    {
        if (monthlySalary <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlySalary), "NOM-3: the monthly salary must be positive for new input.");
        }

        if (annualPackage < monthlySalary)
        {
            // NOM-4: base <= monthly <= annual is enforced by the service; here the package
            // must at least cover the monthly amount.
            throw new ArgumentException("NOM-4: the annual package must be greater than or equal to the monthly salary.", nameof(annualPackage));
        }

        if (foreignCurrencyMonthly < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(foreignCurrencyMonthly));
        }

        (decimal factor, bool outOfRange) = DeriveFactor(monthlySalary, annualPackage);
        this.MonthlySalary = decimal.Round(monthlySalary, 2);
        this.AnnualPackage = annualPackage;
        this.ForeignCurrencyMonthly = foreignCurrencyMonthly;
        this.Factor = factor;
        this.FactorOutOfRange = outOfRange;
        this.Touch();
    }

    private void Touch() => this.UpdatedAt = DateTimeOffset.UtcNow;

    public static PayrollEntry Create(
        long tenantId,
        long periodId,
        long departmentId,
        long jobRoleId,
        decimal monthlySalary,
        decimal annualPackage,
        decimal foreignCurrencyMonthly = 0m,
        DateTimeOffset? createdAt = null,
        int? tenureYears = null)
    {
        if (tenantId <= 0 || periodId <= 0 || departmentId <= 0 || jobRoleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        DateTimeOffset now = createdAt ?? DateTimeOffset.UtcNow;
        var entry = new PayrollEntry(tenantId, periodId, departmentId, jobRoleId, 0m, 0m, 0m, 0m, 0m, false, tenureYears, now);
        entry.UpdateAmounts(monthlySalary, annualPackage, foreignCurrencyMonthly);
        return entry;
    }
}