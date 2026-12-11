using Bplaboral.Domain.Benefits;

namespace Bplaboral.UnitTests.Benefits;

/// <summary>BEN-7/BEN-8 domain invariants for the staged import models.</summary>
public sealed class BenefitsImportModelsTests
{
    [Fact]
    public void Quarantine_record_requires_positive_row_number()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BenefitsQuarantineRecord.Create(0, "r1", BenefitsQuarantineReason.MissingPeriod, "row"));
    }

    [Fact]
    public void Quarantine_record_truncates_raw_payload()
    {
        string payload = new('x', BenefitsQuarantineRecord.MaxRawPayloadLength + 10);
        BenefitsQuarantineRecord record = BenefitsQuarantineRecord.Create(
            1, "r1", BenefitsQuarantineReason.MissingPeriod, payload);
        Assert.Equal(BenefitsQuarantineRecord.MaxRawPayloadLength, record.RawPayload.Length);
    }

    [Fact]
    public void Archive_row_requires_row_id()
    {
        Assert.Throws<ArgumentException>(
            () => LegacyBenefitArchiveRow.Create(1, " ", "42", "P1", "Nombre", "100", "2", "12", "500", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Archive_row_preserves_raw_strings_without_coercion()
    {
        LegacyBenefitArchiveRow row = LegacyBenefitArchiveRow.Create(
            1, "r-1", "42", "P-1", "Beneficio antiguo", "1.234,56", "2", "12", "500", DateTimeOffset.UtcNow);
        Assert.Equal("1.234", row.RawAmount[..5]);
        Assert.Equal("2", row.RawHeadcount);
        Assert.Equal("12", row.RawFrequency);
    }

    [Fact]
    public void Staging_row_attaches_to_batch()
    {
        BenefitsImportStagingRow row = BenefitsImportStagingRow.Create(
            1, "r-1", 42, "P-1", "Periodo", "Beneficio", 100m, 2, 12, 1, 500m);
        row.AttachToBatch(9);
        Assert.Equal(42, row.TenantId);
        Assert.Equal(12, row.Frequency);
    }
}