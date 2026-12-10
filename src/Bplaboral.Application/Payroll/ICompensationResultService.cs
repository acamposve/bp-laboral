namespace Bplaboral.Application.Payroll;

public sealed record CompensationResultRow(
    long JobRoleId,
    string JobName,
    string DepartmentName,
    decimal AnnualCost,
    string? Grade,
    string RangeBucket,
    decimal? BandMidpoint,
    decimal? BandMaximum,
    decimal? AbsoluteDifference,
    decimal? CompaRatio,
    string Tenure,
    string SalesDifference,
    string SalesRatio,
    string BudgetDifference);

public sealed record CompensationResultView(
    long PeriodId,
    string PeriodName,
    decimal? Sales,
    decimal? Budget,
    decimal TotalCost,
    string SalesDifference,
    string SalesRatio,
    string BudgetDifference,
    IReadOnlyList<CompensationResultRow> Rows);

public enum CompensationResultOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    NotAuthenticated = 2,
    ReferenceTenant = 3,
    InvalidInput = 4,
}

public sealed record CompensationResult(CompensationResultOutcome Outcome, CompensationResultView? View = null);

public interface ICompensationResultService
{
    Task<CompensationResult> GetAsync(long periodId, CancellationToken cancellationToken = default);

    Task<CompensationResult> SetInputsAsync(
        long periodId,
        decimal sales,
        decimal budget,
        CancellationToken cancellationToken = default);
}