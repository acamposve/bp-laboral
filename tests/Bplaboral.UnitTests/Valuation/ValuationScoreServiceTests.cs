using Bplaboral.Domain.Valuation;

namespace Bplaboral.UnitTests.Valuation;

public sealed class ValuationScoreServiceTests
{
    [Fact]
    public void Administrative_UsesFourteenFactorsAndUnweightedSum()
    {
        IReadOnlyDictionary<string, int?> factors = AllFactors(ValuationCategory.Administrative, 1);

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.True(result.IsValid);
        Assert.Equal(14, result.Score);
        Assert.Equal(14, ValuationFactorCatalog.For(ValuationCategory.Administrative).Count);
        Assert.Equal(14, ValuationFactorCatalog.For(ValuationCategory.Administrative).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Workshop_UsesTwelveFactorsWithoutSupervisionAndFinanciera()
    {
        IReadOnlyList<string> factors = ValuationFactorCatalog.For(ValuationCategory.Workshop);

        Assert.Equal(12, factors.Count);
        Assert.DoesNotContain("supervision", factors);
        Assert.DoesNotContain("financiera", factors);
        ValuationScoreResult result = ValuationScoreService.Calculate(
            ValuationCategory.Workshop,
            AllFactors(ValuationCategory.Workshop, 0));
        Assert.True(result.IsValid);
        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void NullAndMissingFactors_AreInvalidNotSilentlyZero()
    {
        var factors = new Dictionary<string, int?>(AllFactors(ValuationCategory.Administrative, 1), StringComparer.Ordinal);
        factors["educacion"] = null;
        factors.Remove("experiencia");

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.NullFactor && error.Factor == "educacion");
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.MissingFactor && error.Factor == "experiencia");
    }

    [Fact]
    public void NegativeAndUnknownFactors_AreRejected()
    {
        var factors = new Dictionary<string, int?>(AllFactors(ValuationCategory.Workshop, 0), StringComparer.Ordinal);
        factors["educacion"] = -1;
        factors["acreditacion"] = 1;

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Workshop, factors);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.NegativeFactor && error.Factor == "educacion");
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.UnknownFactor && error.Factor == "acreditacion");
    }

    [Fact]
    public void FactorAboveOneThousand_IsRejectedWithoutTruncation()
    {
        var factors = new Dictionary<string, int?>(AllFactors(ValuationCategory.Administrative, 1), StringComparer.Ordinal);
        factors["educacion"] = 1001;

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.FactorOutOfRange && error.Factor == "educacion");
    }

    [Fact]
    public void TotalAboveOneThousand_IsRejectedWithoutTruncation()
    {
        var factors = new Dictionary<string, int?>(AllFactors(ValuationCategory.Administrative, 0), StringComparer.Ordinal);
        factors["educacion"] = 1000;
        factors["experiencia"] = 1;

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.TotalExceedsMaximum);
    }

    [Fact]
    public void DecimalInput_IsRejected()
    {
        var factors = new Dictionary<string, string?>(AllFactorsAsStrings(ValuationCategory.Administrative, "1"), StringComparer.Ordinal);
        factors["educacion"] = "1.5";

        ValuationScoreResult result = ValuationScoreService.CalculateFromStrings(ValuationCategory.Administrative, factors);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == ValuationErrorCode.InvalidNumber && error.Factor == "educacion");
    }

    [Fact]
    public void OneThousand_IsAcceptedWhileMaximumPolicyRemainsUnapproved()
    {
        var factors = new Dictionary<string, int?>(AllFactors(ValuationCategory.Administrative, 0), StringComparer.Ordinal);
        factors["educacion"] = 1000;

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.True(result.IsValid);
        Assert.Equal(1000, result.Score);
    }

    private static Dictionary<string, int?> AllFactors(ValuationCategory category, int value)
    {
        return ValuationFactorCatalog.For(category)
            .ToDictionary(factor => factor, _ => (int?)value, StringComparer.Ordinal);
    }

    private static Dictionary<string, string?> AllFactorsAsStrings(ValuationCategory category, string value)
    {
        return ValuationFactorCatalog.For(category)
            .ToDictionary(factor => factor, _ => (string?)value, StringComparer.Ordinal);
    }
}