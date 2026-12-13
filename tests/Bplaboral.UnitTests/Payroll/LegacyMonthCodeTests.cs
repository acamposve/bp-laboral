using Bplaboral.Domain.Payroll;

namespace Bplaboral.UnitTests.Payroll;

/// <summary>
/// T3-13: explicit legacy month-code mapping semantics. The code is opaque data; the value object
/// only validates the calendar target and derives the inclusive payroll period range.
/// </summary>
public sealed class LegacyMonthCodeTests
{
    [Fact]
    public void Default_label_and_period_range_are_deterministic()
    {
        LegacyMonthCode mapping = LegacyMonthCode.Create(10, 202601, 2026, 1);

        Assert.Equal("2026-01", mapping.Label);
        Assert.Equal(new DateOnly(2026, 1, 1), mapping.StartDate);
        Assert.Equal(new DateOnly(2026, 1, 31), mapping.EndDate);
    }

    [Fact]
    public void Leap_february_and_december_end_on_the_correct_day()
    {
        LegacyMonthCode february = LegacyMonthCode.Create(10, 202402, 2024, 2, "Feb 2024");
        LegacyMonthCode december = LegacyMonthCode.Create(10, 202612, 2026, 12);

        Assert.Equal(new DateOnly(2024, 2, 29), february.EndDate);
        Assert.Equal(new DateOnly(2026, 12, 31), december.EndDate);
    }

    [Theory]
    [InlineData(0, 202601, 2026, 1)]
    [InlineData(10, 0, 2026, 1)]
    [InlineData(10, -1, 2026, 1)]
    [InlineData(10, 202601, 1899, 1)]
    [InlineData(10, 202601, 3000, 1)]
    [InlineData(10, 202601, 2026, 0)]
    [InlineData(10, 202601, 2026, 13)]
    public void Invalid_tenant_code_year_or_month_is_rejected(long tenantId, int code, int year, int month)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => LegacyMonthCode.Create(tenantId, code, year, month));
    }

    [Fact]
    public void Label_is_trimmed_and_bounded()
    {
        LegacyMonthCode mapping = LegacyMonthCode.Create(10, 202601, 2026, 1, "  Ene 2026  ");
        Assert.Equal("Ene 2026", mapping.Label);

        Assert.Throws<ArgumentException>(
            () => LegacyMonthCode.Create(10, 202601, 2026, 1, new string('x', LegacyMonthCode.MaxLabelLength + 1)));
    }
}