using Bplaboral.Domain.Performance;

namespace Bplaboral.UnitTests.Performance;

public sealed class PerformanceRevisionTests
{
    [Fact]
    public void Create_validates_inputs()
    {
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(0, 1, 1, 100m, 100m, 3, 100m, Now()));
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(10, 0, 1, 100m, 100m, 3, 100m, Now()));
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(10, 1, 0, 100m, 100m, 3, 100m, Now()));
        Assert.Throws<ArgumentOutOfRangeException>(() => PerformanceRevision.Create(10, 1, 1, 1001m, 100m, 3, 100m, Now()));
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(10, 1, 1, 100m, 1001m, 3, 100m, Now()));
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(10, 1, 1, 100m, 100m, 3, -1m, Now()));
        Assert.Throws<ArgumentException>(() => PerformanceRevision.Create(10, 1, 1, 100m, 100m, 3, 100m, Now(), new string('x', 501)));
    }

    [Fact]
    public void Create_derives_category_from_objective_score_des4()
    {
        PerformanceRevision revision = PerformanceRevision.Create(10, 1, 1, 850m, 900m, 3, 1500m, Now());
        Assert.Equal((int)PerformanceCategory.Excellent, revision.Category);

        PerformanceRevision good = PerformanceRevision.Create(10, 1, 1, 650m, 100m, 3, 1500m, Now());
        Assert.Equal((int)PerformanceCategory.Good, good.Category);
    }

    [Fact]
    public void Create_trims_and_normalizes_comment()
    {
        PerformanceRevision revision = PerformanceRevision.Create(10, 1, 1, 100m, 100m, 3, 100m, Now(), "  cierre 2026  ");
        Assert.Equal("cierre 2026", revision.Comment);

        PerformanceRevision blank = PerformanceRevision.Create(10, 1, 1, 100m, 100m, 3, 100m, Now(), "   ");
        Assert.Null(blank.Comment);
    }

    private static DateTimeOffset Now() => new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
}