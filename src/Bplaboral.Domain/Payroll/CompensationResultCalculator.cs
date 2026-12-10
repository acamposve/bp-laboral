namespace Bplaboral.Domain.Payroll;

/// <summary>
/// RES-1…RES-7 pure calculations. Buckets are uniform and half-open; zero/empty sales or budget
/// produce null ("n/d") instead of division by zero.
/// </summary>
public sealed record SalesComparison(decimal? Difference, decimal? Ratio);

public static class CompensationResultCalculator
{
    public const string NotAvailable = "n/d";

    public static string RangeBucket(decimal annualCost, decimal? bandMaximum)
    {
        if (bandMaximum is null || bandMaximum <= 0m || annualCost < 0m)
        {
            return NotAvailable;
        }

        decimal fraction = annualCost / bandMaximum.Value;
        return fraction switch
        {
            < 0.2m => "0–<20 %",
            < 0.4m => "20–<40 %",
            < 0.6m => "40–<60 %",
            < 0.8m => "60–<80 %",
            _ => "80–100 %",
        };
    }

    public static decimal? AbsoluteDifference(decimal annualCost, decimal? bandMidpoint)
    {
        return bandMidpoint is null ? null : annualCost - bandMidpoint.Value;
    }

    public static decimal? CompaRatio(decimal annualCost, decimal? bandMidpoint)
    {
        return bandMidpoint is null || bandMidpoint.Value <= 0m
            ? null
            : annualCost / bandMidpoint.Value;
    }

    public static SalesComparison SalesDifference(decimal totalCost, decimal? sales)
    {
        return sales is null || sales.Value <= 0m
            ? new SalesComparison(null, null)
            : new SalesComparison(sales.Value - totalCost, (sales.Value - totalCost) / sales.Value);
    }

    public static decimal? BudgetDifference(decimal totalCost, decimal? budget)
    {
        return budget is null || budget.Value <= 0m ? null : budget.Value - totalCost;
    }

    public static string Tenure(int? wholeYears) =>
        wholeYears is null || wholeYears < 0 ? NotAvailable : wholeYears.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}