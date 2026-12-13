using Bplaboral.Domain.Payroll;

namespace Bplaboral.Application.Payroll;

/// <summary>
/// Approved T3-11/G-05 bucket definition. The label is always "Cuartil" and never a statistical
/// position measure; the range text carries the fraction-of-maximum meaning.
/// </summary>
public sealed record QuartileBucketDefinition(
    string Code,
    int Ordinal,
    string Label,
    string RangeLabel);

/// <summary>One bucket aggregate; percentages are invariant text ready for the API.</summary>
public sealed record QuartileBucketView(
    string Code,
    string Label,
    string RangeLabel,
    int Ordinal,
    int Count,
    string? PercentageOfJobs);

/// <summary>One job-level row; money and percentages are invariant text and no worker identity is present.</summary>
public sealed record QuartileJobView(
    long JobRoleId,
    string JobName,
    string DepartmentName,
    string AnnualPackage,
    string? PercentOfMax,
    string? BucketCode,
    string? BucketLabel,
    string? NullReason);

/// <summary>Tenant and optional department-scoped quartile read model for one payroll period.</summary>
public sealed record QuartileView(
    long PeriodId,
    string PeriodName,
    string Currency,
    DateOnly AsOfDate,
    long? DepartmentId,
    string? DepartmentName,
    string? MaxAnnualPackage,
    int JobCount,
    int ClassifiedCount,
    string? NullReason,
    string Disclaimer,
    IReadOnlyList<string> Notes,
    IReadOnlyList<QuartileBucketView> Buckets,
    IReadOnlyList<QuartileJobView> Jobs);

public enum QuartileOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    DepartmentNotFound = 2,
    NotAuthenticated = 3,
    ReferenceTenant = 4,
}

public sealed record QuartileResult(QuartileOutcome Outcome, QuartileView? View = null);

public static class QuartileCatalog
{
    /// <summary>
    /// The wording is deliberate: the values are fractions of the maximum annual package, not a
    /// statistical distribution, so every user-facing string says "cuartil" and the disclaimer
    /// states the limitation without calling it a percentile.
    /// </summary>
    public const string Disclaimer =
        "Los cuartiles son fracciones del paquete anual máximo del alcance consultado; " +
        "no son una medida estadística de posición.";

    public static IReadOnlyList<QuartileBucketDefinition> All { get; } =
    [
        new(QuartileCodes.First, 1, "Cuartil 1", "0 % a menos de 25 % del máximo"),
        new(QuartileCodes.Second, 2, "Cuartil 2", "25 % a menos de 50 % del máximo"),
        new(QuartileCodes.Third, 3, "Cuartil 3", "50 % a menos de 75 % del máximo"),
        new(QuartileCodes.Fourth, 4, "Cuartil 4", "75 % a 100 % del máximo (incluye el máximo)"),
    ];

    public static QuartileBucketDefinition Get(string code) =>
        All.FirstOrDefault(definition => string.Equals(definition.Code, code, StringComparison.Ordinal))
        ?? throw new ArgumentOutOfRangeException(nameof(code), "Unknown quartile code.");
}

/// <summary>
/// T3-11: tenant-scoped read of the approved quartile buckets for one payroll period, optionally
/// narrowed to one department. The maximum is always computed inside the requested scope.
/// </summary>
public interface IQuartileService
{
    Task<QuartileResult> GetAsync(
        long periodId,
        long? departmentId,
        CancellationToken cancellationToken = default);
}