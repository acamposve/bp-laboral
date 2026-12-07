using Bplaboral.Domain.Valuation;

namespace Bplaboral.UnitTests.Valuation;

public sealed class GradeDerivationServiceTests
{
    private static readonly GradeScale Administrative = new(
        ValuationCategory.Administrative,
        [
            new GradeBand("I", 230, 615),
            new GradeBand("II", 616, 1000)
        ]);

    private static readonly GradeScale Workshop = new(
        ValuationCategory.Workshop,
        [
            new GradeBand("I", 290, 523),
            new GradeBand("II", 527, 763),
            new GradeBand("III", 764, 1000)
        ]);

    [Theory]
    [InlineData(230, "I")]
    [InlineData(615, "I")]
    [InlineData(616, "II")]
    [InlineData(1000, "II")]
    public void Administrative_Boundaries_AreInclusive(int score, string expected)
    {
        GradeDerivationResult result = GradeDerivationService.Derive(score, ValuationCategory.Administrative, Administrative);

        Assert.Equal(GradeDerivationStatus.Derived, result.Status);
        Assert.Equal(expected, result.Grade);
        Assert.Equal(GradeProvenance.DerivedFromCanonicalScore, result.Provenance);
    }

    [Theory]
    [InlineData(524)]
    [InlineData(525)]
    [InlineData(526)]
    public void Workshop_ScaleGap_IsExplicit(int score)
    {
        GradeDerivationResult result = GradeDerivationService.Derive(score, ValuationCategory.Workshop, Workshop);

        Assert.Equal(GradeDerivationStatus.ScaleGap, result.Status);
        Assert.Null(result.Grade);
        Assert.Equal(GradeProvenance.None, result.Provenance);
    }

    [Fact]
    public void Administrative_ScaleGap_At679_IsExplicit()
    {
        var scale = new GradeScale(
            ValuationCategory.Administrative,
            [new GradeBand("VII", 616, 678), new GradeBand("VIII", 680, 743)]);

        GradeDerivationResult result = GradeDerivationService.Derive(679, ValuationCategory.Administrative, scale);

        Assert.Equal(GradeDerivationStatus.ScaleGap, result.Status);
        Assert.Null(result.Grade);
    }

    [Fact]
    public void OverlappingBands_AreAmbiguous_NotOrderedByRow()
    {
        var scale = new GradeScale(
            ValuationCategory.Administrative,
            [new GradeBand("III", 333, 389), new GradeBand("IV", 384, 435)]);

        GradeDerivationResult result = GradeDerivationService.Derive(385, ValuationCategory.Administrative, scale);

        Assert.Equal(GradeDerivationStatus.AmbiguousGrade, result.Status);
        Assert.Null(result.Grade);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(229)]
    [InlineData(1001)]
    public void NullOrOutOfRangeScore_HasNoGrade(int? score)
    {
        GradeDerivationResult result = GradeDerivationService.Derive(score, ValuationCategory.Administrative, Administrative);

        Assert.Equal(GradeDerivationStatus.NoGrade, result.Status);
        Assert.Null(result.Grade);
    }

    [Fact]
    public void MissingScale_IsExplicit()
    {
        GradeDerivationResult result = GradeDerivationService.Derive(500, ValuationCategory.Administrative, null);

        Assert.Equal(GradeDerivationStatus.ScaleMissing, result.Status);
    }

    [Fact]
    public void CategoryMismatch_IsInvalid_NotFallback()
    {
        GradeDerivationResult result = GradeDerivationService.Derive(500, ValuationCategory.Workshop, Administrative);

        Assert.Equal(GradeDerivationStatus.InvalidCategory, result.Status);
    }

    [Fact]
    public void DirectScore_UsesDirectProvenance_WithoutFactorBreakdown()
    {
        GradeDerivationResult result = GradeDerivationService.Derive(
            500,
            ValuationCategory.Administrative,
            Administrative,
            GradeScoreSource.DirectScore);

        Assert.Equal(GradeDerivationStatus.Derived, result.Status);
        Assert.Equal("I", result.Grade);
        Assert.Equal(GradeProvenance.DerivedFromDirectScore, result.Provenance);
    }

    [Fact]
    public void Incomplete_IsNotCalculable_AndNeverDefaultsToZero()
    {
        GradeDerivationResult result = GradeDerivationService.Derive(
            0,
            ValuationCategory.Administrative,
            Administrative,
            GradeScoreSource.Incomplete);

        Assert.Equal(GradeDerivationStatus.NotCalculable, result.Status);
        Assert.Null(result.Grade);
        Assert.Equal(GradeProvenance.None, result.Provenance);
    }
}