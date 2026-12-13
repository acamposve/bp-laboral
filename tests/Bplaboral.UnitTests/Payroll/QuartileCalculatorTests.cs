using Bplaboral.Domain.Payroll;

namespace Bplaboral.UnitTests.Payroll;

/// <summary>
/// T3-11: deterministic quartile boundaries, exact decimal edges, explicit null policies and
/// half-up display rounding. All values are synthetic.
/// </summary>
public sealed class QuartileCalculatorTests
{
    [Fact]
    public void Buckets_are_exact_and_non_overlapping_at_the_edges()
    {
        QuartileCalculation calculation = QuartileCalculator.Calculate(
        [
            new(1, 0m),
            new(2, 249.99m),
            new(3, 250m),
            new(4, 499.99m),
            new(5, 500m),
            new(6, 749.99m),
            new(7, 750m),
            new(8, 1000m),
        ]);

        Assert.Equal(1000m, calculation.MaxAnnualPackage);
        Assert.Equal(8, calculation.JobCount);
        Assert.Equal(8, calculation.ClassifiedCount);
        Assert.Null(calculation.NullReason);
        Assert.Equal(2, Count(calculation, 1));
        Assert.Equal(2, Count(calculation, 2));
        Assert.Equal(2, Count(calculation, 3));
        Assert.Equal(2, Count(calculation, 4));
        Assert.Equal(8, calculation.Counts.Sum(count => count.Count));

        Assert.Equal(1, Ordinal(calculation, 1));
        Assert.Equal(1, Ordinal(calculation, 2));
        Assert.Equal(2, Ordinal(calculation, 3));
        Assert.Equal(2, Ordinal(calculation, 4));
        Assert.Equal(3, Ordinal(calculation, 5));
        Assert.Equal(3, Ordinal(calculation, 6));
        Assert.Equal(4, Ordinal(calculation, 7));
        Assert.Equal(4, Ordinal(calculation, 8));

        Assert.All(calculation.Rows, row => Assert.Null(row.NullReason));
    }

    [Fact]
    public void The_maximum_of_one_scope_is_in_the_closed_top_edge()
    {
        QuartileCalculation calculation = QuartileCalculator.Calculate(
        [
            new(1, 1000m),
            new(2, 2000m),
        ]);

        Assert.Equal(2000m, calculation.MaxAnnualPackage);
        Assert.Equal(3, Ordinal(calculation, 1));
        Assert.Equal(4, Ordinal(calculation, 2));
        Assert.Equal("100.00", Percent(calculation, 2));
    }

    [Fact]
    public void The_maximum_is_computed_from_the_population_that_is_supplied()
    {
        QuartileCalculation company = QuartileCalculator.Calculate(
        [
            new(1, 1000m),
            new(2, 6000m),
        ]);
        QuartileCalculation department = QuartileCalculator.Calculate(
        [
            new(1, 1000m),
            new(2, 4000m),
        ]);

        Assert.Equal(6000m, company.MaxAnnualPackage);
        Assert.Equal(1, Ordinal(company, 1));
        Assert.Equal(4000m, department.MaxAnnualPackage);
        Assert.Equal(2, Ordinal(department, 1));
    }

    [Fact]
    public void Empty_population_reports_no_jobs_and_explicit_zero_counts()
    {
        QuartileCalculation calculation = QuartileCalculator.Calculate([]);

        Assert.Null(calculation.MaxAnnualPackage);
        Assert.Equal(0, calculation.JobCount);
        Assert.Equal(0, calculation.ClassifiedCount);
        Assert.Equal(QuartileNullReasons.NoJobs, calculation.NullReason);
        Assert.Empty(calculation.Rows);
        Assert.All(calculation.Counts, count => Assert.Equal(0, count.Count));
        Assert.Equal([1, 2, 3, 4], calculation.Counts.Select(count => count.BucketOrdinal));
    }

    [Fact]
    public void Zero_maximum_is_not_classified_and_never_divides_by_zero()
    {
        QuartileCalculation calculation = QuartileCalculator.Calculate(
        [
            new(1, 0m),
            new(2, 0m),
        ]);

        Assert.Equal(0m, calculation.MaxAnnualPackage);
        Assert.Equal(2, calculation.JobCount);
        Assert.Equal(0, calculation.ClassifiedCount);
        Assert.Equal(QuartileNullReasons.ZeroMaximum, calculation.NullReason);
        Assert.All(calculation.Rows, row =>
        {
            Assert.Null(row.BucketOrdinal);
            Assert.Null(row.PercentOfMax);
            Assert.Equal(QuartileNullReasons.ZeroMaximum, row.NullReason);
        });
        Assert.All(calculation.Counts, count => Assert.Equal(0, count.Count));
    }

    [Fact]
    public void Percentages_are_half_up_at_two_decimals()
    {
        QuartileCalculation thirds = QuartileCalculator.Calculate(
        [
            new(1, 1000m),
            new(2, 2000m),
            new(3, 3000m),
        ]);
        Assert.Equal("33.33", Percent(thirds, 1));
        Assert.Equal("66.67", Percent(thirds, 2));
        Assert.Equal("100.00", Percent(thirds, 3));

        QuartileCalculation halves = QuartileCalculator.Calculate(
        [
            new(1, 987.6m),
            new(2, 8000m),
        ]);
        // 987.6 / 8000 × 100 = 12.345 exactly; half-up at 2 decimals is 12.35.
        Assert.Equal("12.35", Percent(halves, 1));
        Assert.Equal("100.00", Percent(halves, 2));
    }

    [Fact]
    public void Rounding_uses_half_up_away_from_zero()
    {
        Assert.Equal(12.35m, QuartileCalculator.Round(12.345m, 2));
        Assert.Equal(12.34m, QuartileCalculator.Round(12.3449m, 2));
        Assert.Equal(-12.35m, QuartileCalculator.Round(-12.345m, 2));
    }

    [Fact]
    public void Negative_annual_packages_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => QuartileCalculator.Calculate([new(1, -0.01m)]));
    }

    private static int Count(QuartileCalculation calculation, int ordinal) =>
        calculation.Counts.Single(count => count.BucketOrdinal == ordinal).Count;

    private static int? Ordinal(QuartileCalculation calculation, long jobRoleId) =>
        calculation.Rows.Single(row => row.JobRoleId == jobRoleId).BucketOrdinal;

    private static string? Percent(QuartileCalculation calculation, long jobRoleId)
    {
        decimal? value = calculation.Rows.Single(row => row.JobRoleId == jobRoleId).PercentOfMax;
        return value?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}