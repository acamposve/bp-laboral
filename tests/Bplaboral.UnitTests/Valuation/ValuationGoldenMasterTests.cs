using Bplaboral.Domain.Valuation;

namespace Bplaboral.UnitTests.Valuation;

/// <summary>
/// T2-14 golden-master cases: structured score/grade boundaries, direct provenance and explicit
/// gap/above-max states. No pixel comparison and no PII.
/// </summary>
public sealed class ValuationGoldenMasterTests
{
    private static GradeScale Scale(ValuationCategory category) =>
        new(category,
        [
            new GradeBand("1", 0, 229),
            new GradeBand("2", 230, 600),
            new GradeBand("3", 601, 1000),
        ]);

    [Theory]
    [InlineData(0, "1", GradeDerivationStatus.Derived)]
    [InlineData(229, "1", GradeDerivationStatus.Derived)]
    [InlineData(230, "2", GradeDerivationStatus.Derived)]
    [InlineData(600, "2", GradeDerivationStatus.Derived)]
    [InlineData(601, "3", GradeDerivationStatus.Derived)]
    [InlineData(1000, "3", GradeDerivationStatus.Derived)]
    [InlineData(1001, null, GradeDerivationStatus.NoGrade)]
    public void Grade_boundaries_are_inclusive_and_above_max_is_explicit(
        int score,
        string? grade,
        GradeDerivationStatus status)
    {
        GradeDerivationResult result = GradeDerivationService.Derive(
            score,
            ValuationCategory.Administrative,
            Scale(ValuationCategory.Administrative));

        Assert.Equal(status, result.Status);
        Assert.Equal(grade, result.Grade);
    }

    [Fact]
    public void Scale_gap_is_explicit_and_never_filled_by_guess()
    {
        var gapped = new GradeScale(ValuationCategory.Workshop,
        [
            new GradeBand("1", 0, 100),
            new GradeBand("3", 201, 300),
        ]);

        GradeDerivationResult result = GradeDerivationService.Derive(150, ValuationCategory.Workshop, gapped);

        Assert.Equal(GradeDerivationStatus.ScaleGap, result.Status);
        Assert.Null(result.Grade);
    }

    [Fact]
    public void Direct_score_keeps_direct_provenance_and_missing_detail_is_not_calculable()
    {
        GradeDerivationResult direct = GradeDerivationService.Derive(
            500,
            ValuationCategory.Administrative,
            Scale(ValuationCategory.Administrative),
            GradeScoreSource.DirectScore);
        GradeDerivationResult incomplete = GradeDerivationService.Derive(
            500,
            ValuationCategory.Administrative,
            Scale(ValuationCategory.Administrative),
            GradeScoreSource.Incomplete);

        Assert.Equal(GradeProvenance.DerivedFromDirectScore, direct.Provenance);
        Assert.Equal(GradeDerivationStatus.Derived, direct.Status);
        Assert.Equal(GradeDerivationStatus.NotCalculable, incomplete.Status);
    }

    [Fact]
    public void Detailed_factor_sum_matches_approved_14_factor_arithmetic()
    {
        Dictionary<string, int?> factors = ValuationFactorCatalog.For(ValuationCategory.Administrative)
            .Select((name, index) => (name, value: (int?)(index + 1)))
            .ToDictionary(pair => pair.name, pair => pair.value, StringComparer.Ordinal);

        ValuationScoreResult result = ValuationScoreService.Calculate(ValuationCategory.Administrative, factors);

        Assert.True(result.IsValid);
        Assert.Equal(105, result.Score);
    }
}