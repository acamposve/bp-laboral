using Bplaboral.Domain.Valuation;

namespace Bplaboral.UnitTests.Valuation;

/// <summary>T3-07: the audit row is derived from the previous and new band values, pure domain.</summary>
public sealed class SalaryBandAuditTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Creation_has_no_previous_values_and_is_recorded_as_created()
    {
        SalaryBandAudit audit = SalaryBandAudit.Record(
            10,
            ValuationCategory.Administrative,
            7,
            previous: null,
            1000m,
            0.5m,
            0.9m,
            12_000m,
            0.5m,
            0.9m,
            Now);

        Assert.Equal(SalaryBandAudit.CreatedAction, audit.Action);
        Assert.Null(audit.OldMinimumSalary);
        Assert.Null(audit.OldAnnualProgressionRate);
        Assert.Equal(1000m, audit.NewMinimumSalary);
        Assert.Equal(0.5m, audit.NewGrowthRate);
        Assert.Equal(12_000m, audit.NewAnnualMinimumSalary);
        Assert.Equal(Now, audit.CreatedAt);
    }

    [Fact]
    public void Update_copies_the_previous_values_and_is_recorded_as_updated()
    {
        SalaryBandParameter previous = SalaryBandParameter.Create(
            10,
            ValuationCategory.Workshop,
            1000m,
            0.5m,
            0.9m,
            12_000m,
            0.5m,
            0.9m,
            Now);

        SalaryBandAudit audit = SalaryBandAudit.Record(
            10,
            ValuationCategory.Workshop,
            7,
            previous,
            1500m,
            0.4m,
            0.8m,
            18_000m,
            0.4m,
            0.8m,
            Now);

        Assert.Equal(SalaryBandAudit.UpdatedAction, audit.Action);
        Assert.Equal(1000m, audit.OldMinimumSalary);
        Assert.Equal(0.5m, audit.OldGrowthRate);
        Assert.Equal(0.9m, audit.OldProgressionRate);
        Assert.Equal(12_000m, audit.OldAnnualMinimumSalary);
        Assert.Equal(1500m, audit.NewMinimumSalary);
        Assert.Equal(0.4m, audit.NewGrowthRate);
        Assert.Equal(0.8m, audit.NewProgressionRate);
        Assert.Equal(18_000m, audit.NewAnnualMinimumSalary);
    }

    [Fact]
    public void Invalid_identifiers_or_values_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => SalaryBandAudit.Record(
            0, ValuationCategory.Administrative, 7, null, 1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, Now));
        Assert.Throws<ArgumentException>(() => SalaryBandAudit.Record(
            10, ValuationCategory.Administrative, 0, null, 1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandAudit.Record(
            10, ValuationCategory.Administrative, 7, null, 0m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandAudit.Record(
            10, ValuationCategory.Administrative, 7, null, 1000m, -0.1m, 0.9m, 12_000m, 0.5m, 0.9m, Now));
    }
}