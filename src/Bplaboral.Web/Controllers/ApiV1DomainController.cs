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

        return this.Ok(ApiDomainProjections.SalaryBands(result));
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
    public async Task<ActionResult<IReadOnlyList<ApiPayrollEntryView>>> Payroll(
        long periodId,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<PayrollEntryView> rows = includeInactive
            ? await service.ListIncludingInactiveAsync(periodId, cancellationToken)
            : await service.ListAsync(periodId, cancellationToken);
        return this.Ok(rows.Select(row => new ApiPayrollEntryView(
            row.Id,
            row.PeriodId,
            row.PeriodName,
            row.JobName,
            row.DepartmentName,
            row.BaseSalary,
            row.MonthlySalary,
            row.AnnualPackage,
            row.ForeignCurrencyMonthly,
            row.Factor,
            row.FactorOutOfRange,
            row.TenureYears,
            row.IsActive)).ToArray());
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
            row.Difference,
            row.Levels.Select(level => new ApiBenefitLevelView(
                level.Id, level.Name, level.Order, level.IsActive)).ToArray())).ToArray());
    }

    [HttpGet("benefit-levels")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiBenefitLevelView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiBenefitLevelView>>> BenefitLevels(CancellationToken cancellationToken)
    {
        IBenefitLevelService? service = this.services.GetService<IBenefitLevelService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<BenefitLevelView> levels = await service.ListAsync(cancellationToken);
        return this.Ok(levels
            .Select(level => new ApiBenefitLevelView(level.Id, level.Name, level.Order, level.IsActive))
            .ToArray());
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

        return this.Ok(ApiDomainProjections.PerformanceDetail(evaluation));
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

        return this.Ok(ApiDomainProjections.Results(result));
    }

    /// <summary>
    /// T3-10: the approved job-level indicator catalog for one payroll period. Reading monthly
    /// salary indicators requires both Results.Read and Payroll.Read; the tenant is resolved from
    /// claims and reference/test tenants are refused.
    /// </summary>
    [HttpGet("indicators/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ResultsRead)]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [ProducesResponseType(typeof(ApiIndicatorView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiIndicatorView>> Indicators(long periodId, CancellationToken cancellationToken)
    {
        IIndicatorService? service = this.services.GetService<IIndicatorService>();
        if (service is null) return this.ServiceUnavailable();

        IndicatorResult result = await service.GetAsync(periodId, cancellationToken);
        if (result.Outcome != IndicatorOutcome.Success || result.View is null)
        {
            return result.Outcome switch
            {
                IndicatorOutcome.NotAuthenticated => this.IndicatorProblem(
                    StatusCodes.Status401Unauthorized,
                    "No autenticado",
                    "La consulta requiere una sesión válida.",
                    "indicator_not_authenticated"),
                IndicatorOutcome.ReferenceTenant => this.IndicatorProblem(
                    StatusCodes.Status403Forbidden,
                    "Tenant de referencia",
                    "El tenant activo es de referencia y no admite esta consulta.",
                    "indicator_reference_tenant"),
                _ => this.IndicatorProblem(
                    StatusCodes.Status404NotFound,
                    "Periodo no encontrado",
                    "El periodo no existe en el tenant activo o no es de nómina.",
                    "indicator_period_not_found"),
            };
        }

        return this.Ok(ApiDomainProjections.Indicators(result.View));
    }

    /// <summary>
    /// T3-11: approved quartile buckets for one payroll period. The tenant is resolved from
    /// claims, reference/test tenants are refused, and the optional department is validated inside
    /// the active tenant so a maximum never leaks across scope. Both Results.Read and Payroll.Read
    /// are required; this is a read, so no antiforgery token applies.
    /// </summary>
    [HttpGet("quartiles/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ResultsRead)]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [ProducesResponseType(typeof(ApiQuartileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiQuartileView>> Quartiles(
        long periodId,
        [FromQuery] long? departmentId,
        CancellationToken cancellationToken)
    {
        IQuartileService? service = this.services.GetService<IQuartileService>();
        if (service is null) return this.ServiceUnavailable();

        QuartileResult result = await service.GetAsync(periodId, departmentId, cancellationToken);
        if (result.Outcome != QuartileOutcome.Success || result.View is null)
        {
            return result.Outcome switch
            {
                QuartileOutcome.NotAuthenticated => this.QuartileProblem(
                    StatusCodes.Status401Unauthorized,
                    "No autenticado",
                    "La consulta requiere una sesión válida.",
                    "quartile_not_authenticated"),
                QuartileOutcome.ReferenceTenant => this.QuartileProblem(
                    StatusCodes.Status403Forbidden,
                    "Tenant de referencia",
                    "El tenant activo es de referencia y no admite esta consulta.",
                    "quartile_reference_tenant"),
                QuartileOutcome.DepartmentNotFound => this.QuartileProblem(
                    StatusCodes.Status404NotFound,
                    "Departamento no encontrado",
                    "El departamento no existe en el tenant activo.",
                    "quartile_department_not_found"),
                _ => this.QuartileProblem(
                    StatusCodes.Status404NotFound,
                    "Periodo no encontrado",
                    "El periodo no existe en el tenant activo o no es de nómina.",
                    "quartile_period_not_found"),
            };
        }

        return this.Ok(ApiDomainProjections.Quartiles(result.View));
    }

    private ObjectResult QuartileProblem(int status, string title, string detail, string code) =>
        this.StatusCode(
            status,
            new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Extensions = { ["code"] = code },
            });

    private ObjectResult IndicatorProblem(int status, string title, string detail, string code) =>
        this.StatusCode(
            status,
            new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Extensions = { ["code"] = code },
            });

    private ObjectResult ServiceUnavailable() =>
        this.StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "Servicio no disponible",
            Detail = "La persistencia no está configurada.",
        });
}