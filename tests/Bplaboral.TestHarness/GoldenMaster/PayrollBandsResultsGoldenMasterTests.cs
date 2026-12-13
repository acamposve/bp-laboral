using System.Text.Json;

using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Valuation;

namespace Bplaboral.TestHarness.GoldenMaster;

/// <summary>
/// T3-12 synthetic golden-master campaign for payroll, salary bands and payroll results.
/// The fixtures record inputs, expected outputs, rounding and null behaviour; every value is
/// synthetic and no tenant, worker, company or production datum is read.
/// </summary>
public sealed class PayrollBandsResultsGoldenMasterTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("t3-12-payroll.json")]
    [InlineData("t3-12-salary-bands.json")]
    [InlineData("t3-12-results.json")]
    public void Fixtures_record_the_synthetic_capture_template(string fixtureName)
    {
        using JsonDocument fixture = ReadFixture(fixtureName);
        JsonElement capture = fixture.RootElement.GetProperty("capture");

        foreach (string required in new[]
        {
            "case_id", "module", "provenance", "period", "role", "currency", "rounding", "intermediates",
        })
        {
            Assert.True(
                capture.TryGetProperty(required, out _),
                $"{fixtureName} capture metadata is missing '{required}'.");
        }

        Assert.Equal("synthetic-only", capture.GetProperty("provenance").GetString());
        Assert.True(capture.GetProperty("intermediates").GetArrayLength() > 0);
    }

    [Fact]
    public void Payroll_factor_and_amounts_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-payroll.json");
        JsonElement cases = fixture.RootElement.GetProperty("cases");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            PayrollEntry entry = PayrollEntry.Create(
                1,
                1,
                1,
                1,
                input.GetProperty("base_salary").GetDecimal(),
                input.GetProperty("monthly_salary").GetDecimal(),
                input.GetProperty("annual_package").GetDecimal(),
                input.GetProperty("foreign_currency_monthly").GetDecimal(),
                FixedNow,
                ReadNullableInt(input, "tenure_years"));

            actual[property.Name] = new
            {
                factor = entry.Factor,
                factor_out_of_range = entry.FactorOutOfRange,
                monthly_salary = entry.MonthlySalary,
                annual_package = entry.AnnualPackage,
                foreign_currency_monthly = entry.ForeignCurrencyMonthly,
                tenure_years = entry.TenureYears,
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Payroll_rejects_zero_monthly_salary_short_annual_package_and_negative_foreign_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PayrollEntry.Create(1, 1, 1, 1, 0m, 0m, 12000m));
        Assert.Throws<ArgumentException>(
            () => PayrollEntry.Create(1, 1, 1, 1, 1000m, 1000m, 999m));
        Assert.Throws<ArgumentException>(
            () => PayrollEntry.Create(1, 1, 1, 1, 1001m, 1000m, 12000m));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PayrollEntry.Create(1, 1, 1, 1, 1000m, 1000m, 12000m, -0.01m));
    }

    [Fact]
    public void Salary_bands_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-salary-bands.json");
        JsonElement cases = fixture.RootElement.GetProperty("cases");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            SalaryBandCalculation calculation = SalaryBandCalculator.Calculate(
                input.GetProperty("minimum_salary").GetDecimal(),
                input.GetProperty("growth_rate").GetDecimal(),
                input.GetProperty("progression_rate").GetDecimal(),
                input.GetProperty("annual_minimum_salary").GetDecimal(),
                input.GetProperty("annual_growth_rate").GetDecimal(),
                input.GetProperty("annual_progression_rate").GetDecimal(),
                input.GetProperty("grade_count").GetInt32(),
                input.GetProperty("population").GetInt32());

            actual[property.Name] = new
            {
                population = calculation.Population,
                rows = calculation.Rows.Select(row => new
                {
                    grade_ordinal = row.GradeOrdinal,
                    monthly_minimum = row.MonthlyMinimum,
                    monthly_midpoint = row.MonthlyMidpoint,
                    monthly_maximum = row.MonthlyMaximum,
                    annual_minimum = row.AnnualMinimum,
                    annual_midpoint = row.AnnualMidpoint,
                    annual_maximum = row.AnnualMaximum,
                }).ToArray(),
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Salary_bands_reject_non_positive_minimum_negative_rates_zero_grades_and_negative_population()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(0m, 0.5m, 0.9m, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(1000m, -0.1m, 0.9m, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(1000m, 0.5m, -0.1m, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(1000m, 0.5m, 0.9m, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(1000m, 0.5m, 0.9m, 1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SalaryBandCalculator.Calculate(1000m, 0.5m, 0.9m, 0m, 0.5m, 0.9m, 1, 0));
    }

    [Fact]
    public void Range_buckets_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-results.json");
        JsonElement cases = fixture.RootElement.GetProperty("range_buckets");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            actual[property.Name] = new
            {
                value = CompensationResultCalculator.RangeBucket(
                    input.GetProperty("annual_cost").GetDecimal(),
                    ReadNullableDecimal(input, "band_maximum")),
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Band_comparisons_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-results.json");
        JsonElement cases = fixture.RootElement.GetProperty("band_comparisons");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            decimal annualCost = input.GetProperty("annual_cost").GetDecimal();
            decimal? bandMidpoint = ReadNullableDecimal(input, "band_midpoint");

            actual[property.Name] = new
            {
                absolute_difference = CompensationResultCalculator.AbsoluteDifference(annualCost, bandMidpoint),
                compa_ratio = CompensationResultCalculator.CompaRatio(annualCost, bandMidpoint),
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Sales_comparison_matches_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-results.json");
        JsonElement cases = fixture.RootElement.GetProperty("sales");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            SalesComparison comparison = CompensationResultCalculator.SalesDifference(
                input.GetProperty("total_cost").GetDecimal(),
                ReadNullableDecimal(input, "sales"));

            actual[property.Name] = new
            {
                difference = comparison.Difference,
                ratio = comparison.Ratio,
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Budget_difference_matches_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-results.json");
        JsonElement cases = fixture.RootElement.GetProperty("budget");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            actual[property.Name] = new
            {
                value = CompensationResultCalculator.BudgetDifference(
                    input.GetProperty("total_cost").GetDecimal(),
                    ReadNullableDecimal(input, "budget")),
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    [Fact]
    public void Tenure_matches_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture("t3-12-results.json");
        JsonElement cases = fixture.RootElement.GetProperty("tenure");
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            actual[property.Name] = new
            {
                value = CompensationResultCalculator.Tenure(ReadNullableInt(input, "whole_years")),
            };
        }

        AssertMatches(ExpectedCases(cases), actual);
    }

    private static Dictionary<string, JsonElement> ExpectedCases(JsonElement section)
    {
        var expected = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (JsonProperty property in section.EnumerateObject())
        {
            expected[property.Name] = property.Value.GetProperty("expected");
        }

        return expected;
    }

    private static void AssertMatches(
        Dictionary<string, JsonElement> expected,
        Dictionary<string, object?> actual)
    {
        string expectedJson = JsonSerializer.Serialize(expected);
        string actualJson = JsonSerializer.Serialize(actual);
        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expectedJson, actualJson);
        Assert.True(
            differences.Count == 0,
            string.Join(
                Environment.NewLine,
                differences.Select(difference =>
                    $"{difference.Path}: expected {difference.Expected}, actual {difference.Actual}")));
    }

    private static JsonDocument ReadFixture(string name)
    {
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "GoldenMaster", name)));
    }

    private static decimal? ReadNullableDecimal(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return value.GetDecimal();
    }

    private static int? ReadNullableInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return value.GetInt32();
    }
}