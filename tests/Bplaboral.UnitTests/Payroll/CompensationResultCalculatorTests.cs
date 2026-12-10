using Bplaboral.Domain.Payroll;

namespace Bplaboral.UnitTests.Payroll;

public sealed class CompensationResultCalculatorTests
{
    [Theory]
    [InlineData(0, "0–<20 %")]
    [InlineData(20, "20–<40 %")]
    [InlineData(40, "40–<60 %")]
    [InlineData(60, "60–<80 %")]
    [InlineData(80, "80–100 %")]
    public void Buckets_are_uniform_and_semi_open(decimal percent, string expected)
    {
        Assert.Equal(expected, CompensationResultCalculator.RangeBucket(percent, 100m));
    }

    [Fact]
    public void Zero_or_missing_denominators_are_not_available()
    {
        Assert.Equal("n/d", CompensationResultCalculator.RangeBucket(100m, 0m));
        Assert.Null(CompensationResultCalculator.CompaRatio(100m, 0m));
        SalesComparison comparison = CompensationResultCalculator.SalesDifference(100m, 0m);
        Assert.Null(comparison.Difference);
        Assert.Null(comparison.Ratio);
        Assert.Null(CompensationResultCalculator.BudgetDifference(100m, 0m));
        Assert.Equal("n/d", CompensationResultCalculator.Tenure(null));
    }

    [Fact]
    public void Compa_ratio_and_absolute_difference_use_the_band_midpoint()
    {
        Assert.Equal(-10m, CompensationResultCalculator.AbsoluteDifference(90m, 100m));
        Assert.Equal(0.9m, CompensationResultCalculator.CompaRatio(90m, 100m));
        Assert.Equal("3", CompensationResultCalculator.Tenure(3));
    }
}