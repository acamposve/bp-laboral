namespace Bplaboral.Domain.Valuation;

/// <summary>
/// Pure grade derivation approved by D-03-GRADE-DERIVATION-001. It deliberately does not
/// repair scale gaps/overlaps, choose a winner by row order, or derive from incomplete data.
/// </summary>
public static class GradeDerivationService
{
    public const int MinimumScore = 0;
    public const int MaximumScore = 1000;

    public static GradeDerivationResult Derive(
        int? score,
        ValuationCategory category,
        GradeScale? scale,
        GradeScoreSource source = GradeScoreSource.CanonicalScore)
    {
        if (!Enum.IsDefined(category))
        {
            return Result(GradeDerivationStatus.InvalidCategory);
        }

        if (source == GradeScoreSource.Incomplete)
        {
            return Result(GradeDerivationStatus.NotCalculable);
        }

        if (score is null || score < MinimumScore || score > MaximumScore)
        {
            return Result(GradeDerivationStatus.NoGrade);
        }

        if (scale is null || scale.Bands.Count == 0)
        {
            return Result(GradeDerivationStatus.ScaleMissing);
        }

        if (scale.Category != category)
        {
            return Result(GradeDerivationStatus.InvalidCategory);
        }

        var matches = scale.Bands
            .Where(band => band.Minimum <= score && band.Maximum >= score)
            .ToList();

        if (matches.Count > 1)
        {
            return Result(GradeDerivationStatus.AmbiguousGrade);
        }

        if (matches.Count == 1)
        {
            GradeProvenance provenance = source == GradeScoreSource.DirectScore
                ? GradeProvenance.DerivedFromDirectScore
                : GradeProvenance.DerivedFromCanonicalScore;
            return new GradeDerivationResult(
                GradeDerivationStatus.Derived,
                matches[0].Grade,
                provenance);
        }

        int overallMinimum = scale.Bands.Min(band => band.Minimum);
        int overallMaximum = scale.Bands.Max(band => band.Maximum);
        GradeDerivationStatus status = score >= overallMinimum && score <= overallMaximum
            ? GradeDerivationStatus.ScaleGap
            : GradeDerivationStatus.NoGrade;
        return Result(status);
    }

    private static GradeDerivationResult Result(GradeDerivationStatus status)
    {
        return new GradeDerivationResult(status, null, GradeProvenance.None);
    }
}