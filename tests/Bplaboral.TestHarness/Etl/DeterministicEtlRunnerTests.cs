using Bplaboral.TestHarness.Etl;

namespace Bplaboral.TestHarness.EtlTests;

public sealed class DeterministicEtlRunnerTests
{
    [Fact]
    public void Replay_IsIndependentOfInputOrderAndRepeatable()
    {
        EtlRow[] rows =
        [
            new("SYNTH-002", "beta", 20.00m, DateTimeOffset.Parse("2026-01-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture)),
            new("SYNTH-001", "alpha", 10.00m, DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture))
        ];

        EtlReplayResult replay = DeterministicEtlRunner.Replay(rows);

        Assert.True(replay.Deterministic);
        Assert.Equal(2, replay.First.Accepted);
        Assert.Equal(replay.First.Checksum, replay.Second.Checksum);
        Assert.Equal(0, replay.First.Quarantined);
    }

    [Fact]
    public void Checksum_ChangesWhenAValueChanges()
    {
        EtlRow row = new("SYNTH-001", "alpha", 10.00m, DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        EtlRow changed = row with { Amount = 10.01m };

        Assert.NotEqual(
            DeterministicEtlRunner.Run([row]).Checksum,
            DeterministicEtlRunner.Run([changed]).Checksum);
    }

    [Fact]
    public void InvalidRows_AreQuarantinedWithStableReasons()
    {
        EtlRow[] rows =
        [
            new(null, "missing", 1m, DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture)),
            new("SYNTH-DUP", "first", 1m, DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture)),
            new("SYNTH-DUP", "second", 2m, DateTimeOffset.Parse("2026-01-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture)),
            new("SYNTH-ZERO", "zero-date", 3m, DateTimeOffset.MinValue)
        ];

        EtlRunResult result = DeterministicEtlRunner.Run(rows);

        Assert.Equal(1, result.Accepted);
        Assert.Equal(3, result.Quarantined);
        Assert.Contains("missing_key", result.QuarantineReasons);
        Assert.Contains("duplicate_key:SYNTH-DUP", result.QuarantineReasons);
        Assert.Contains("zero_date:SYNTH-ZERO", result.QuarantineReasons);
    }
}