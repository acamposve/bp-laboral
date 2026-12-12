using System.Text.Json;

using Bplaboral.Application.Payroll;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;
using Bplaboral.Web.Models;

namespace Bplaboral.WebTests;

/// <summary>
/// F5 contract parity: a mutation answers with exactly the body its matching <c>GET</c> returns,
/// because both go through <see cref="ApiDomainProjections"/>. These cases pin the shared
/// projection field by field, so a future change that edits one controller's inline mapping
/// cannot silently make <c>POST /api/v1/salary-bands/{category}</c> and
/// <c>POST /api/v1/results/{periodId}/inputs</c> drift from their read counterparts.
/// </summary>
public sealed class ApiDomainProjectionTests
{
    [Fact]
    public void Salary_band_projection_carries_every_parameter_and_row_column()
    {
        var result = new SalaryBandResult(
            SalaryBandOutcome.Success,
            new SalaryBandParameterView(ValuationCategory.Administrative, 1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m),
            new SalaryBandCalculation(
                2,
                [
                    new SalaryBandRow(1, 1000m, 1500m, 2850m, 12_000m, 18_000m, 34_200m),
                ]));

        ApiSalaryBandView view = ApiDomainProjections.SalaryBands(result);

        Assert.Equal("Administrative", view.Category);
        Assert.Equal(1000m, view.MinimumSalary);
        Assert.Equal(0.5m, view.GrowthRate);
        Assert.Equal(0.9m, view.ProgressionRate);
        Assert.Equal(12_000m, view.AnnualMinimumSalary);
        Assert.Equal(0.5m, view.AnnualGrowthRate);
        Assert.Equal(0.9m, view.AnnualProgressionRate);
        Assert.Equal(2, view.Population);
        ApiSalaryBandRowView row = Assert.Single(view.Rows);
        Assert.Equal(1, row.GradeOrdinal);
        Assert.Equal(1000m, row.MonthlyMinimum);
        Assert.Equal(1500m, row.MonthlyMidpoint);
        Assert.Equal(2850m, row.MonthlyMaximum);
        Assert.Equal(12_000m, row.AnnualMinimum);
        Assert.Equal(18_000m, row.AnnualMidpoint);
        Assert.Equal(34_200m, row.AnnualMaximum);
    }

    [Fact]
    public void Result_projection_carries_every_summary_and_row_column()
    {
        var result = new CompensationResult(
            CompensationResultOutcome.Success,
            new CompensationResultView(
                7,
                "Nómina sintética",
                100_000m,
                50_000m,
                12_000m,
                "88,000.00",
                "88.00 %",
                "38,000.00",
                [
                    new CompensationResultRow(
                        10,
                        "Analista sintético",
                        "Administración sintética",
                        12_000m,
                        "1",
                        "G1",
                        1500m,
                        2850m,
                        -1200m,
                        1.1m,
                        "3",
                        "n/d",
                        "n/d",
                        "38,000.00"),
                ]));

        ApiCompensationResultView view = ApiDomainProjections.Results(result);

        Assert.Equal(7, view.PeriodId);
        Assert.Equal("Nómina sintética", view.PeriodName);
        Assert.Equal(100_000m, view.Sales);
        Assert.Equal(50_000m, view.Budget);
        Assert.Equal(12_000m, view.TotalCost);
        Assert.Equal("88,000.00", view.SalesDifference);
        Assert.Equal("88.00 %", view.SalesRatio);
        Assert.Equal("38,000.00", view.BudgetDifference);
        ApiCompensationResultRowView row = Assert.Single(view.Rows);
        Assert.Equal(10, row.JobRoleId);
        Assert.Equal("Analista sintético", row.JobName);
        Assert.Equal("Administración sintética", row.DepartmentName);
        Assert.Equal(12_000m, row.AnnualCost);
        Assert.Equal("1", row.Grade);
        Assert.Equal("G1", row.RangeBucket);
        Assert.Equal(1500m, row.BandMidpoint);
        Assert.Equal(2850m, row.BandMaximum);
        Assert.Equal(-1200m, row.AbsoluteDifference);
        Assert.Equal(1.1m, row.CompaRatio);
        Assert.Equal("3", row.Tenure);
        Assert.Equal("n/d", row.SalesDifference);
        Assert.Equal("n/d", row.SalesRatio);
        Assert.Equal("38,000.00", row.BudgetDifference);
    }

    /// <summary>
    /// Money travels as a decimal string or a JSON number with decimals, never as a float
    /// approximation: the serialized document must keep the exact decimal scale (A-004 rule).
    /// </summary>
    [Fact]
    public void Money_stays_exact_in_the_serialized_projection()
    {
        var result = new CompensationResult(
            CompensationResultOutcome.Success,
            new CompensationResultView(
                7,
                "Nómina sintética",
                1234.56m,
                0.10m,
                9999.99m,
                "n/d",
                "n/d",
                "n/d",
                []));

        string json = JsonSerializer.Serialize(ApiDomainProjections.Results(result));

        Assert.Contains("1234.56", json, StringComparison.Ordinal);
        Assert.Contains("9999.99", json, StringComparison.Ordinal);
    }

    /// <summary>An unsuccessful use-case result is rejected before projection, never projected.</summary>
    [Fact]
    public void A_failed_result_cannot_be_projected()
    {
        Assert.Throws<ArgumentException>(() =>
            ApiDomainProjections.SalaryBands(new SalaryBandResult(SalaryBandOutcome.ReferenceTenant)));
        Assert.Throws<ArgumentException>(() =>
            ApiDomainProjections.Results(new CompensationResult(CompensationResultOutcome.PeriodNotFound)));
    }
}