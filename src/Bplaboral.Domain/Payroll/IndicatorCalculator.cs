namespace Bplaboral.Domain.Payroll;

/// <summary>Stable codes of the T3-10 job-level indicator catalog.</summary>
public static class IndicatorCodes
{
    public const string Headcount = "headcount";
    public const string MonthlySalarySum = "monthly_salary_sum";
    public const string MonthlySalaryAverage = "monthly_salary_average";
    public const string MonthlySalaryMin = "monthly_salary_min";
    public const string MonthlySalaryMax = "monthly_salary_max";
    public const string AnnualCostTotal = "annual_cost_total";
    public const string CompaRatioAverage = "compa_ratio_average";
    public const string TenureAverageYears = "tenure_average_years";
}

/// <summary>Stable null-policy reason codes returned with a missing indicator value.</summary>
public static class IndicatorNullReasons
{
    public const string NoJobs = "no_jobs";
    public const string NoComparableRows = "no_comparable_rows";
    public const string NoTenureCaptured = "no_tenure_captured";
}

/// <summary>Inputs of one job-level row; monetary values are local and already two-decimal.</summary>
public sealed record IndicatorInput(
    decimal MonthlySalary,
    decimal AnnualCost,
    decimal? CompaRatio,
    int? TenureYears);

/// <summary>One calculated indicator; <see cref="Value"/> is null when the null policy applies.</summary>
public sealed record IndicatorValue(string Code, decimal? Value, string? NullReason);

/// <summary>
/// T3-10 pure job-level indicators. The definitions are the approved G-05 catalogue: headcount,
/// monthly salary sum/average/min/max, annual cost total, unweighted compa-ratio average and
/// average captured tenure. Money is half-up at 2 decimals, compa-ratio at 4 decimals and tenure
/// at 2 decimals. No ambient clock is read: tenure is the stored whole-year value as of the
/// caller-supplied period end.
/// </summary>
public static class IndicatorCalculator
{
    public const int MoneyDecimals = 2;
    public const int RatioDecimals = 4;
    public const int TenureDecimals = 2;

    public static IReadOnlyList<IndicatorValue> Calculate(IReadOnlyList<IndicatorInput> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        int headcount = rows.Count;
        decimal monthlySum = Round(rows.Sum(row => row.MonthlySalary), MoneyDecimals);
        decimal annualTotal = Round(rows.Sum(row => row.AnnualCost), MoneyDecimals);

        decimal? monthlyAverage = headcount == 0
            ? null
            : Round(monthlySum / headcount, MoneyDecimals);
        decimal? monthlyMin = headcount == 0
            ? null
            : Round(rows.Min(row => row.MonthlySalary), MoneyDecimals);
        decimal? monthlyMax = headcount == 0
            ? null
            : Round(rows.Max(row => row.MonthlySalary), MoneyDecimals);

        decimal[] ratios = rows
            .Where(row => row.CompaRatio is not null)
            .Select(row => row.CompaRatio!.Value)
            .ToArray();
        decimal? compaAverage = ratios.Length == 0
            ? null
            : Round(ratios.Sum() / ratios.Length, RatioDecimals);

        int[] tenureValues = rows
            .Where(row => row.TenureYears is not null)
            .Select(row => row.TenureYears!.Value)
            .ToArray();
        decimal? tenureAverage = tenureValues.Length == 0
            ? null
            : Round(tenureValues.Sum() / (decimal)tenureValues.Length, TenureDecimals);

        return
        [
            new IndicatorValue(IndicatorCodes.Headcount, headcount, null),
            new IndicatorValue(IndicatorCodes.MonthlySalarySum, monthlySum, null),
            new IndicatorValue(
                IndicatorCodes.MonthlySalaryAverage,
                monthlyAverage,
                monthlyAverage is null ? IndicatorNullReasons.NoJobs : null),
            new IndicatorValue(
                IndicatorCodes.MonthlySalaryMin,
                monthlyMin,
                monthlyMin is null ? IndicatorNullReasons.NoJobs : null),
            new IndicatorValue(
                IndicatorCodes.MonthlySalaryMax,
                monthlyMax,
                monthlyMax is null ? IndicatorNullReasons.NoJobs : null),
            new IndicatorValue(IndicatorCodes.AnnualCostTotal, annualTotal, null),
            new IndicatorValue(
                IndicatorCodes.CompaRatioAverage,
                compaAverage,
                compaAverage is null ? IndicatorNullReasons.NoComparableRows : null),
            new IndicatorValue(
                IndicatorCodes.TenureAverageYears,
                tenureAverage,
                tenureAverage is null ? IndicatorNullReasons.NoTenureCaptured : null),
        ];
    }

    /// <summary>Half-up rounding, away from zero on exact halves (NOM-2).</summary>
    public static decimal Round(decimal value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);
}