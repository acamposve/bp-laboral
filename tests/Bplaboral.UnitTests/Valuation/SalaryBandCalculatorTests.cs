using Bplaboral.Domain.Valuation;

namespace Bplaboral.UnitTests.Valuation;

public sealed class SalaryBandCalculatorTests
{
    [Fact]
    public void Bands_use_ordinal_compounding_and_exact_decimals()
    {
        SalaryBandCalculation result = SalaryBandCalculator.Calculate(
            minimumSalary: 1000m,
            growthRate: 0.5m,
            progressionRate: 0.9m,
            gradeCount: 3,
            population: 7);

        Assert.Equal(7, result.Population);
        Assert.Equal(3, result.Rows.Count);
        Assert.Equal(1, result.Rows[0].GradeOrdinal);
        Assert.Equal(1000m, result.Rows[0].MonthlyMinimum);
        Assert.Equal(1900m, result.Rows[0].MonthlyMidpoint);
        Assert.Equal(3610m, result.Rows[0].MonthlyMaximum);
        Assert.Equal(12000m, result.Rows[0].AnnualMinimum);
        Assert.Equal(1500m, result.Rows[1].MonthlyMinimum);
        Assert.Equal(2250m, result.Rows[2].MonthlyMinimum);
    }

    [Fact]
    public void Invalid_parameters_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandCalculator.Calculate(0m, 0.5m, 0.9m, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandCalculator.Calculate(1000m, -0.1m, 0.9m, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandCalculator.Calculate(1000m, 0.5m, 0.9m, 0, 0));
    }
}