using Bplaboral.Domain.Performance;

namespace Bplaboral.UnitTests.Performance;

/// <summary>DES-1/DES-2/DES-7 entity invariants.</summary>
public sealed class PerformanceEvaluationTests
{
    [Fact]
    public void Create_rejects_non_positive_ids()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceEvaluation.Create(0, 1, 1, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceEvaluation.Create(1, 0, 1, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceEvaluation.Create(1, 1, 0, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Finalize_computes_scores_and_locks()
    {
        PerformanceEvaluation evaluation = PerformanceEvaluation.Create(7, 3, 5, DateTimeOffset.UtcNow);
        evaluation.Finalize(850m, 700m, 1234.56m, DateTimeOffset.UtcNow);

        Assert.Equal(PerformanceEvaluationStatus.Finalized, evaluation.Status);
        Assert.Equal(850m, evaluation.ObjectiveScore);
        Assert.Equal(700m, evaluation.CompetencyScore);
        Assert.Equal(1234.56m, evaluation.SalaryBaseSnapshot);
        Assert.NotNull(evaluation.FinalizedAtUtc);
    }

    [Fact]
    public void Finalize_twice_is_rejected_des1()
    {
        PerformanceEvaluation evaluation = PerformanceEvaluation.Create(7, 1, 1, DateTimeOffset.UtcNow);
        evaluation.Finalize(500m, 500m, 100m, DateTimeOffset.UtcNow);
        Assert.Throws<InvalidOperationException>(
            () => evaluation.Finalize(900m, 900m, 100m, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Finalize_rejects_scores_above_1000_des4()
    {
        PerformanceEvaluation evaluation = PerformanceEvaluation.Create(7, 1, 1, DateTimeOffset.UtcNow);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => evaluation.Finalize(1000.01m, 500m, 100m, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Task_rating_must_be_within_1_to_5()
    {
        PerformanceTask task = PerformanceTask.Create(7, 1, "Tarea sintética");
        Assert.Throws<ArgumentOutOfRangeException>(() => task.Rate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => task.Rate(6));
        task.Rate(3);
        Assert.Equal(3, task.Quality);
    }

    [Fact]
    public void Competency_rango_must_be_within_1_to_5()
    {
        PerformanceCompetency competency = PerformanceCompetency.Create(7, 1, "Liderazgo sintético", 100);
        Assert.Throws<ArgumentOutOfRangeException>(() => competency.Rate(6));
        competency.Rate(4);
        Assert.Equal(4, competency.Rango);
    }

    [Fact]
    public void Objective_weight_bounds_are_enforced()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PerformanceObjective.Create(7, 1, "Objetivo", 201));
        Assert.Throws<ArgumentOutOfRangeException>(() => PerformanceObjective.Create(7, 1, "Objetivo", -1));
    }
}