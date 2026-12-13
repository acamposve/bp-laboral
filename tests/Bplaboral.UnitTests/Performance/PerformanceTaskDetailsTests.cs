using Bplaboral.Domain.Performance;

namespace Bplaboral.UnitTests.Performance;

/// <summary>H-04 domain rules for the legacy task fields and the three dated reviews. Synthetic data only.</summary>
public sealed class PerformanceTaskDetailsTests
{
    [Fact]
    public void Task_preserves_dates_logro_opinions_and_plan()
    {
        PerformanceTask task = PerformanceTask.Create(
            10,
            1,
            "Tarea sintética",
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 20));

        task.UpdateDetails(
            "Tarea sintética editada",
            new DateOnly(2026, 1, 6),
            new DateOnly(2026, 1, 21),
            100,
            "  Opinión del evaluado  ",
            "Opinión del supervisor",
            "Plan de mejora");

        Assert.Equal("Tarea sintética editada", task.Description);
        Assert.Equal(new DateOnly(2026, 1, 6), task.StartDate);
        Assert.Equal(new DateOnly(2026, 1, 21), task.DueDate);
        Assert.Equal(100, task.AchievedPercent);
        Assert.Equal("Opinión del evaluado", task.EvaluatedOpinion);
        Assert.Equal("Opinión del supervisor", task.SupervisorOpinion);
        Assert.Equal("Plan de mejora", task.ImprovementPlan);

        // Blank text is stored as null, never as whitespace.
        task.UpdateDetails("Tarea sintética", null, null, 0, "   ", "", null);
        Assert.Equal(0, task.AchievedPercent);
        Assert.Null(task.EvaluatedOpinion);
        Assert.Null(task.SupervisorOpinion);
        Assert.Null(task.ImprovementPlan);
    }

    [Fact]
    public void Task_rejects_invalid_logro_or_reversed_dates()
    {
        PerformanceTask task = PerformanceTask.Create(10, 1, "Tarea");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => task.UpdateDetails("Tarea", null, null, 101, null, null, null));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => task.UpdateDetails("Tarea", null, null, -1, null, null, null));
        Assert.Throws<ArgumentException>(
            () => task.UpdateDetails(
                "Tarea", new DateOnly(2026, 2, 10), new DateOnly(2026, 2, 1), null, null, null, null));
        Assert.Throws<ArgumentException>(
            () => task.UpdateDetails("Tarea", null, null, null, new string('x', 256), null, null));
    }

    [Fact]
    public void Task_revision_accepts_only_sequences_one_to_three()
    {
        PerformanceTaskRevision revision = PerformanceTaskRevision.Create(
            10, 1, 2, new DateOnly(2026, 1, 15), "  Revisión 2  ", DateTimeOffset.UnixEpoch);

        Assert.Equal(2, revision.Sequence);
        Assert.Equal("Revisión 2", revision.Comment);
        Assert.False(revision.IsEmpty);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceTaskRevision.Create(10, 1, 0, null, null, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceTaskRevision.Create(10, 1, 4, null, null, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentException>(
            () => PerformanceTaskRevision.Create(10, 1, 1, null, new string('x', 256), DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Empty_task_revision_is_detected_after_whitespace_normalization()
    {
        PerformanceTaskRevision revision = PerformanceTaskRevision.Create(
            10, 1, 1, null, "   ", DateTimeOffset.UnixEpoch);

        Assert.True(revision.IsEmpty);
    }
}