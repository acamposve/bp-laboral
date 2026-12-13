using Bplaboral.Application.Payroll;
using Bplaboral.Domain.Payroll;

namespace Bplaboral.UnitTests.Payroll;

/// <summary>
/// T3-10: deterministic job-level indicator arithmetic, null policies and half-up rounding.
/// </summary>
public sealed class IndicatorCalculatorTests
{
    [Fact]
    public void Jobs_produce_the_approved_aggregates()
    {
        IndicatorInput[] rows =
        [
            new(1000m, 15000m, 1.0m, 2),
            new(1200m, 18000m, 1.2m, 4),
            new(800m, 12000m, null, null),
        ];

        IReadOnlyDictionary<string, IndicatorValue> values = ToDictionary(IndicatorCalculator.Calculate(rows));

        Assert.Equal(3m, values[IndicatorCodes.Headcount].Value);
        Assert.Null(values[IndicatorCodes.Headcount].NullReason);
        Assert.Equal(3000.00m, values[IndicatorCodes.MonthlySalarySum].Value);
        Assert.Equal(1000.00m, values[IndicatorCodes.MonthlySalaryAverage].Value);
        Assert.Equal(800.00m, values[IndicatorCodes.MonthlySalaryMin].Value);
        Assert.Equal(1200.00m, values[IndicatorCodes.MonthlySalaryMax].Value);
        Assert.Equal(45000.00m, values[IndicatorCodes.AnnualCostTotal].Value);
        Assert.Equal(1.1000m, values[IndicatorCodes.CompaRatioAverage].Value);
        Assert.Equal(3.00m, values[IndicatorCodes.TenureAverageYears].Value);
    }

    [Fact]
    public void Empty_period_uses_explicit_null_policies()
    {
        IReadOnlyDictionary<string, IndicatorValue> values = ToDictionary(IndicatorCalculator.Calculate([]));

        Assert.Equal(0m, values[IndicatorCodes.Headcount].Value);
        Assert.Equal(0.00m, values[IndicatorCodes.MonthlySalarySum].Value);
        Assert.Equal(0.00m, values[IndicatorCodes.AnnualCostTotal].Value);

        Assert.Null(values[IndicatorCodes.MonthlySalaryAverage].Value);
        Assert.Equal(IndicatorNullReasons.NoJobs, values[IndicatorCodes.MonthlySalaryAverage].NullReason);
        Assert.Null(values[IndicatorCodes.MonthlySalaryMin].Value);
        Assert.Equal(IndicatorNullReasons.NoJobs, values[IndicatorCodes.MonthlySalaryMin].NullReason);
        Assert.Null(values[IndicatorCodes.MonthlySalaryMax].Value);
        Assert.Equal(IndicatorNullReasons.NoJobs, values[IndicatorCodes.MonthlySalaryMax].NullReason);
        Assert.Null(values[IndicatorCodes.CompaRatioAverage].Value);
        Assert.Equal(IndicatorNullReasons.NoComparableRows, values[IndicatorCodes.CompaRatioAverage].NullReason);
        Assert.Null(values[IndicatorCodes.TenureAverageYears].Value);
        Assert.Equal(IndicatorNullReasons.NoTenureCaptured, values[IndicatorCodes.TenureAverageYears].NullReason);
    }

    [Fact]
    public void Averages_round_half_up_at_the_approved_scale()
    {
        IndicatorInput[] rows =
        [
            new(1000.00m, 15000m, 0.3333m, 1),
            new(1000.00m, 15000m, 0.3333m, 2),
            new(1001.00m, 15000m, 0.3334m, 2),
        ];

        IReadOnlyDictionary<string, IndicatorValue> values = ToDictionary(IndicatorCalculator.Calculate(rows));

        // 3001 / 3 = 1000.333... -> 1000.33; (0.3333 + 0.3333 + 0.3334) / 3 = 0.333333... -> 0.3333;
        // (1 + 2 + 2) / 3 = 1.666... -> 1.67.
        Assert.Equal(1000.33m, values[IndicatorCodes.MonthlySalaryAverage].Value);
        Assert.Equal(0.3333m, values[IndicatorCodes.CompaRatioAverage].Value);
        Assert.Equal(1.67m, values[IndicatorCodes.TenureAverageYears].Value);
    }

    [Fact]
    public void Exact_halves_round_away_from_zero()
    {
        Assert.Equal(2.35m, IndicatorCalculator.Round(2.345m, 2));
        Assert.Equal(2.34m, IndicatorCalculator.Round(2.3449m, 2));
        Assert.Equal(-2.35m, IndicatorCalculator.Round(-2.345m, 2));
        Assert.Equal(1.2001m, IndicatorCalculator.Round(1.20005m, 4));
    }

    [Fact]
    public void Catalog_and_calculator_cover_the_same_eight_codes()
    {
        string[] calculated = IndicatorCalculator.Calculate([]).Select(value => value.Code).ToArray();
        string[] catalog = IndicatorCatalog.All.Select(definition => definition.Code).ToArray();

        Assert.Equal(8, catalog.Length);
        Assert.Equal(catalog, calculated);
        Assert.Equal(catalog.Length, catalog.Distinct(StringComparer.Ordinal).Count());
        Assert.All(IndicatorCatalog.All, definition =>
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Label));
            Assert.False(string.IsNullOrWhiteSpace(definition.Unit));
            Assert.False(string.IsNullOrWhiteSpace(definition.Definition));
            Assert.False(string.IsNullOrWhiteSpace(definition.NullPolicy));
            Assert.False(string.IsNullOrWhiteSpace(definition.Rounding));
        });
    }

    private static IReadOnlyDictionary<string, IndicatorValue> ToDictionary(IReadOnlyList<IndicatorValue> values) =>
        values.ToDictionary(value => value.Code, StringComparer.Ordinal);
}