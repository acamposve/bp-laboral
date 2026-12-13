using Bplaboral.Application.Payroll;
using Bplaboral.Application.Performance;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;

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
    long? ValuationId,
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

/// <summary>M-14: one audited period close/reopen with its actor.</summary>
public sealed record ApiPeriodAuditView(
    long Id,
    long PeriodId,
    string Action,
    long? ActorUserId,
    string PreviousStatus,
    string NewStatus,
    DateTimeOffset CreatedAtUtc);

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
    decimal BaseSalary,
    decimal MonthlySalary,
    decimal AnnualPackage,
    decimal ForeignCurrencyMonthly,
    decimal Factor,
    bool FactorOutOfRange,
    int? TenureYears,
    bool IsActive);

public sealed record ApiBenefitLevelView(
    long Id,
    string Name,
    int Order,
    bool IsActive);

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
    decimal Difference,
    IReadOnlyList<ApiBenefitLevelView> Levels);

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

/// <summary>
/// DES-1…DES-7 detail: one evaluation with its objectives, tasks and competencies, so the SPA
/// can rate individual items. Objectives and competencies stay separate (DES-5 option A); there
/// is no combined total.
/// </summary>
public sealed record ApiPerformanceDetailView(
    long Id,
    long PeriodId,
    string PeriodName,
    long PayrollEntryId,
    string Status,
    decimal? ObjectiveScore,
    decimal? CompetencyScore,
    decimal? SalaryBaseSnapshot,
    string? CategoryLabel,
    DateTimeOffset? FinalizedAtUtc,
    IReadOnlyList<ApiPerformanceObjectiveView> Objectives,
    IReadOnlyList<ApiPerformanceCompetencyView> Competencies);

public sealed record ApiPerformanceObjectiveView(
    long Id,
    string Name,
    int Weight,
    IReadOnlyList<ApiPerformanceTaskView> Tasks);

public sealed record ApiPerformanceTaskRevisionView(
    long Id,
    int Sequence,
    DateOnly? ReviewDate,
    string? Comment);

public sealed record ApiPerformanceTaskView(
    long Id,
    long ObjectiveId,
    string Description,
    int? Quality,
    DateOnly? StartDate,
    DateOnly? DueDate,
    int? AchievedPercent,
    string? EvaluatedOpinion,
    string? SupervisorOpinion,
    string? ImprovementPlan,
    IReadOnlyList<ApiPerformanceTaskRevisionView> Revisions);

public sealed record ApiPerformanceCompetencyView(
    long Id,
    string Name,
    int Weight,
    int? Rango);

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

public sealed record ApiIndicatorItemView(
    string Code,
    string Label,
    string Unit,
    string? Value,
    string? NullReason,
    string Definition,
    string NullPolicy,
    string Rounding);

public sealed record ApiIndicatorView(
    long PeriodId,
    string PeriodName,
    string Currency,
    DateOnly AsOfDate,
    IReadOnlyList<string> Notes,
    IReadOnlyList<ApiIndicatorItemView> Items);

public sealed record ApiQuartileBucketView(
    string Code,
    string Label,
    string RangeLabel,
    int Ordinal,
    int Count,
    string? PercentageOfJobs);

public sealed record ApiQuartileJobView(
    long JobRoleId,
    string JobName,
    string DepartmentName,
    string AnnualPackage,
    string? PercentOfMax,
    string? BucketCode,
    string? BucketLabel,
    string? NullReason);

public sealed record ApiQuartileView(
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
    IReadOnlyList<ApiQuartileBucketView> Buckets,
    IReadOnlyList<ApiQuartileJobView> Jobs);

/// <summary>
/// One projection per contract shape, shared by the read and the write surface: a mutation
/// answers with exactly the body of its matching <c>GET</c>, so the SPA re-renders from server
/// data and never recomputes a band or a ratio on the client (A-004 rule 2).
/// </summary>
public static class ApiDomainProjections
{
    /// <summary>H-04: one projection for the detail body shared by reads and performance mutations.</summary>
    public static ApiPerformanceDetailView PerformanceDetail(PerformanceEvaluationView evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        return new ApiPerformanceDetailView(
            evaluation.Id,
            evaluation.PeriodId,
            evaluation.PeriodName,
            evaluation.PayrollEntryId,
            evaluation.Status,
            evaluation.ObjectiveScore,
            evaluation.CompetencyScore,
            evaluation.SalaryBaseSnapshot,
            evaluation.CategoryLabel,
            evaluation.FinalizedAtUtc,
            evaluation.Objectives.Select(objective => new ApiPerformanceObjectiveView(
                objective.Id,
                objective.Name,
                objective.Weight,
                objective.Tasks.Select(task => new ApiPerformanceTaskView(
                    task.Id,
                    task.ObjectiveId,
                    task.Description,
                    task.Quality,
                    task.StartDate,
                    task.DueDate,
                    task.AchievedPercent,
                    task.EvaluatedOpinion,
                    task.SupervisorOpinion,
                    task.ImprovementPlan,
                    task.Revisions.Select(revision => new ApiPerformanceTaskRevisionView(
                        revision.Id, revision.Sequence, revision.ReviewDate, revision.Comment)).ToArray())).ToArray())).ToArray(),
            evaluation.Competencies.Select(competency => new ApiPerformanceCompetencyView(
                competency.Id,
                competency.Name,
                competency.Weight,
                competency.Rango)).ToArray());
    }

