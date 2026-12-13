using Bplaboral.Domain.Payroll;

namespace Bplaboral.UnitTests.Payroll;

/// <summary>
/// T2-09 domain invariants with the approved NOM/FRE/PER semantics. Synthetic data only.
/// </summary>
public sealed class PayrollDomainTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 31);

    // ---- Period (PER-1..PER-4) ----

    [Fact]
    public void Period_rejects_end_before_start()
    {
        Assert.Throws<ArgumentException>(() => Period.Create(10, PeriodKind.Payroll, "Enero", End, Start));
    }

    [Fact]
    public void Period_rejects_invalid_name_or_kind()
    {
        Assert.Throws<ArgumentException>(() => Period.Create(10, PeriodKind.Payroll, "  ", Start, End));
        Assert.Throws<ArgumentException>(() => Period.Create(10, PeriodKind.Payroll, new string('x', 101), Start, End));
        Assert.Throws<ArgumentOutOfRangeException>(() => Period.Create(10, (PeriodKind)99, "X", Start, End));
    }

    [Fact]
    public void Period_overlap_detection_follows_PER4()
    {
        Assert.True(Period.Overlaps(PeriodKind.Payroll, Start, End, End, End));
        Assert.True(Period.Overlaps(PeriodKind.Payroll, Start, End, Start.AddDays(5), End.AddDays(30)));
        Assert.False(Period.Overlaps(PeriodKind.Payroll, Start, End, End.AddDays(1), End.AddDays(30)));
    }

    [Fact]
    public void Period_lifecycle_is_explicit()
    {
        Period period = Period.Create(10, PeriodKind.Payroll, "Enero 2026", Start, End);
        Assert.Equal(PeriodStatus.Open, period.Status);
        period.Close();
        Assert.Equal(PeriodStatus.Closed, period.Status);
        period.Reopen();
        Assert.Equal(PeriodStatus.Open, period.Status);
    }

    // ---- PayrollEntry (NOM-1..NOM-4, FRE-3, FRE-5) ----

    [Fact]
    public void Factor_rounding_is_half_up_at_two_decimals()
    {
        // NOM-2: half-up, away from zero on exact halves.
        Assert.Equal(12.35m, PayrollEntry.RoundFactor(12.345m));
        Assert.Equal(12.34m, PayrollEntry.RoundFactor(12.3449m));
        Assert.Equal(12.35m, PayrollEntry.RoundFactor(12.345m));
        Assert.Equal(12.34m, PayrollEntry.RoundFactor(12.3444m));
        Assert.Equal(18.00m, PayrollEntry.RoundFactor(17.995m));
    }

    [Fact]
    public void Factor_is_annual_over_monthly()
    {
        (decimal factor, bool outOfRange) = PayrollEntry.DeriveFactor(1000m, 15000m);
        Assert.Equal(15.00m, factor);
        Assert.False(outOfRange);
    }

    [Fact]
    public void Factor_outside_12_18_is_flagged()
    {
        (decimal low, bool lowFlag) = PayrollEntry.DeriveFactor(1000m, 11000m);
        Assert.Equal(11.00m, low);
        Assert.True(lowFlag);

        (decimal high, bool highFlag) = PayrollEntry.DeriveFactor(1000m, 20000m);
        Assert.Equal(20.00m, high);
        Assert.True(highFlag);

        (decimal inside, bool insideFlag) = PayrollEntry.DeriveFactor(1000m, 15000m);
        Assert.Equal(15.00m, inside);
        Assert.False(insideFlag);
    }

    [Fact]
    public void Zero_monthly_salary_is_rejected_for_new_input()
    {
        // NOM-3: reject zero monthly salary for new input.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PayrollEntry.Create(10, 1, 2, 3, 0m, 0m, 12000m));
    }

    [Fact]
    public void Annual_package_must_cover_monthly_salary()
    {
        // NOM-4: base <= monthly <= annual.
        Assert.Throws<ArgumentException>(
            () => PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 900m));
    }

    [Fact]
    public void Foreign_currency_is_stored_without_conversion()
    {
        // FRE-5: separate component, never converted or mixed into local totals.
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 15000m, 200m);
        Assert.Equal(200m, entry.ForeignCurrencyMonthly);
        Assert.Equal(15.00m, entry.Factor);
    }

    [Fact]
    public void Update_recomputes_the_factor_server_side()
    {
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 15000m);
        Assert.Equal(15.00m, entry.Factor);
        Assert.False(entry.FactorOutOfRange);

        entry.UpdateAmounts(1000m, 1000m, 12500m, 0m);
        Assert.Equal(12.50m, entry.Factor);
        Assert.False(entry.FactorOutOfRange);

        entry.UpdateAmounts(1000m, 1000m, 11500m, 0m);
        Assert.Equal(11.50m, entry.Factor);
        Assert.True(entry.FactorOutOfRange);
    }

    [Fact]
    public void Half_up_rounding_boundary_cases()
    {
        Assert.Equal(12.34m, PayrollEntry.RoundFactor(12.344m));
        Assert.Equal(12.34m, PayrollEntry.RoundFactor(12.335m));
        Assert.Equal(12.33m, PayrollEntry.RoundFactor(12.3349m));
        Assert.Equal(12.34m, PayrollEntry.RoundFactor(12.3401m));
    }

    [Fact]
    public void Amounts_are_normalized_before_the_factor_is_derived_h8()
    {
        // H-08: 1.005 must be stored as 1.01, and the persisted factor must be the factor of the
        // persisted amounts (12.06 / 1.01), never 12.06 / 1.005 rounded away from the stored value.
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1.005m, 1.005m, 12.06m);

        Assert.Equal(1.01m, entry.BaseSalary);
        Assert.Equal(1.01m, entry.MonthlySalary);
        Assert.Equal(12.06m, entry.AnnualPackage);
        Assert.Equal(11.94m, entry.Factor);
        Assert.Equal(PayrollEntry.DeriveFactor(entry.MonthlySalary, entry.AnnualPackage).Factor, entry.Factor);
    }

    [Fact]
    public void Period_audit_requires_a_real_status_change_and_a_known_action()
    {
        Assert.Throws<ArgumentException>(() => PeriodAudit.Create(
            10, 1, PeriodAuditAction.Closed, 7, PeriodStatus.Closed, PeriodStatus.Closed, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentException>(() => PeriodAudit.Create(
            10, 1, PeriodAuditAction.Closed, 7, PeriodStatus.Open, PeriodStatus.Open, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => PeriodAudit.Create(
            10, 1, (PeriodAuditAction)99, 7, PeriodStatus.Open, PeriodStatus.Closed, DateTimeOffset.UnixEpoch));

        // An unauthenticated close (CLI/tests) is recorded with a null actor, never a fake id.
        PeriodAudit audit = PeriodAudit.Create(
            10, 1, PeriodAuditAction.Reopened, null, PeriodStatus.Closed, PeriodStatus.Open, DateTimeOffset.UnixEpoch);
        Assert.Null(audit.ActorUserId);
        Assert.Equal(PeriodStatus.Open, audit.NewStatus);
    }

    [Fact]
    public void Deactivation_is_logical_and_reversible_m12()
    {
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 15000m);
        Assert.True(entry.IsActive);

        entry.Deactivate(7, DateTimeOffset.UnixEpoch);
        Assert.False(entry.IsActive);
        Assert.Equal(7, entry.DeactivatedByUserId);
        Assert.Equal(DateTimeOffset.UnixEpoch, entry.DeactivatedAtUtc);

        // A deactivated entry is read-only until it is explicitly reactivated.
        Assert.Throws<InvalidOperationException>(() => entry.UpdateAmounts(1000m, 1200m, 18000m, 0m));
        Assert.Throws<InvalidOperationException>(() => entry.SetTenureYears(3));

        entry.Reactivate(DateTimeOffset.UnixEpoch.AddDays(1));
        Assert.True(entry.IsActive);
        Assert.Null(entry.DeactivatedAtUtc);
        Assert.Null(entry.DeactivatedByUserId);
        entry.UpdateAmounts(1000m, 1200m, 18000m, 0m);
    }

    [Fact]
    public void Deactivation_is_idempotent_and_rejects_an_invalid_actor_m12()
    {
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 15000m);
        entry.Deactivate(null, DateTimeOffset.UnixEpoch);
        Assert.False(entry.IsActive);
        entry.Deactivate(null, DateTimeOffset.UnixEpoch.AddHours(1));
        Assert.Null(entry.DeactivatedByUserId);

        PayrollEntry other = PayrollEntry.Create(10, 1, 2, 3, 1000m, 1000m, 15000m);
        Assert.Throws<ArgumentOutOfRangeException>(() => other.Deactivate(0, DateTimeOffset.UnixEpoch));
        other.Reactivate(DateTimeOffset.UnixEpoch);
        Assert.True(other.IsActive);
    }

    [Fact]
    public void Base_salary_is_preserved_apart_from_the_monthly_income()
    {
        // H-02/DES-6: the merit-increase base and the monthly income are different concepts.
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1200m, 1500m, 18000m);

        Assert.Equal(1200m, entry.BaseSalary);
        Assert.Equal(1500m, entry.MonthlySalary);
    }

    [Fact]
    public void Base_salary_must_not_exceed_the_monthly_salary()
    {
        // NOM-4: base <= monthly <= annual, hard-rejected for new input.
        Assert.Throws<ArgumentException>(() => PayrollEntry.Create(10, 1, 2, 3, 1500.01m, 1500m, 18000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => PayrollEntry.Create(10, 1, 2, 3, -0.01m, 1500m, 18000m));
    }

    [Fact]
    public void Update_keeps_the_base_salary()
    {
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1200m, 1500m, 18000m);

        entry.UpdateAmounts(1300m, 1600m, 19000m, 0m);

        Assert.Equal(1300m, entry.BaseSalary);
        Assert.Equal(1600m, entry.MonthlySalary);
    }

    [Fact]
    public void Money_is_normalized_half_up_at_two_decimals_h8()
    {
        Assert.Equal(1.01m, PayrollEntry.RoundMoney(1.005m));
        Assert.Equal(1.00m, PayrollEntry.RoundMoney(1.0049m));
        Assert.Equal(12.06m, PayrollEntry.RoundMoney(12.055m));
        Assert.Equal(0.00m, PayrollEntry.RoundMoney(0.004m));
    }
}