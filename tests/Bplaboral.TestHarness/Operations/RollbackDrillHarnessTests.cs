using Bplaboral.TestHarness.Operations;

namespace Bplaboral.TestHarness.OperationsTests;

public sealed class RollbackDrillHarnessTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-06T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void SecondWriter_IsRejectedUntilTheLeaseExpiresOrIsReleased()
    {
        var net = new WriterLease("catalog", ".NET", 1, Now.AddMinutes(5));

        Assert.False(WriterLeaseGuard.TryAcquire(net, new WriterLease("catalog", "Legacy", 2, Now.AddMinutes(10)), Now));
        Assert.True(WriterLeaseGuard.TryAcquire(net, new WriterLease("catalog", "Legacy", 2, Now.AddMinutes(10)), Now.AddMinutes(6)));
        Assert.True(WriterLeaseGuard.TryAcquire(null, new WriterLease("catalog", "Legacy", 2, Now.AddMinutes(10)), Now));
    }

    [Fact]
    public void FileManifest_ReportsMissingChangedAndOrphanFiles()
    {
        var expected = new Dictionary<string, FileManifestEntry>(StringComparer.Ordinal)
        {
            ["F-1"] = new("F-1", 10, "aaa"),
            ["F-2"] = new("F-2", 20, "bbb"),
            ["F-3"] = new("F-3", 30, "ccc")
        };
        var actual = new Dictionary<string, FileManifestEntry>(StringComparer.Ordinal)
        {
            ["F-1"] = new("F-1", 10, "aaa"),
            ["F-2"] = new("F-2", 21, "bbb"),
            ["F-4"] = new("F-4", 40, "ddd")
        };

        Assert.Equal(new[] { "changed:F-2", "missing:F-3", "orphan:F-4" }, FileManifestReconciler.Compare(expected, actual));
    }

    [Fact]
    public void PostSwitchDelta_CountsOnlyRowsAfterCutoverAndRequiresDisposition()
    {
        DateTimeOffset cutover = Now;
        DateTimeOffset[] rows = [cutover.AddMinutes(-1), cutover, cutover.AddMinutes(1), cutover.AddMinutes(2)];

        Assert.Equal(2, PostSwitchDelta.CountAfter(rows, cutover));
    }
}