    /// <summary>Requires a successful result: callers reject the other outcomes first.</summary>
    public static ApiSalaryBandView SalaryBands(SalaryBandResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        SalaryBandParameterView parameters = result.Parameters
            ?? throw new ArgumentException("The result carries no parameters.", nameof(result));
        SalaryBandCalculation calculation = result.Calculation
            ?? throw new ArgumentException("The result carries no calculation.", nameof(result));

        return new ApiSalaryBandView(
            parameters.Category.ToString(),
            parameters.MinimumSalary,
            parameters.GrowthRate,
            parameters.ProgressionRate,
            parameters.AnnualMinimumSalary,
            parameters.AnnualGrowthRate,
            parameters.AnnualProgressionRate,
            calculation.Population,
            calculation.Rows.Select(row => new ApiSalaryBandRowView(
                row.GradeOrdinal,
                row.MonthlyMinimum,
                row.MonthlyMidpoint,
                row.MonthlyMaximum,
                row.AnnualMinimum,
                row.AnnualMidpoint,
                row.AnnualMaximum)).ToArray());
    }

    /// <summary>
    /// Requires a successful result: callers reject the other outcomes first.
    /// </summary>
    /// <remarks>
    /// A mutation and its matching read answer with the same members and the same numeric values,
    /// but the JSON decimal scale can differ: the mutation projects the instance the use case just
    /// saved (scale of the submitted value) while the read materializes the stored
    /// <c>numeric(18,2)</c> column (scale 2). <c>120000</c> and <c>120000.00</c> are the same
    /// amount; the SPA formats money for display and never compares the serialized text. Changing
    /// that would alter the payload of the mutation endpoints already shipped in F4, so it is
    /// recorded here instead of being fixed inside a UI phase.
    /// </remarks>
    /// <summary>Approved T3-10 indicator catalog for one payroll period.</summary>
    public static ApiIndicatorView Indicators(IndicatorView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return new ApiIndicatorView(
            view.PeriodId,
            view.PeriodName,
            view.Currency,
            view.AsOfDate,
            view.Notes,
            view.Items.Select(item => new ApiIndicatorItemView(
                item.Code,
                item.Label,
                item.Unit,
                item.Value,
                item.NullReason,
                item.Definition,
                item.NullPolicy,
                item.Rounding)).ToArray());
    }

    /// <summary>Approved T3-11 quartile buckets for one payroll period and optional department scope.</summary>
    public static ApiQuartileView Quartiles(QuartileView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return new ApiQuartileView(
            view.PeriodId,
            view.PeriodName,
            view.Currency,
            view.AsOfDate,
            view.DepartmentId,
            view.DepartmentName,
            view.MaxAnnualPackage,
            view.JobCount,
            view.ClassifiedCount,
            view.NullReason,
            view.Disclaimer,
            view.Notes,
            view.Buckets.Select(bucket => new ApiQuartileBucketView(
                bucket.Code,
                bucket.Label,
                bucket.RangeLabel,
                bucket.Ordinal,
                bucket.Count,
                bucket.PercentageOfJobs)).ToArray(),
            view.Jobs.Select(job => new ApiQuartileJobView(
                job.JobRoleId,
                job.JobName,
                job.DepartmentName,
                job.AnnualPackage,
                job.PercentOfMax,
                job.BucketCode,
                job.BucketLabel,
                job.NullReason)).ToArray());
    }

    public static ApiCompensationResultView Results(CompensationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        CompensationResultView view = result.View
            ?? throw new ArgumentException("The result carries no view.", nameof(result));

        return new ApiCompensationResultView(
            view.PeriodId,
            view.PeriodName,
            view.Sales,
            view.Budget,
            view.TotalCost,
            view.SalesDifference,
            view.SalesRatio,
            view.BudgetDifference,
            view.Rows.Select(row => new ApiCompensationResultRowView(
                row.JobRoleId,
                row.JobName,
                row.DepartmentName,
                row.AnnualCost,
                row.Grade,
                row.RangeBucket,
                row.BandMidpoint,
                row.BandMaximum,
                row.AbsoluteDifference,
                row.CompaRatio,
                row.Tenure,
                row.SalesDifference,
                row.SalesRatio,
                row.BudgetDifference)).ToArray());
    }
}