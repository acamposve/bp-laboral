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
            () => PayrollEntry.Create(10, 1, 2, 3, 0m, 12000m));
    }

    [Fact]
    public void Annual_package_must_cover_monthly_salary()
    {
        // NOM-4: base <= monthly <= annual.
        Assert.Throws<ArgumentException>(
            () => PayrollEntry.Create(10, 1, 2, 3, 1000m, 900m));
    }

    [Fact]
    public void Foreign_currency_is_stored_without_conversion()
    {
        // FRE-5: separate component, never converted or mixed into local totals.
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 15000m, 200m);
        Assert.Equal(200m, entry.ForeignCurrencyMonthly);
        Assert.Equal(15.00m, entry.Factor);
    }

    [Fact]
    public void Update_recomputes_the_factor_server_side()
    {
        PayrollEntry entry = PayrollEntry.Create(10, 1, 2, 3, 1000m, 15000m);
        Assert.Equal(15.00m, entry.Factor);
        Assert.False(entry.FactorOutOfRange);

        entry.UpdateAmounts(1000m, 12500m, 0m);
        Assert.Equal(12.50m, entry.Factor);
        Assert.False(entry.FactorOutOfRange);

        entry.UpdateAmounts(1000m, 11500m, 0m);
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
}