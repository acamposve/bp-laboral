using System.Globalization;
using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Benefits;
using Bplaboral.Application.Departments;
using Bplaboral.Application.Jobs;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Performance;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Valuation;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// F4 authorized mutations for the React SPA. Every action names an explicit <c>*.Manage</c>
/// policy, carries antiforgery validation (<c>X-CSRF-TOKEN</c>), and is tenant-scoped by the
/// application layer from the authenticated principal — no request model accepts a tenant id.
/// Failures answer sanitized <see cref="ProblemDetails"/>; no exception text, SQL or stack trace
/// reaches the client.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1CommandsController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1CommandsController(IServiceProvider services)
    {
        this.services = services;
    }

    // ---------------------------------------------------------------- departments

    [HttpPost("departments")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiDepartmentCommandView>> CreateDepartment(
        [FromBody] ApiCreateDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        IDepartmentAdminService? service = this.services.GetService<IDepartmentAdminService>();
        if (service is null) return this.ServiceUnavailable();

        DepartmentAdminResult result = await service.CreateAsync(request.Name, request.Category, cancellationToken);
        if (result.Outcome != DepartmentAdminOutcome.Success || result.Department is null)
        {
            return this.DepartmentProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Department));
    }

    [HttpPatch("departments/{departmentId:long}")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiDepartmentCommandView>> RenameDepartment(
        long departmentId,
        [FromBody] ApiRenameRequest request,
        CancellationToken cancellationToken)
    {
        IDepartmentAdminService? service = this.services.GetService<IDepartmentAdminService>();
        if (service is null) return this.ServiceUnavailable();

        DepartmentAdminResult result = await service.RenameAsync(departmentId, request.Name, cancellationToken);
        if (result.Outcome != DepartmentAdminOutcome.Success || result.Department is null)
        {
            return this.DepartmentProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Department));
    }

    [HttpPost("departments/{departmentId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiDepartmentCommandView>> DeactivateDepartment(
        long departmentId,
        CancellationToken cancellationToken)
    {
        IDepartmentAdminService? service = this.services.GetService<IDepartmentAdminService>();
        if (service is null) return this.ServiceUnavailable();

        DepartmentAdminResult result = await service.DeactivateAsync(departmentId, cancellationToken);
        if (result.Outcome != DepartmentAdminOutcome.Success || result.Department is null)
        {
            return this.DepartmentProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Department));
    }

    // ---------------------------------------------------------------- jobs

    [HttpPost("jobs")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobCommandView>> CreateJob(
        [FromBody] ApiCreateJobRequest request,
        CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null) return this.ServiceUnavailable();

        JobAdminResult result = await service.CreateAsync(
            request.DepartmentId,
            request.Name,
            request.Score,
            request.Grade,
            cancellationToken);
        if (result.Outcome != JobAdminOutcome.Success || result.Job is null)
        {
            return this.JobProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Job));
    }

    /// <summary>Partial job update: only the supplied fields are applied, in a fixed order.</summary>
    [HttpPatch("jobs/{jobId:long}")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobCommandView>> UpdateJob(
        long jobId,
        [FromBody] ApiUpdateJobRequest request,
        CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null) return this.ServiceUnavailable();

        JobAdminResult current = new(JobAdminOutcome.Success);
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            current = await service.RenameAsync(jobId, request.Name, cancellationToken);
            if (current.Outcome != JobAdminOutcome.Success) return this.JobProblem(current.Outcome);
        }

        if (request.Score is not null)
        {
            current = await service.AssignScoreAsync(jobId, request.Score, cancellationToken);
            if (current.Outcome != JobAdminOutcome.Success) return this.JobProblem(current.Outcome);
        }

        // D-02: a grade is only ever *assigned as provenance evidence*; the canonical grade is
        // derived by the valuation service. The value is never computed on the client.
        if (request.Grade is not null)
        {
            current = await service.AssignGradeAsync(jobId, request.Grade, cancellationToken);
            if (current.Outcome != JobAdminOutcome.Success) return this.JobProblem(current.Outcome);
        }

        if (current.Job is null)
        {
            // Nothing to change: report the current row through the same projection.
            IReadOnlyList<JobAdminView> all = await service.ListAsync(cancellationToken);
            JobAdminView? existing = all.FirstOrDefault(job => job.Id == jobId);
            return existing is null ? this.JobProblem(JobAdminOutcome.NotFound) : this.Ok(ToView(existing));
        }

        return this.Ok(ToView(current.Job));
    }

    [HttpPost("jobs/{jobId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobCommandView>> DeactivateJob(
        long jobId,
        CancellationToken cancellationToken)
    {
        IJobAdminService? service = this.services.GetService<IJobAdminService>();
        if (service is null) return this.ServiceUnavailable();

        JobAdminResult result = await service.DeactivateAsync(jobId, cancellationToken);
        if (result.Outcome != JobAdminOutcome.Success || result.Job is null)
        {
            return this.JobProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Job));
    }

    // ---------------------------------------------------------------- descriptions

    /// <summary>T2-07: replaces the ordered plain-text items of one description section atomically.</summary>
    [HttpPut("jobs/{jobId:long}/description/{section}")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobDescriptionCommandView>> SaveDescriptionSection(
        long jobId,
        JobDescriptionSection section,
        [FromBody] ApiSaveDescriptionSectionRequest request,
        CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null) return this.ServiceUnavailable();

        JobDescriptionResult result = await service.SaveSectionAsync(jobId, section, request.Texts, cancellationToken);
        if (result.Outcome != JobDescriptionOutcome.Success || result.Description is null)
        {
            return this.DescriptionProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Description));
    }

    [HttpPost("jobs/{jobId:long}/description/complete")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobDescriptionCommandView>> CompleteDescription(
        long jobId,
        CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null) return this.ServiceUnavailable();

        JobDescriptionResult result = await service.MarkCompleteAsync(jobId, cancellationToken);
        if (result.Outcome != JobDescriptionOutcome.Success || result.Description is null)
        {
            return this.DescriptionProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Description));
    }

    [HttpPost("jobs/{jobId:long}/description/draft")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobDescriptionCommandView>> DraftDescription(
        long jobId,
        CancellationToken cancellationToken)
    {
        IJobDescriptionService? service = this.services.GetService<IJobDescriptionService>();
        if (service is null) return this.ServiceUnavailable();

        JobDescriptionResult result = await service.MarkDraftAsync(jobId, cancellationToken);
        if (result.Outcome != JobDescriptionOutcome.Success || result.Description is null)
        {
            return this.DescriptionProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Description));
    }

    // ---------------------------------------------------------------- hierarchy

    [HttpPut("jobs/{jobId:long}/parent")]
    [Authorize(Policy = AuthorizationPolicies.JobsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiJobHierarchyCommandView>> AssignReportingLine(
        long jobId,
        [FromBody] ApiAssignParentRequest request,
        CancellationToken cancellationToken)
    {
        IJobHierarchyService? service = this.services.GetService<IJobHierarchyService>();
        if (service is null) return this.ServiceUnavailable();

        JobHierarchyResult result = await service.AssignAsync(jobId, request.ParentJobId, cancellationToken);
        if (result.Outcome != JobHierarchyOutcome.Success)
        {
            return this.HierarchyProblem(result.Outcome);
        }

        return this.Ok(new ApiJobHierarchyCommandView(jobId, request.ParentJobId, result.ParentName));
    }

    // ---------------------------------------------------------------- valuation

    [HttpPost("valuations/{jobRoleId:long}/detailed")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiValuationCommandView>> SaveDetailedValuation(
        long jobRoleId,
        [FromBody] ApiSaveDetailedValuationRequest request,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? service = this.services.GetService<IValuationDetailService>();
        if (service is null) return this.ServiceUnavailable();
        if (!this.TryGetActorId(out long actorUserId)) return this.ActorProblem();

        ValuationSaveResult result = await service.SaveDetailedAsync(
            jobRoleId,
            request.Factors,
            request.Acreditacion,
            actorUserId,
            cancellationToken);
        if (result.Outcome != ValuationSaveOutcome.Success || result.Valuation is null)
        {
            return this.ValuationProblem(result);
        }

        return this.Ok(ToView(result.Valuation));
    }

    [HttpPost("valuations/{jobRoleId:long}/direct")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiValuationCommandView>> SaveDirectValuation(
        long jobRoleId,
        [FromBody] ApiSaveDirectValuationRequest request,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? service = this.services.GetService<IValuationDetailService>();
        if (service is null) return this.ServiceUnavailable();
        if (!this.TryGetActorId(out long actorUserId)) return this.ActorProblem();

        ValuationSaveResult result = await service.SaveDirectAsync(
            jobRoleId,
            request.Score,
            request.Acreditacion,
            actorUserId,
            cancellationToken);
        if (result.Outcome != ValuationSaveOutcome.Success || result.Valuation is null)
        {
            return this.ValuationProblem(result);
        }

        return this.Ok(ToView(result.Valuation));
    }

    /// <summary>D-02/D-03: re-derives a stale grade from the current company/category scale.</summary>
    [HttpPost("valuations/{valuationId:long}/recalculate")]
    [Authorize(Policy = AuthorizationPolicies.ValuationManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiValuationCommandView>> RecalculateValuationGrade(
        long valuationId,
        CancellationToken cancellationToken)
    {
        IValuationDetailService? service = this.services.GetService<IValuationDetailService>();
        if (service is null) return this.ServiceUnavailable();
        if (!this.TryGetActorId(out long actorUserId)) return this.ActorProblem();

        ValuationSaveResult result = await service.RecalculateGradeAsync(valuationId, actorUserId, cancellationToken);
        if (result.Outcome != ValuationSaveOutcome.Success || result.Valuation is null)
        {
            return this.ValuationProblem(result);
        }

        return this.Ok(ToView(result.Valuation));
    }

    // ---------------------------------------------------------------- salary bands and results

    /// <summary>
    /// BAN-4…BAN-7: replaces the tenant/category band parameters and answers with the same
    /// projection as <c>GET /api/v1/salary-bands/{category}</c>. The recalculation of every band
    /// stays on the server (BAN-2/BAN-3); the client only sends the six configured rates.
    /// </summary>
    [HttpPost("salary-bands/{category}")]
    [Authorize(Policy = AuthorizationPolicies.SalaryBandsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiSalaryBandView>> SaveSalaryBandParameters(
        ValuationCategory category,
        [FromBody] ApiSaveSalaryBandParametersRequest request,
        CancellationToken cancellationToken)
    {
        ISalaryBandService? service = this.services.GetService<ISalaryBandService>();
        if (service is null) return this.ServiceUnavailable();
        if (!this.TryGetActorId(out long actorUserId)) return this.ActorProblem();

        SalaryBandResult result = await service.SetAsync(
            category,
            request.MinimumSalary,
            request.GrowthRate,
            request.ProgressionRate,
            request.AnnualMinimumSalary,
            request.AnnualGrowthRate,
            request.AnnualProgressionRate,
            actorUserId,
            cancellationToken);
        if (result.Outcome != SalaryBandOutcome.Success || result.Parameters is null || result.Calculation is null)
        {
            return this.SalaryBandProblem(result.Outcome);
        }

        return this.Ok(ApiDomainProjections.SalaryBands(result));
    }

    /// <summary>
    /// RES-5/RES-7: sets the period's sales and budget and answers with the recalculated result
    /// view, so every difference and ratio still comes from the server.
    /// </summary>
    [HttpPost("results/{periodId:long}/inputs")]
    [Authorize(Policy = AuthorizationPolicies.ResultsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiCompensationResultView>> SaveResultInputs(
        long periodId,
        [FromBody] ApiSaveResultInputsRequest request,
        CancellationToken cancellationToken)
    {
        ICompensationResultService? service = this.services.GetService<ICompensationResultService>();
        if (service is null) return this.ServiceUnavailable();

        CompensationResult result = await service.SetInputsAsync(
            periodId,
            request.Sales,
            request.Budget,
            cancellationToken);
        if (result.Outcome != CompensationResultOutcome.Success || result.View is null)
        {
            return this.ResultProblem(result.Outcome);
        }

        return this.Ok(ApiDomainProjections.Results(result));
    }

    // ---------------------------------------------------------------- periods

    [HttpPost("periods")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPeriodView>> CreatePeriod(
        [FromBody] ApiCreatePeriodRequest request,
        CancellationToken cancellationToken)
    {
        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null) return this.ServiceUnavailable();

        PeriodResult result = await service.CreateAsync(
            request.Kind,
            request.Name,
            request.StartDate,
            request.EndDate,
            cancellationToken);
        if (result.Outcome != PeriodOutcome.Success || result.Period is null)
        {
            return this.PeriodProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Period));
    }

    [HttpPost("periods/{periodId:long}/close")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPeriodView>> ClosePeriod(
        long periodId,
        CancellationToken cancellationToken)
    {
        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null) return this.ServiceUnavailable();

        PeriodResult result = await service.CloseAsync(periodId, cancellationToken);
        if (result.Outcome != PeriodOutcome.Success || result.Period is null)
        {
            return this.PeriodProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Period));
    }

    /// <summary>
    /// PER-2: reopening is an administrative, audited action. It requires both the payroll
    /// permission and the tenant-administration permission (<c>Roles.Manage</c>), so a payroll
    /// operator cannot reopen a closed snapshot on their own.
    /// </summary>
    [HttpPost("periods/{periodId:long}/reopen")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [Authorize(Policy = AuthorizationPolicies.RolesManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPeriodView>> ReopenPeriod(
        long periodId,
        CancellationToken cancellationToken)
    {
        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null) return this.ServiceUnavailable();

        PeriodResult result = await service.ReopenAsync(periodId, cancellationToken);
        if (result.Outcome != PeriodOutcome.Success || result.Period is null)
        {
            return this.PeriodProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Period));
    }

    /// <summary>M-14: the audited close/reopen trail of one period; admin-only like the reopen.</summary>
    [HttpGet("periods/{periodId:long}/audits")]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [Authorize(Policy = AuthorizationPolicies.RolesManage)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiPeriodAuditView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiPeriodAuditView>>> PeriodAudits(
        long periodId,
        CancellationToken cancellationToken)
    {
        IPeriodService? service = this.services.GetService<IPeriodService>();
        if (service is null) return this.ServiceUnavailable();

        PeriodAuditResult result = await service.ListAuditsAsync(periodId, cancellationToken);
        if (result.Outcome != PeriodOutcome.Success)
        {
            return this.NotFound();
        }

        return this.Ok(result.Audits
            .Select(audit => new ApiPeriodAuditView(
                audit.Id,
                audit.PeriodId,
                audit.Action.ToString(),
                audit.ActorUserId,
                audit.PreviousStatus.ToString(),
                audit.NewStatus.ToString(),
                audit.CreatedAtUtc))
            .ToArray());
    }

    // ---------------------------------------------------------------- payroll

    [HttpPost("payroll")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPayrollEntryView>> CreatePayrollEntry(
        [FromBody] ApiCreatePayrollEntryRequest request,
        CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        PayrollResult result = await service.CreateAsync(
            request.PeriodId,
            request.JobRoleId,
            request.BaseSalary,
            request.MonthlySalary,
            request.AnnualPackage,
            request.ForeignCurrencyMonthly,
            request.TenureYears,
            cancellationToken);
        if (result.Outcome != PayrollOutcome.Success || result.Entry is null)
        {
            return this.PayrollProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    [HttpPut("payroll/{entryId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPayrollEntryView>> UpdatePayrollEntry(
        long entryId,
        [FromBody] ApiUpdatePayrollEntryRequest request,
        CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        PayrollResult result = await service.UpdateAsync(
            entryId,
            request.BaseSalary,
            request.MonthlySalary,
            request.AnnualPackage,
            request.ForeignCurrencyMonthly,
            request.TenureYears,
            cancellationToken);
        if (result.Outcome != PayrollOutcome.Success || result.Entry is null)
        {
            return this.PayrollProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    /// <summary>M-12: logical deactivation; the row and its amounts stay for reconciliation.</summary>
    [HttpPost("payroll/{entryId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPayrollEntryView>> DeactivatePayrollEntry(
        long entryId,
        CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        PayrollResult result = await service.DeactivateAsync(entryId, cancellationToken);
        if (result.Outcome != PayrollOutcome.Success || result.Entry is null)
        {
            return this.PayrollProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    /// <summary>M-12: explicit reactivation of a previously deactivated entry.</summary>
    [HttpPost("payroll/{entryId:long}/reactivate")]
    [Authorize(Policy = AuthorizationPolicies.PayrollManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPayrollEntryView>> ReactivatePayrollEntry(
        long entryId,
        CancellationToken cancellationToken)
    {
        IPayrollService? service = this.services.GetService<IPayrollService>();
        if (service is null) return this.ServiceUnavailable();

        PayrollResult result = await service.ReactivateAsync(entryId, cancellationToken);
        if (result.Outcome != PayrollOutcome.Success || result.Entry is null)
        {
            return this.PayrollProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    // ---------------------------------------------------------------- benefits

    [HttpPost("benefits")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitRowView>> CreateBenefit(
        [FromBody] ApiCreateBenefitRequest request,
        CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitResult result = await service.CreateAsync(
            request.PeriodId,
            request.Name,
            request.Amount,
            request.Headcount,
            request.Frequency,
            request.Kind,
            request.Budget,
            cancellationToken);
        if (result.Outcome != BenefitOutcome.Success || result.Item is null)
        {
            return this.BenefitProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Item));
    }

    [HttpPut("benefits/{benefitId:long}")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitRowView>> UpdateBenefit(
        long benefitId,
        [FromBody] ApiBenefitRequest request,
        CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitResult result = await service.UpdateAsync(
            benefitId,
            request.Name,
            request.Amount,
            request.Headcount,
            request.Frequency,
            request.Kind,
            request.Budget,
            cancellationToken);
        if (result.Outcome != BenefitOutcome.Success || result.Item is null)
        {
            return this.BenefitProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Item));
    }

    // ---------------------------------------------------------------- benefit levels (T4-01/T4-04)

    [HttpPost("benefit-levels")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitLevelView>> CreateBenefitLevel(
        [FromBody] ApiSaveBenefitLevelRequest request,
        CancellationToken cancellationToken)
    {
        IBenefitLevelService? service = this.services.GetService<IBenefitLevelService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitLevelResult result = await service.CreateAsync(request.Name, request.Order, cancellationToken);
        if (result.Outcome != BenefitLevelOutcome.Success || result.Level is null)
        {
            return this.BenefitLevelProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Level));
    }

    [HttpPut("benefit-levels/{levelId:long}")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitLevelView>> UpdateBenefitLevel(
        long levelId,
        [FromBody] ApiSaveBenefitLevelRequest request,
        CancellationToken cancellationToken)
    {
        IBenefitLevelService? service = this.services.GetService<IBenefitLevelService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitLevelResult result = await service.UpdateAsync(levelId, request.Name, request.Order, cancellationToken);
        if (result.Outcome != BenefitLevelOutcome.Success || result.Level is null)
        {
            return this.BenefitLevelProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Level));
    }

    [HttpPost("benefit-levels/{levelId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitLevelView>> DeactivateBenefitLevel(
        long levelId,
        CancellationToken cancellationToken)
    {
        IBenefitLevelService? service = this.services.GetService<IBenefitLevelService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitLevelResult result = await service.DeactivateAsync(levelId, cancellationToken);
        if (result.Outcome != BenefitLevelOutcome.Success || result.Level is null)
        {
            return this.BenefitLevelProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Level));
    }

    [HttpPost("benefit-levels/{levelId:long}/reactivate")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitLevelView>> ReactivateBenefitLevel(
        long levelId,
        CancellationToken cancellationToken)
    {
        IBenefitLevelService? service = this.services.GetService<IBenefitLevelService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitLevelResult result = await service.ReactivateAsync(levelId, cancellationToken);
        if (result.Outcome != BenefitLevelOutcome.Success || result.Level is null)
        {
            return this.BenefitLevelProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Level));
    }

    /// <summary>T4-04: replaces the benefit's level set; a closed period rejects the change.</summary>
    [HttpPut("benefits/{benefitId:long}/levels")]
    [Authorize(Policy = AuthorizationPolicies.BenefitsManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiBenefitRowView>> SetBenefitLevels(
        long benefitId,
        [FromBody] ApiSetBenefitLevelsRequest request,
        CancellationToken cancellationToken)
    {
        IBenefitService? service = this.services.GetService<IBenefitService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitResult result = await service.SetLevelsAsync(benefitId, request.LevelIds, cancellationToken);
        if (result.Outcome != BenefitOutcome.Success || result.Item is null)
        {
            return this.BenefitProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Item));
    }

    // ---------------------------------------------------------------- performance

    [HttpPost("performance")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceRowView>> CreatePerformanceEvaluation(
        [FromBody] ApiCreatePerformanceEvaluationRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.CreateAsync(
            request.PeriodId,
            request.PayrollEntryId,
            request.Objectives
                .Select(objective => new IPerformanceEvaluationService.ObjectiveInput(
                    objective.Name,
                    objective.Weight,
                    objective.TaskDescriptions))
                .ToArray(),
            request.Competencies
                .Select(competency => new IPerformanceEvaluationService.CompetencyInput(competency.Name, competency.Weight))
                .ToArray(),
            cancellationToken);
        if (result.Outcome != PerformanceOutcome.Success || result.Evaluation is null)
        {
            return this.PerformanceProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Evaluation));
    }

    [HttpPost("performance/{evaluationId:long}/tasks/{taskId:long}/rating")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceRowView>> RateTask(
        long evaluationId,
        long taskId,
        [FromBody] ApiRateTaskRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.RateTaskAsync(evaluationId, taskId, request.Quality, cancellationToken);
        if (result.Outcome != PerformanceOutcome.Success || result.Evaluation is null)
        {
            return this.PerformanceProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Evaluation));
    }

    [HttpPost("performance/{evaluationId:long}/competencies/{competencyId:long}/rating")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceRowView>> RateCompetency(
        long evaluationId,
        long competencyId,
        [FromBody] ApiRateCompetencyRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.RateCompetencyAsync(evaluationId, competencyId, request.Rango, cancellationToken);
        if (result.Outcome != PerformanceOutcome.Success || result.Evaluation is null)
        {
            return this.PerformanceProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Evaluation));
    }

    /// <summary>DES-1/DES-2: recomputes the scores server-side and locks the evaluation.</summary>
    [HttpPost("performance/{evaluationId:long}/finalize")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceRowView>> FinalizeEvaluation(
        long evaluationId,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.FinalizeAsync(evaluationId, cancellationToken);
        if (result.Outcome != PerformanceOutcome.Success || result.Evaluation is null)
        {
            return this.PerformanceProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Evaluation));
    }

    /// <summary>H-04: adds an objective to a draft evaluation (legacy <c>addObjetivo</c>).</summary>
    [HttpPost("performance/{evaluationId:long}/objectives")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> AddPerformanceObjective(
        long evaluationId,
        [FromBody] ApiSaveObjectiveRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.AddObjectiveAsync(
            evaluationId, request.Name, request.Weight, cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    /// <summary>H-04: edits an objective's name and weight (legacy <c>editObjetivo</c>).</summary>
    [HttpPut("performance/{evaluationId:long}/objectives/{objectiveId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> UpdatePerformanceObjective(
        long evaluationId,
        long objectiveId,
        [FromBody] ApiSaveObjectiveRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.UpdateObjectiveAsync(
            evaluationId, objectiveId, request.Name, request.Weight, cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    /// <summary>H-04: deletes an objective and its tasks (legacy <c>deleteObjetivo</c>).</summary>
    [HttpDelete("performance/{evaluationId:long}/objectives/{objectiveId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> DeletePerformanceObjective(
        long evaluationId,
        long objectiveId,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.DeleteObjectiveAsync(evaluationId, objectiveId, cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    /// <summary>H-04: adds a task with its planned dates (legacy <c>addTarea</c>).</summary>
    [HttpPost("performance/{evaluationId:long}/objectives/{objectiveId:long}/tasks")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> AddPerformanceTask(
        long evaluationId,
        long objectiveId,
        [FromBody] ApiAddTaskRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.AddTaskAsync(
            evaluationId, objectiveId, request.Description, request.StartDate, request.DueDate, cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    /// <summary>H-04: edits the legacy task fields and the three dated reviews (legacy <c>editTarea</c>).</summary>
    [HttpPut("performance/{evaluationId:long}/tasks/{taskId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> UpdatePerformanceTask(
        long evaluationId,
        long taskId,
        [FromBody] ApiUpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.UpdateTaskAsync(
            evaluationId,
            taskId,
            new IPerformanceEvaluationService.TaskDetailsInput(
                request.Description,
                request.StartDate,
                request.DueDate,
                request.AchievedPercent,
                request.EvaluatedOpinion,
                request.SupervisorOpinion,
                request.ImprovementPlan),
            request.Revisions
                .Select(revision => new IPerformanceEvaluationService.TaskRevisionInput(
                    revision.Sequence, revision.ReviewDate, revision.Comment))
                .ToArray(),
            cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    /// <summary>H-04: deletes a task and its reviews (legacy <c>deleteTarea</c>).</summary>
    [HttpDelete("performance/{evaluationId:long}/tasks/{taskId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PerformanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ApiPerformanceDetailView>> DeletePerformanceTask(
        long evaluationId,
        long taskId,
        CancellationToken cancellationToken)
    {
        IPerformanceEvaluationService? service = this.services.GetService<IPerformanceEvaluationService>();
        if (service is null) return this.ServiceUnavailable();

        PerformanceResult result = await service.DeleteTaskAsync(evaluationId, taskId, cancellationToken);
        return this.PerformanceDetailResult(result);
    }

    // ---------------------------------------------------------------- projections

    private static ApiDepartmentCommandView ToView(DepartmentAdminView department) =>
        new(department.Id, department.Name, department.Category.ToString(), department.IsActive);

    private static ApiJobCommandView ToView(JobAdminView job) =>
        new(
            job.Id,
            job.DepartmentId,
            job.DepartmentName,
            job.Name,
            job.Category.ToString(),
            job.Score,
            job.Grade,
            job.IsActive);

    private static ApiJobDescriptionCommandView ToView(JobDescriptionView description) =>
        new(description.JobId, description.Status.ToString(), description.Items.Count);

    private static ApiValuationCommandView ToView(JobValuationView valuation) =>
        new(
            valuation.Id,
            valuation.JobRoleId,
            valuation.CanonicalScore ?? valuation.DirectScore,
            valuation.Grade,
            valuation.Provenance.ToString(),
            valuation.GradeStatus.ToString(),
            valuation.IsStale);

    private static ApiPeriodView ToView(PeriodView period) =>
        new(period.Id, period.Name, period.Kind.ToString(), period.Status.ToString(), period.StartDate, period.EndDate);

    private static ApiPayrollEntryView ToView(PayrollEntryView entry) =>
        new(
            entry.Id,
            entry.PeriodId,
            entry.PeriodName,
            entry.JobName,
            entry.DepartmentName,
            entry.BaseSalary,
            entry.MonthlySalary,
            entry.AnnualPackage,
            entry.ForeignCurrencyMonthly,
            entry.Factor,
            entry.FactorOutOfRange,
            entry.TenureYears,
            entry.IsActive);

    private static ApiBenefitRowView ToView(BenefitView benefit) =>
        new(
            benefit.Id,
            benefit.PeriodId,
            benefit.PeriodName,
            benefit.Name,
            benefit.Amount,
            benefit.Headcount,
            benefit.Frequency.ToString(),
            benefit.Kind.ToString(),
            benefit.Budget,
            benefit.Total,
            benefit.Difference,
            benefit.Levels.Select(level => new ApiBenefitLevelView(
                level.Id, level.Name, level.Order, level.IsActive)).ToArray());

    private static ApiBenefitLevelView ToView(BenefitLevelView level) =>
        new(level.Id, level.Name, level.Order, level.IsActive);

    private static ApiPerformanceRowView ToView(PerformanceEvaluationView evaluation) =>
        new(
            evaluation.Id,
            evaluation.PeriodId,
            evaluation.PeriodName,
            evaluation.Status,
            evaluation.ObjectiveScore,
            evaluation.CompetencyScore,
            evaluation.SalaryBaseSnapshot,
            evaluation.CategoryLabel,
            evaluation.FinalizedAtUtc);

    // ---------------------------------------------------------------- problems

    private bool TryGetActorId(out long actorUserId)
    {
        return long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out actorUserId);
    }

    private ObjectResult ActorProblem() =>
        this.Problem(
            StatusCodes.Status403Forbidden,
            "Actor no válido",
            "La sesión no identifica a un usuario válido para esta operación.",
            "invalid_actor");

    private ObjectResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private ActionResult<ApiDepartmentCommandView> DepartmentProblem(DepartmentAdminOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                DepartmentAdminOutcome.NotFound => (StatusCodes.Status404NotFound, "Departamento no encontrado", "El departamento no existe en el tenant activo."),
                DepartmentAdminOutcome.DuplicateName => (StatusCodes.Status409Conflict, "Nombre duplicado", "Ya existe un departamento con ese nombre en la categoría."),
                DepartmentAdminOutcome.InvalidName => (StatusCodes.Status400BadRequest, "Nombre no válido", "El nombre del departamento no es válido."),
                DepartmentAdminOutcome.InUse => (StatusCodes.Status409Conflict, "Departamento en uso", "El departamento tiene accesos o cargos asociados y no puede desactivarse."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "department_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiJobCommandView> JobProblem(JobAdminOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                JobAdminOutcome.NotFound => (StatusCodes.Status404NotFound, "Cargo no encontrado", "El cargo no existe en el tenant activo."),
                JobAdminOutcome.DuplicateName => (StatusCodes.Status409Conflict, "Nombre duplicado", "Ya existe un cargo con ese nombre en el departamento."),
                JobAdminOutcome.InvalidName => (StatusCodes.Status400BadRequest, "Nombre no válido", "El nombre del cargo no es válido."),
                JobAdminOutcome.InvalidScore => (StatusCodes.Status400BadRequest, "Puntaje no válido", "El puntaje debe estar entre 0 y 1000."),
                JobAdminOutcome.InvalidGrade => (StatusCodes.Status400BadRequest, "Grado no válido", "El grado indicado no es válido."),
                JobAdminOutcome.DepartmentMismatch => (StatusCodes.Status400BadRequest, "Categoría incompatible", "La categoría del cargo no coincide con la del departamento."),
                JobAdminOutcome.DepartmentInactive => (StatusCodes.Status409Conflict, "Departamento inactivo", "El departamento está inactivo y no admite cargos nuevos."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "job_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiJobDescriptionCommandView> DescriptionProblem(JobDescriptionOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                JobDescriptionOutcome.JobNotFound => (StatusCodes.Status404NotFound, "Cargo no encontrado", "El cargo no existe en el tenant activo."),
                JobDescriptionOutcome.InvalidSection => (StatusCodes.Status400BadRequest, "Sección no válida", "La sección indicada no es válida para la categoría del cargo."),
                JobDescriptionOutcome.InvalidText => (StatusCodes.Status400BadRequest, "Texto no válido", "Alguna descripción no es válida."),
                JobDescriptionOutcome.TooManyItems => (StatusCodes.Status400BadRequest, "Demasiados elementos", "La sección supera el número máximo de elementos."),
                JobDescriptionOutcome.MissingRequired => (StatusCodes.Status409Conflict, "Secciones incompletas", "Faltan secciones obligatorias para completar la descripción."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "description_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiJobHierarchyCommandView> HierarchyProblem(JobHierarchyOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                JobHierarchyOutcome.JobNotFound => (StatusCodes.Status404NotFound, "Cargo no encontrado", "El cargo no existe en el tenant activo."),
                JobHierarchyOutcome.ParentNotFound => (StatusCodes.Status404NotFound, "Cargo superior no encontrado", "El cargo superior indicado no existe en el tenant activo."),
                JobHierarchyOutcome.SelfReference => (StatusCodes.Status400BadRequest, "Línea no válida", "Un cargo no puede reportarse a sí mismo."),
                JobHierarchyOutcome.CycleDetected => (StatusCodes.Status400BadRequest, "Ciclo detectado", "La línea de reporte generaría un ciclo."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "hierarchy_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiValuationCommandView> ValuationProblem(ValuationSaveResult result) =>
        this.ProblemFor(
            result.Outcome switch
            {
                ValuationSaveOutcome.JobNotFound => (StatusCodes.Status404NotFound, "Cargo no encontrado", "El cargo no existe en el tenant activo."),
                ValuationSaveOutcome.CompanyMissing => (StatusCodes.Status409Conflict, "Empresa no configurada", "La empresa del tenant no está configurada."),
                ValuationSaveOutcome.ScaleMissing => (StatusCodes.Status409Conflict, "Escala no configurada", "La escala salarial de la categoría no está configurada."),
                ValuationSaveOutcome.InvalidFactors => (StatusCodes.Status400BadRequest, "Factores no válidos", JoinValidationErrors(result)),
                ValuationSaveOutcome.InvalidScore => (StatusCodes.Status400BadRequest, "Puntaje no válido", "El puntaje directo debe estar entre 0 y 1000."),
                ValuationSaveOutcome.InvalidActor => (StatusCodes.Status403Forbidden, "Actor no válido", "El usuario no pertenece a la empresa."),
                ValuationSaveOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                ValuationSaveOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo guardar la valoración."),
            },
            "valuation_" + result.Outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiSalaryBandView> SalaryBandProblem(SalaryBandOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                SalaryBandOutcome.NotFound => (StatusCodes.Status409Conflict, "Empresa no configurada", "La empresa del tenant no está configurada."),
                SalaryBandOutcome.ScaleMissing => (StatusCodes.Status409Conflict, "Escala no configurada", "La escala salarial de la categoría no tiene grados configurados."),
                SalaryBandOutcome.InvalidParameters => (StatusCodes.Status400BadRequest, "Parámetros no válidos", "El mínimo debe ser mayor que cero y los porcentajes no pueden ser negativos."),
                SalaryBandOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                SalaryBandOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                SalaryBandOutcome.InvalidActor => (StatusCodes.Status403Forbidden, "Actor no válido", "La sesión no identifica a un usuario válido para esta operación."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudieron guardar los parámetros de bandas."),
            },
            "salary_bands_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiCompensationResultView> ResultProblem(CompensationResultOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                CompensationResultOutcome.PeriodNotFound => (StatusCodes.Status404NotFound, "Periodo no encontrado", "El periodo no existe en el tenant activo."),
                CompensationResultOutcome.InvalidInput => (StatusCodes.Status400BadRequest, "Insumos no válidos", "Las ventas y el presupuesto no pueden ser negativos."),
                CompensationResultOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                CompensationResultOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudieron guardar los insumos de resultados."),
            },
            "results_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiPeriodView> PeriodProblem(PeriodOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                PeriodOutcome.NotFound => (StatusCodes.Status404NotFound, "Periodo no encontrado", "El periodo no existe en el tenant activo."),
                PeriodOutcome.InvalidRange => (StatusCodes.Status400BadRequest, "Rango no válido", "La fecha final debe ser posterior a la inicial."),
                PeriodOutcome.DuplicateName => (StatusCodes.Status409Conflict, "Nombre duplicado", "Ya existe un periodo con ese nombre y tipo."),
                PeriodOutcome.Overlap => (StatusCodes.Status409Conflict, "Solapamiento", "El periodo se solapa con otro del mismo tipo."),
                PeriodOutcome.AlreadyClosed => (StatusCodes.Status409Conflict, "Periodo cerrado", "El periodo ya está cerrado."),
                PeriodOutcome.AlreadyOpen => (StatusCodes.Status409Conflict, "Periodo abierto", "El periodo ya está abierto."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "period_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiPayrollEntryView> PayrollProblem(PayrollOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                PayrollOutcome.PeriodNotFound => (StatusCodes.Status404NotFound, "Periodo no encontrado", "El periodo no existe en el tenant activo."),
                PayrollOutcome.JobNotFound => (StatusCodes.Status404NotFound, "Cargo no encontrado", "El cargo no existe en el tenant activo."),
                PayrollOutcome.PeriodClosed => (StatusCodes.Status409Conflict, "Periodo cerrado", "El periodo está cerrado y no admite cambios."),
                PayrollOutcome.InvalidPeriodKind => (StatusCodes.Status400BadRequest, "Periodo no válido", "La entrada de nómina debe pertenecer a un periodo de nómina."),
                PayrollOutcome.EntryInactive => (StatusCodes.Status409Conflict, "Entrada inactiva", "La entrada está desactivada; reactívela antes de editarla."),
                PayrollOutcome.EntryNotFound => (StatusCodes.Status404NotFound, "Entrada no encontrada", "La entrada de nómina no existe en el tenant activo."),
                PayrollOutcome.InvalidAmounts => (StatusCodes.Status400BadRequest, "Montos no válidos", "El salario mensual debe ser mayor que cero y no superar el paquete anual."),
                PayrollOutcome.DuplicateEntry => (StatusCodes.Status409Conflict, "Entrada duplicada", "El cargo ya tiene una entrada en este periodo."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "payroll_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiBenefitRowView> BenefitProblem(BenefitOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                BenefitOutcome.PeriodNotFound => (StatusCodes.Status404NotFound, "Periodo no encontrado", "El periodo no existe en el tenant activo."),
                BenefitOutcome.NotFound => (StatusCodes.Status404NotFound, "Beneficio no encontrado", "El beneficio no existe en el tenant activo."),
                BenefitOutcome.InvalidInput => (StatusCodes.Status400BadRequest, "Datos no válidos", "Los datos del beneficio no son válidos."),
                BenefitOutcome.PeriodClosed => (StatusCodes.Status409Conflict, "Periodo cerrado", "El periodo está cerrado y no admite cambios."),
                BenefitOutcome.LevelNotFound => (StatusCodes.Status404NotFound, "Nivel no encontrado", "El nivel no existe en el tenant activo."),
                BenefitOutcome.LevelInactive => (StatusCodes.Status409Conflict, "Nivel inactivo", "Un nivel inactivo no puede recibir nuevas asignaciones."),
                BenefitOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                BenefitOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "benefit_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiBenefitLevelView> BenefitLevelProblem(BenefitLevelOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                BenefitLevelOutcome.NotFound => (StatusCodes.Status404NotFound, "Nivel no encontrado", "El nivel no existe en el tenant activo."),
                BenefitLevelOutcome.InvalidInput => (StatusCodes.Status400BadRequest, "Datos no válidos", "El nombre y el orden del nivel no son válidos."),
                BenefitLevelOutcome.DuplicateName => (StatusCodes.Status409Conflict, "Nombre duplicado", "Ya existe un nivel con ese nombre en el tenant."),
                BenefitLevelOutcome.DuplicateOrder => (StatusCodes.Status409Conflict, "Orden duplicado", "Ya existe un nivel con ese orden en el tenant."),
                BenefitLevelOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                BenefitLevelOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "benefit_level_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiPerformanceRowView> PerformanceProblem(PerformanceOutcome outcome) =>
        this.ProblemFor(
            PerformanceProblemData(outcome),
            "performance_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiPerformanceDetailView> PerformanceDetailProblem(PerformanceOutcome outcome) =>
        this.ProblemFor(
            PerformanceProblemData(outcome),
            "performance_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiPerformanceDetailView> PerformanceDetailResult(PerformanceResult result)
    {
        if (result.Outcome != PerformanceOutcome.Success || result.Evaluation is null)
        {
            return this.PerformanceDetailProblem(result.Outcome);
        }

        return this.Ok(ApiDomainProjections.PerformanceDetail(result.Evaluation));
    }

    private static (int Status, string Title, string Detail) PerformanceProblemData(PerformanceOutcome outcome) =>
        outcome switch
        {
            PerformanceOutcome.NotFound => (StatusCodes.Status404NotFound, "Evaluación no encontrada", "La evaluación no existe en el tenant activo."),
            PerformanceOutcome.PeriodNotFound => (StatusCodes.Status404NotFound, "Periodo no encontrado", "El periodo no existe en el tenant activo."),
            PerformanceOutcome.PayrollEntryNotFound => (StatusCodes.Status404NotFound, "Entrada de nómina no encontrada", "La entrada de nómina no existe en el tenant activo."),
            PerformanceOutcome.PeriodClosed => (StatusCodes.Status409Conflict, "Periodo cerrado", "El periodo está cerrado y no admite cambios."),
            PerformanceOutcome.EvaluationAlreadyExists => (StatusCodes.Status409Conflict, "Evaluación duplicada", "Ya existe una evaluación para esa entrada y periodo."),
            PerformanceOutcome.EvaluationFinalized => (StatusCodes.Status409Conflict, "Evaluación finalizada", "La evaluación está finalizada y bloqueada."),
            PerformanceOutcome.UnratedTasks => (StatusCodes.Status409Conflict, "Tareas sin valorar", "Todas las tareas deben estar valoradas antes de finalizar."),
            PerformanceOutcome.ObjectiveWeightsInvalid => (StatusCodes.Status400BadRequest, "Pesos no válidos", "Los pesos de los objetivos deben sumar 200."),
            PerformanceOutcome.CompetencyWeightsInvalid => (StatusCodes.Status400BadRequest, "Pesos no válidos", "Los pesos de las competencias deben sumar 200."),
            PerformanceOutcome.TooManyObjectives => (StatusCodes.Status400BadRequest, "Demasiados objetivos", "Se superó el número máximo de objetivos."),
            PerformanceOutcome.TooManyCompetencies => (StatusCodes.Status400BadRequest, "Demasiadas competencias", "Se superó el número máximo de competencias."),
            PerformanceOutcome.ScoreOutOfRange => (StatusCodes.Status400BadRequest, "Valoración fuera de rango", "La valoración debe estar entre 1 y 5."),
            PerformanceOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
            PerformanceOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
            _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
        };

    private ObjectResult ProblemFor((int Status, string Title, string Detail) problem, string code)
    {
        return this.Problem(problem.Status, problem.Title, problem.Detail, code);
    }

    private ObjectResult Problem(int status, string title, string detail, string code)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
        };
        problem.Extensions["code"] = code;
        return this.StatusCode(status, problem);
    }
    /// <summary>
    /// Factor validation messages are field names from the closed factor catalog, never user
    /// input: they are safe to return and help the form mark the offending field.
    /// </summary>
    private static string JoinValidationErrors(ValuationSaveResult result)
    {
        if (result.Errors is null || result.Errors.Count == 0)
        {
            return "Los factores no son válidos para la categoría del cargo.";
        }

        return "Factores no válidos: " + string.Join(", ", result.Errors.Select(error => $"{error.Factor} ({error.Code})"));
    }
}