using Bplaboral.Domain.Etl;

namespace Bplaboral.UnitTests.Etl;

/// <summary>
/// T1-15 domain rules: batch lifecycle invariants and quarantine record traceability.
/// No database required; synthetic data only.
/// </summary>
public sealed class LegacyImportDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Batch_start_rejects_invalid_source_table()
    {
        Assert.Throws<ArgumentException>(() => LegacyImportBatch.Start(" ", "a", Now));
        Assert.Throws<ArgumentException>(() => LegacyImportBatch.Start(new string('x', 101), "a", Now));
    }

    [Fact]
    public void Batch_start_rejects_malformed_checksum()
    {
        Assert.Throws<ArgumentException>(() => LegacyImportBatch.Start("departamentos", "not-hex", Now));
        Assert.Throws<ArgumentException>(() => LegacyImportBatch.Start("departamentos", new string('a', 63), Now));
        Assert.Throws<ArgumentException>(() => LegacyImportBatch.Start("departamentos", new string('g', 64), Now));
    }

    [Fact]
    public void Batch_complete_requires_counts_to_add_up()
    {
        LegacyImportBatch batch = LegacyImportBatch.Start("departamentos", Sha256(), Now);

        Assert.Throws<ArgumentException>(() => batch.Complete(10, 7, 2, Now));
        Assert.Throws<ArgumentException>(() => batch.Complete(10, -1, 11, Now));
        Assert.Equal(LegacyImportBatchStatus.Pending, batch.Status);
    }

    [Fact]
    public void Batch_lifecycle_transitions_are_explicit()
    {
        LegacyImportBatch batch = LegacyImportBatch.Start("departamentos", Sha256(), Now);
        Assert.Equal(LegacyImportBatchStatus.Pending, batch.Status);
        Assert.Null(batch.CompletedAtUtc);

        batch.Complete(3, 2, 1, Now);
        Assert.Equal(LegacyImportBatchStatus.Completed, batch.Status);
        Assert.Equal(Now, batch.CompletedAtUtc);
        Assert.Equal(3, batch.InputRows);
        Assert.Equal(2, batch.AcceptedRows);
        Assert.Equal(1, batch.QuarantinedRows);
    }

    [Fact]
    public void Quarantine_record_truncates_oversized_payloads()
    {
        string oversized = new('x', LegacyQuarantineRecord.MaxRawPayloadLength + 500);
        LegacyQuarantineRecord record = LegacyQuarantineRecord.Create(1, "ROW-1", LegacyQuarantineReason.ZeroDate, oversized, Now);

        Assert.Equal(LegacyQuarantineRecord.MaxRawPayloadLength, record.RawPayload.Length);
        Assert.Equal("ROW-1", record.RowId);
    }

    [Fact]
    public void Quarantine_record_requires_payload_for_traceability()
    {
        Assert.Throws<ArgumentException>(() => LegacyQuarantineRecord.Create(1, "ROW-1", LegacyQuarantineReason.ZeroDate, " ", Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => LegacyQuarantineRecord.Create(0, "ROW-1", LegacyQuarantineReason.ZeroDate, "row", Now));
    }

    [Fact]
    public void Staging_row_rejects_out_of_range_values()
    {
        Assert.Throws<ArgumentException>(() => LegacyImportStagingRow.Create(" ", 10, "REF", new DateOnly(2026, 1, 15), 1m, 1, "Etiqueta"));
        Assert.Throws<ArgumentOutOfRangeException>(() => LegacyImportStagingRow.Create("R", 0, "REF", new DateOnly(2026, 1, 15), 1, 1, "Etiqueta"));
        Assert.Throws<ArgumentException>(() => LegacyImportStagingRow.Create("R", 10, " ", new DateOnly(2026, 1, 15), 1, 1, "Etiqueta"));
        Assert.Throws<ArgumentException>(() => LegacyImportStagingRow.Create("R", 10, "REF", new DateOnly(2026, 1, 15), 1, 1, new string('x', 201)));
    }

    private static string Sha256() => new('a', 64);
}