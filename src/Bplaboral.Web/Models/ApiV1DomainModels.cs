namespace Bplaboral.Web.Models;

public sealed record ApiOrganizationDepartmentView(
    long Id,
    string Name,
    string Category,
    bool IsActive,
    IReadOnlyList<ApiOrganizationJobView> Jobs);

public sealed record ApiOrganizationJobView(
    long Id,
    string Name,
    long? ParentJobId,
    string? ParentName,
    int? Score,
    string? Grade,
    bool IsActive);

public sealed record ApiValuationRowView(
    long JobRoleId,
    string JobName,
    string DepartmentName,
    string Category,
    int? Score,
    string? Grade,
    bool HasValuation,
    string? Provenance,
    string? GradeStatus,
    bool IsStale,
    DateTimeOffset? EvaluatedAtUtc);

public sealed record ApiSalaryBandView(
    string Category,
    decimal MinimumSalary,
    decimal GrowthRate,
    decimal ProgressionRate,
    decimal AnnualMinimumSalary,
    decimal AnnualGrowthRate,
    decimal AnnualProgressionRate,
    int Population,
    IReadOnlyList<ApiSalaryBandRowView> Rows);

public sealed record ApiSalaryBandRowView(
    int GradeOrdinal,
    decimal MonthlyMinimum,
    decimal MonthlyMidpoint,
    decimal MonthlyMaximum,
    decimal AnnualMinimum,
    decimal AnnualMidpoint,
    decimal AnnualMaximum);

public sealed record ApiPeriodView(
    long Id,
    string Name,
    string Kind,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate);

public sealed record ApiPayrollEntryView(
    long Id,
    long PeriodId,
    string PeriodName,
    string JobName,
    string DepartmentName,
    decimal MonthlySalary,
    decimal AnnualPackage,
    decimal ForeignCurrencyMonthly,
    decimal Factor,
    bool FactorOutOfRange,
    int? TenureYears);

public sealed record ApiBenefitRowView(
    long Id,
    long PeriodId,
    string PeriodName,
    string Name,
    decimal Amount,
    int Headcount,
    string Frequency,
    string Kind,
    decimal Budget,
    decimal Total,
    decimal Difference);

public sealed record ApiPerformanceRowView(
    long Id,
    long PeriodId,
    string PeriodName,
    string Status,
    decimal? ObjectiveScore,
    decimal? CompetencyScore,
    decimal? SalaryBaseSnapshot,
    string? CategoryLabel,
    DateTimeOffset? FinalizedAtUtc);

public sealed record ApiCompensationResultView(
    long PeriodId,
    string PeriodName,
    decimal? Sales,
    decimal? Budget,
    decimal TotalCost,
    string SalesDifference,
    string SalesRatio,
    string BudgetDifference,
    IReadOnlyList<ApiCompensationResultRowView> Rows);

public sealed record ApiCompensationResultRowView(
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