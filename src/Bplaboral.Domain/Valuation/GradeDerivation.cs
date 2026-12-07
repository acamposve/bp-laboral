namespace Bplaboral.Domain.Valuation;

/// <summary>Explicit lookup outcomes approved by D-03-GRADE-DERIVATION-001.</summary>
public enum GradeDerivationStatus
{
    Derived,
    NoGrade,
    ScaleGap,
    AmbiguousGrade,
    ScaleMissing,
    InvalidCategory,
    NotCalculable
}

/// <summary>Where the score used for a derived grade came from.</summary>
public enum GradeScoreSource
{
    CanonicalScore,
    DirectScore,
    Incomplete
}

/// <summary>Provenance of a grade; never presented as a factor-derived grade for direct scores.</summary>
public enum GradeProvenance
{
    None,
    DerivedFromCanonicalScore,
    DerivedFromDirectScore
}

/// <summary>One inclusive grade band from the company/category scale.</summary>
public sealed record GradeBand(string Grade, int Minimum, int Maximum);

/// <summary>Company/category scale supplied by the caller; the Domain does not load it.</summary>
public sealed record GradeScale(ValuationCategory Category, IReadOnlyList<GradeBand> Bands);

/// <summary>Result of the pure grade lookup.</summary>
public sealed record GradeDerivationResult(
    GradeDerivationStatus Status,
    string? Grade,
    GradeProvenance Provenance)
{
    public bool IsDerived => this.Status == GradeDerivationStatus.Derived;
}