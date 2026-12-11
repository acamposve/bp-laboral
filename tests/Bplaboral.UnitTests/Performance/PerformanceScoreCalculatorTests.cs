using Bplaboral.Domain.Performance;

namespace Bplaboral.UnitTests.Performance;

/// <summary>DES-1…DES-6 approved scoring rules as pure domain tests.</summary>
public sealed class PerformanceScoreCalculatorTests
{
    [Fact]
    public void Task_weight_is_objective_weight_over_task_count()
    {
        Assert.Equal(10m, PerformanceScoreCalculator.TaskWeight(20, 2));
        Assert.Equal(6.6666666666666666666666666667m, PerformanceScoreCalculator.TaskWeight(20, 3));
    }

    [Fact]
    public void Task_result_is_weight_times_quality()
    {
        Assert.Equal(50m, PerformanceScoreCalculator.TaskResult(10m, 5));
        Assert.Equal(10m, PerformanceScoreCalculator.TaskResult(10m, 1));
    }

    [Fact]
    public void Objective_score_sums_task_results_and_caps_at_1000()
    {
        // Two objectives of weight 100 each; 5 tasks each rated 5 → 200 × 5 = 1000.
        var objectives = new (int, IReadOnlyList<int>)[]
        {
            (100, [5, 5, 5, 5, 5]),
            (100, [5, 5, 5, 5, 5]),
        };
        Assert.Equal(1000m, PerformanceScoreCalculator.ObjectiveScore(objectives));
    }

    [Fact]
    public void Objective_score_rejects_weights_not_summing_to_200()
    {
        var objectives = new[] { (100, (IReadOnlyList<int>)[5]) };
        Assert.Throws<ArgumentException>(() => PerformanceScoreCalculator.ObjectiveScore(objectives));
    }

    [Fact]
    public void Competency_score_is_weight_times_rango_summed()
    {
        var competencies = new List<(int Weight, int Rango)>
        {
            (100, 4),
            (100, 5),
        };
        Assert.Equal(900m, PerformanceScoreCalculator.CompetencyScore(competencies));
    }

    [Fact]
    public void Competency_score_rejects_weights_not_summing_to_200()
    {
        var competencies = new List<(int, int)> { (150, 5), (100, 5) };
        Assert.Throws<ArgumentException>(() => PerformanceScoreCalculator.CompetencyScore(competencies));
    }

    [Fact]
    public void Categories_are_half_open_and_reject_above_1000()
    {
        Assert.Equal(PerformanceCategory.Excellent, PerformanceScoreCalculator.Categorize(801m));
        Assert.Equal(PerformanceCategory.Excellent, PerformanceScoreCalculator.Categorize(1000m));
        Assert.Equal(PerformanceCategory.Good, PerformanceScoreCalculator.Categorize(801m - 0.01m));
        Assert.Equal(PerformanceCategory.Good, PerformanceScoreCalculator.Categorize(601m));
        Assert.Equal(PerformanceCategory.Regular, PerformanceScoreCalculator.Categorize(401m));
        Assert.Equal(PerformanceCategory.Insufficient, PerformanceScoreCalculator.Categorize(201m));
        Assert.Equal(PerformanceCategory.Deficient, PerformanceScoreCalculator.Categorize(200.99m));
        Assert.Throws<ArgumentOutOfRangeException>(() => PerformanceScoreCalculator.Categorize(1000.01m));
    }

    [Fact]
    public void Round_is_half_up_at_two_decimals()
    {
        Assert.Equal(66.67m, PerformanceScoreCalculator.Round(66.665m));
        Assert.Equal(0.01m, PerformanceScoreCalculator.Round(0.005m));
    }

    [Fact]
    public void Category_labels_are_spanish()
    {
        Assert.Equal("Excelente", PerformanceScoreCalculator.CategoryLabel(PerformanceCategory.Excellent));
        Assert.Equal("Deficiente", PerformanceScoreCalculator.CategoryLabel(PerformanceCategory.Deficient));
    }
}