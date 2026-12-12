using Bplaboral.Application.Authorization;
using Bplaboral.Application.Benefits;
using Bplaboral.Application.Departments;
using Bplaboral.Application.Jobs;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Performance;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Valuation;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// F3 read-only domain projections for the React SPA. Every action is policy-scoped and
/// tenant-scoped by the server; the SPA receives no write surface here.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1DomainController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1DomainController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("organization")]
    [Authorize(Policy = AuthorizationPolicies.JobsRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiOrganizationDepartmentView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiOrganizationDepartmentView>>> Organization(CancellationToken cancellationToken)
    {
        IOrganizationChartService? service = this.services.GetService<IOrganizationChartService>();
        if (service is null) return this.ServiceUnavailable();

        OrganizationChartView chart = await service.GetAsync(cancellationToken);
        return this.Ok(chart.Entries.Select(entry => new ApiOrganizationDepartmentView(
            entry.Department.Id,
            entry.Department.Name,
            entry.Department.Category.ToString(),
            entry.Department.IsActive,
            entry.Jobs.Select(job => new ApiOrganizationJobView(
                job.Id,
                job.Name,
                job.ParentJobId,
                job.ParentName,
                job.Score,
                job.Grade,
                job.IsActive)).ToArray())).ToArray());
    }

    [HttpGet("valuations")]
    [Authorize(Policy = AuthorizationPolicies.ValuationRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiValuationRowView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiValuationRowView>>> Valuations(CancellationToken cancellationToken)
    {
        IJobAdminService? jobs = this.services.GetService<IJobAdminService>();
        IValuationDetailService? valuations = this.services.GetService<IValuationDetailService>();
        if (jobs is null || valuations is null) return this.ServiceUnavailable();

        var rows = new List<ApiValuationRowView>();
        foreach (JobAdminView job in await jobs.ListAsync(cancellationToken))
        {
            JobValuationView? latest = await valuations.GetLatestAsync(job.Id, cancellationToken);
            rows.Add(new ApiValuationRowView(
                job.Id,
                latest?.Id,
                job.Name,
                job.DepartmentName,
                job.Category == DepartmentCategory.Administrative
                    ? ValuationCategory.Administrative.ToString()
                    : ValuationCategory.Workshop.ToString(),
                latest?.CanonicalScore ?? latest?.DirectScore ?? job.Score,
                latest?.Grade ?? job.Grade,
                latest is not null,
                latest?.Provenance.ToString(),
                latest?.GradeStatus.ToString(),
                latest?.IsStale ?? false,
                latest?.CreatedAt));
        }

        return this.Ok(rows);
    }

    [HttpGet("salary-bands/{category}")]
    [Authorize(Policy = AuthorizationPolicies.SalaryBandsRead)]
    [ProducesResponseType(typeof(ApiSalaryBandView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiSalaryBandView>> SalaryBands(ValuationCategory category, CancellationToken cancellationToken)
    {
        ISalaryBandService? service = this.services.GetService<ISalaryBandService>();
        if (service is null) return this.ServiceUnavailable();

        SalaryBandResult result = await service.GetAsync(category, cancellationToken);
        if (result.Outcome != SalaryBandOutcome.Success || result.Parameters is null || result.Calculation is null)
        {
            return this.NotFound();
        }

        return this.Ok(new ApiSalaryBandView(
            category.ToString(),
            result.Parameters.MinimumSalary,
            result.Parameters.GrowthRate,
            result.Parameters.ProgressionRate,
            result.Parameters.AnnualMinimumSalary,
            result.Parameters.AnnualGrowthRate,
            result.Parameters.AnnualProgressionRate,
            result.Calculation.Population,
            result.Calculation.Rows.Select(row => new ApiSalaryBandRowView(
                row.GradeOrdinal,
                row.MonthlyMinimum,
                row.MonthlyMidpoint,
                row.MonthlyMaximum,
                row.AnnualMinimum,
                row.AnnualMidpoint,
                row.AnnualMaximum)).ToArray()));
    }

    [HttpGet("periods/{kind}")]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiPeriodView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiPeriodView>>> Periods(PeriodKind kind, CancellationToken cancellationToken)
    {
        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<PeriodResult> rows = await service.ListAsync(kind, cancellationToken);
        return this.Ok(rows.Where(row => row.Period is not null).Select(row => new ApiPeriodView(
            row.Period!.Id,
            row.Period.Name,
            row.Period.Kind.ToString(),
            row.Period.Status.ToString(),
            row.Period.StartDate,
            row.Period.EndDate)).ToArray());
    }

    [HttpGet("payroll/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiPayrollEntryView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiPayrollEntryView>>> Payroll(long periodId, CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<PayrollEntryView> rows = await service.ListAsync(periodId, cancellationToken);
        return this.Ok(rows.Select(row => new ApiPayrollEntryView(
            row.Id,
            row.PeriodId,
            row.PeriodName,
            row.JobName,
            row.DepartmentName,
            row.MonthlySalary,
            row.AnnualPackage,
            row.ForeignCurrencyMonthly,
            row.Factor,
            row.FactorOutOfRange,
            row.TenureYears)).ToArray());
    }

    [HttpGet("benefits")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiBenefitRowView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiBenefitRowView>>> Benefits(CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<BenefitView> rows = await service.ListAsync(null, cancellationToken);
        return this.Ok(rows.Select(row => new ApiBenefitRowView(
            row.Id,
            row.PeriodId,
            row.PeriodName,
            row.Name,
            row.Amount,
            row.Headcount,
            row.Frequency.ToString(),
            row.Kind.ToString(),
            row.Budget,
            row.Total,
            row.Difference)).ToArray());
    }

    [HttpGet("performance")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiPerformanceRowView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiPerformanceRowView>>> Performance(CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<PerformanceEvaluationView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(row => new ApiPerformanceRowView(
            row.Id,
            row.PeriodId,
            row.PeriodName,
            row.Status,
            row.ObjectiveScore,
            row.CompetencyScore,
            row.SalaryBaseSnapshot,
            row.CategoryLabel,
            row.FinalizedAtUtc)).ToArray());
    }

    /// <summary>DES-1…DES-7 detail used by the rating form; objectives and competencies stay separate.</summary>
    [HttpGet("performance/{evaluationId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceRead)]
    [ProducesResponseType(typeof(ApiPerformanceDetailView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiPerformanceDetailView>> PerformanceDetail(
        long evaluationId,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceEvaluationView? evaluation = await service.GetAsync(evaluationId, cancellationToken);
        if (evaluation is null)
        {
            return this.NotFound();
        }

        return this.Ok(new ApiPerformanceDetailView(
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
                    task.Quality)).ToArray())).ToArray(),
            evaluation.Competencies.Select(competency => new ApiPerformanceCompetencyView(
                competency.Id,
                competency.Name,
                competency.Weight,
                competency.Rango)).ToArray()));
    }

    /// <summary>
    /// The closed factor catalog for one category (14 administrative / 12 workshop factors).
    /// The SPA renders one input per factor; factor names are never a client-side decision.
    /// </summary>
    [HttpGet("valuations/factors/{category}")]
    [Authorize(Policy = AuthorizationPolicies.ValuationRead)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> ValuationFactors(ValuationCategory category)
    {
        return this.Ok(ValuationFactorCatalog.For(category));
    }

    [HttpGet("results/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ResultsRead)]
    [ProducesResponseType(typeof(ApiCompensationResultView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompensationResultView>> Results(long periodId, CancellationToken cancellationToken)
    {
        ICompensationResultService? service = this.services.GetService<ICompensationResultService>();
        if (service is null) return this.ServiceUnavailable();

        CompensationResult result = await service.GetAsync(periodId, cancellationToken);
        if (result.Outcome != CompensationResultOutcome.Success || result.View is null)
        {
            return this.NotFound();
        }

        return this.Ok(new ApiCompensationResultView(
            result.View.PeriodId,
            result.View.PeriodName,
            result.View.Sales,
            result.View.Budget,
            result.View.TotalCost,
            result.View.SalesDifference,
            result.View.SalesRatio,
            result.View.BudgetDifference,
            result.View.Rows.Select(row => new ApiCompensationResultRowView(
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
                row.BudgetDifference)).ToArray()));
    }

    private ObjectResult ServiceUnavailable() =>
        this.StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "Servicio no disponible",
            Detail = "La persistencia no está configurada.",
        });
}