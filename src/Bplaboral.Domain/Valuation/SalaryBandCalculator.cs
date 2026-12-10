namespace Bplaboral.Domain.Valuation;

/// <summary>
/// BAN-1…BAN-7 pure band calculation. Values stay exact decimals; rounding is a persistence
/// and presentation concern. The grade ordinal includes every scale grade, including empty
/// grades, and the population is supplied by the caller from the whole company category.
/// </summary>
public sealed record SalaryBandRow(
    int GradeOrdinal,
    decimal MonthlyMinimum,
    decimal MonthlyMidpoint,
    decimal MonthlyMaximum,
    decimal AnnualMinimum,
    decimal AnnualMidpoint,
    decimal AnnualMaximum);

public sealed record SalaryBandCalculation(
    int Population,
    IReadOnlyList<SalaryBandRow> Rows);

public static class SalaryBandCalculator
{
    public const decimal AnnualFactor = 12m;

    public static SalaryBandCalculation Calculate(
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        int gradeCount,
        int population)
    {
        return Calculate(
            minimumSalary,
            growthRate,
            progressionRate,
            minimumSalary * AnnualFactor,
            growthRate,
            progressionRate,
            gradeCount,
            population);
    }

    public static SalaryBandCalculation Calculate(
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        int gradeCount,
        int population)
    {
        if (minimumSalary <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumSalary));
        }

        if (growthRate < 0m || progressionRate < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(growthRate));
        }

        if (annualMinimumSalary <= 0m || annualGrowthRate < 0m || annualProgressionRate < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(annualMinimumSalary));
        }

        if (gradeCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(gradeCount));
        }

        if (population < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(population));
        }

        var rows = new List<SalaryBandRow>(gradeCount);
        decimal monthlyMinimum = minimumSalary;
        decimal annualMinimum = annualMinimumSalary;
        for (int grade = 1; grade <= gradeCount; grade++)
        {
            decimal midpoint = monthlyMinimum * (1m + progressionRate);
            decimal maximum = monthlyMinimum * (1m + progressionRate) * (1m + progressionRate);
            decimal annualMidpoint = annualMinimum * (1m + annualProgressionRate);
            decimal annualMaximum = annualMinimum * (1m + annualProgressionRate) * (1m + annualProgressionRate);
            rows.Add(new SalaryBandRow(
                grade,
                monthlyMinimum,
                midpoint,
                maximum,
                annualMinimum,
                annualMidpoint,
                annualMaximum));

            // BAN-1/BAN-6: advance by the grade ordinal, independently for monthly and annual.
            monthlyMinimum *= 1m + growthRate;
            annualMinimum *= 1m + annualGrowthRate;
        }

        return new SalaryBandCalculation(population, rows);
    }
}