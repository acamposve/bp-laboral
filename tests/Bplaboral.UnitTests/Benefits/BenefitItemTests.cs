using Bplaboral.Domain.Benefits;

namespace Bplaboral.UnitTests.Benefits;

public sealed class BenefitItemTests
{
    [Fact]
    public void Total_and_difference_are_derived_from_amount_headcount_frequency()
    {
        BenefitItem item = BenefitItem.Create(10, 20, "Seguro", 100m, 3, BenefitFrequency.Quarterly, BenefitKind.Fixed, 2_000m, DateTimeOffset.UtcNow);

        Assert.Equal(1_200m, item.Total);
        Assert.Equal(800m, item.Difference);
    }

    [Fact]
    public void Frequency_set_is_closed_and_headcount_is_explicit()
    {
        Assert.Equal([1, 2, 3, 4, 6, 12, 24, 365], Enum.GetValues<BenefitFrequency>().Select(value => (int)value));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(10, 20, "Bono", 100m, 0, BenefitFrequency.Annual, BenefitKind.Occasional, 100m, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(10, 20, "Bono", 100m, 1, (BenefitFrequency)5, BenefitKind.Occasional, 100m, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Negative_money_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(10, 20, "Bono", -1m, 1, BenefitFrequency.Annual, BenefitKind.Occasional, 0m, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(10, 20, "Bono", 1m, 1, BenefitFrequency.Annual, BenefitKind.Occasional, -1m, DateTimeOffset.UtcNow));
    }
}