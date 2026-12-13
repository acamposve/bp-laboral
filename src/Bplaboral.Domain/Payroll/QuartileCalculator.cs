namespace Bplaboral.Domain.Payroll;

/// <summary>Stable codes of the four approved quartile buckets (G-05 B, RES-1 B).</summary>
public static class QuartileCodes
{
    public const string First = "quartile_1";
    public const string Second = "quartile_2";
    public const string Third = "quartile_3";
    public const string Fourth = "quartile_4";
}

/// <summary>Explicit null reasons when a population cannot be classified.</summary>
public static class QuartileNullReasons
{
    public const string NoJobs = "no_jobs";
    public const string ZeroMaximum = "zero_maximum";
}

/// <summary>One job-level row: only the annual package is needed, never a worker identity.</summary>
public sealed record QuartileInput(long JobRoleId, decimal AnnualPackage);

/// <summary>Classification of one job; <see cref="BucketOrdinal"/> is null when no bucket applies.</summary>
public sealed record QuartileRow(
    long JobRoleId,
    decimal AnnualPackage,
    int? BucketOrdinal,
    decimal? PercentOfMax,
    string? NullReason);

/// <summary>Number of classified jobs in one quartile bucket.</summary>
public sealed record QuartileCount(int BucketOrdinal, int Count);

/// <summary>Pure result of one quartile calculation over the caller-scoped population.</summary>
public sealed record QuartileCalculation(
    decimal? MaxAnnualPackage,
    int JobCount,
    int ClassifiedCount,
    string? NullReason,
    IReadOnlyList<QuartileRow> Rows,
    IReadOnlyList<QuartileCount> Counts);

/// <summary>
/// T3-11 pure quartiles. G-05 keeps the legacy fraction-of-maximum buckets but labels them
/// "cuartil" and never "percentil". RES-2 makes the edges uniformly half-open: a row belongs to
/// the first bucket whose lower edge it reaches, so the four buckets are
/// <c>[0 %, 25 %)</c>, <c>[25 %, 50 %)</c>, <c>[50 %, 75 %)</c> and <c>[75 %, 100 %]</c>; the
/// maximum of the scope is the only value in the closed top edge. The maximum is supplied by the
/// caller's scoped population, so no maximum leaks from another tenant or department. No ambient
/// clock, currency conversion or rounding of the bucket edges is performed: edges are compared
/// against exact decimal fractions of the maximum, and only the displayed percentage is rounded
/// half-up to two decimals.
/// </summary>
public static class QuartileCalculator
{
    public const int PercentDecimals = 2;

    public static QuartileCalculation Calculate(IReadOnlyList<QuartileInput> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        foreach (QuartileInput row in rows)
        {
            if (row.AnnualPackage < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rows),
                    "The annual package cannot be negative.");
            }
        }

        if (rows.Count == 0)
        {
            return new QuartileCalculation(
                null,
                0,
                0,
                QuartileNullReasons.NoJobs,
                [],
                ZeroCounts());
        }

        decimal max = rows.Max(row => row.AnnualPackage);
        if (max == 0m)
        {
            // Zero maximum: every fraction is undefined. Classifying all-zero data as the top
            // bucket would invent a distribution, so no row is classified and the reason is
            // explicit instead of a division by zero (the legacy defect).
            return new QuartileCalculation(
                0m,
                rows.Count,
                0,
                QuartileNullReasons.ZeroMaximum,
                rows.Select(row => new QuartileRow(
                    row.JobRoleId,
                    row.AnnualPackage,
                    null,
                    null,
                    QuartileNullReasons.ZeroMaximum)).ToArray(),
                ZeroCounts());
        }

        decimal firstEdge = 0.25m * max;
        decimal secondEdge = 0.50m * max;
        decimal thirdEdge = 0.75m * max;

        var classified = new List<QuartileRow>(rows.Count);
        var counts = new int[4];
        foreach (QuartileInput row in rows)
        {
            int ordinal = row.AnnualPackage >= thirdEdge ? 4
                : row.AnnualPackage >= secondEdge ? 3
                : row.AnnualPackage >= firstEdge ? 2
                : 1;
            counts[ordinal - 1]++;
            classified.Add(new QuartileRow(
                row.JobRoleId,
                row.AnnualPackage,
                ordinal,
                Round((row.AnnualPackage / max) * 100m, PercentDecimals),
                null));
        }

        return new QuartileCalculation(
            max,
            rows.Count,
            classified.Count,
            null,
            classified,
            counts.Select((count, index) => new QuartileCount(index + 1, count)).ToArray());
    }

    /// <summary>Half-up rounding, away from zero on exact halves (NOM-2 convention).</summary>
    public static decimal Round(decimal value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);

    private static QuartileCount[] ZeroCounts() =>
        [new(1, 0), new(2, 0), new(3, 0), new(4, 0)];
}