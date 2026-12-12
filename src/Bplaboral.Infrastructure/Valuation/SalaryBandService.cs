using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Valuation;

/// <summary>
/// BAN-1…BAN-7: explicit tenant/category parameters, exact decimal bands, annual projection,
/// and population from the whole company category (never the viewer's department scope).
/// </summary>
public sealed class SalaryBandService : ISalaryBandService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public SalaryBandService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<SalaryBandResult> GetAsync(
        ValuationCategory category,
        CancellationToken cancellationToken = default)
    {
        SalaryBandOutcome? error = this.Resolve(out long? tenantId);
        if (error is not null || tenantId is null)
        {
            return new SalaryBandResult(error ?? SalaryBandOutcome.NotAuthenticated);
        }

        Company? company = await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId, cancellationToken);
        if (company is null)
        {
            return new SalaryBandResult(SalaryBandOutcome.NotFound);
        }

        // No-tracking read: SetAsync answers with this result, and the parameters it just saved are
        // still tracked with the submitted decimal scale. Materializing from the database makes the
        // mutation answer identical to the read (numeric(18,2) amounts, numeric(18,4) rates).
        SalaryBandParameter? parameters = await this.context.SalaryBandParameters
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.TenantId == tenantId && candidate.Category == category,
                cancellationToken);
        if (parameters is null)
        {
            return new SalaryBandResult(SalaryBandOutcome.NotFound);
        }

        int gradeCount = await this.GetGradeCountAsync(company.Id, category, cancellationToken);
        if (gradeCount == 0)
        {
            return new SalaryBandResult(SalaryBandOutcome.ScaleMissing);
        }

        DepartmentCategory departmentCategory = category == ValuationCategory.Administrative
            ? DepartmentCategory.Administrative
            : DepartmentCategory.Workshop;
        int population = await this.context.JobRoles
            .IgnoreQueryFilters()
            .CountAsync(
                job => job.TenantId == tenantId
                    && job.Category == departmentCategory
                    && job.IsActive,
                cancellationToken);
        SalaryBandCalculation calculation = SalaryBandCalculator.Calculate(
            parameters.MinimumSalary,
            parameters.GrowthRate,
            parameters.ProgressionRate,
            parameters.AnnualMinimumSalary,
            parameters.AnnualGrowthRate,
            parameters.AnnualProgressionRate,
            gradeCount,
            population);
        return new SalaryBandResult(
            SalaryBandOutcome.Success,
            new SalaryBandParameterView(
                category,
                parameters.MinimumSalary,
                parameters.GrowthRate,
                parameters.ProgressionRate,
                parameters.AnnualMinimumSalary,
                parameters.AnnualGrowthRate,
                parameters.AnnualProgressionRate),
            calculation);
    }

    public async Task<SalaryBandResult> SetAsync(
        ValuationCategory category,
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        SalaryBandOutcome? error = this.Resolve(out long? tenantId);
        if (error is not null || tenantId is null)
        {
            return new SalaryBandResult(error ?? SalaryBandOutcome.NotAuthenticated);
        }

        // The audit trail needs a real, active actor inside the same tenant; a stale or foreign
        // identifier must not produce a row (T3-07).
        AppUser? actor = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == actorUserId, cancellationToken);
        if (actor is null || actor.TenantId != tenantId || actor.Status != UserStatus.Active)
        {
            return new SalaryBandResult(SalaryBandOutcome.InvalidActor);
        }

        if (minimumSalary <= 0m || growthRate < 0m || progressionRate < 0m
            || annualMinimumSalary <= 0m || annualGrowthRate < 0m || annualProgressionRate < 0m)
        {
            return new SalaryBandResult(SalaryBandOutcome.InvalidParameters);
        }

        Company? company = await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId, cancellationToken);
        if (company is null)
        {
            return new SalaryBandResult(SalaryBandOutcome.NotFound);
        }

        int gradeCount = await this.GetGradeCountAsync(company.Id, category, cancellationToken);
        if (gradeCount == 0)
        {
            return new SalaryBandResult(SalaryBandOutcome.ScaleMissing);
        }

        SalaryBandParameter? parameters = await this.context.SalaryBandParameters
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.TenantId == tenantId && candidate.Category == category,
                cancellationToken);
        DateTimeOffset now = this.timeProvider.GetUtcNow();
        SalaryBandAudit audit = SalaryBandAudit.Record(
            tenantId.Value,
            category,
            actor.Id,
            parameters,
            minimumSalary,
            growthRate,
            progressionRate,
            annualMinimumSalary,
            annualGrowthRate,
            annualProgressionRate,
            now);
        if (parameters is null)
        {
            parameters = SalaryBandParameter.Create(
                tenantId.Value,
                category,
                minimumSalary,
                growthRate,
                progressionRate,
                annualMinimumSalary,
                annualGrowthRate,
                annualProgressionRate,
                now);
            this.context.SalaryBandParameters.Add(parameters);
        }
        else
        {
            parameters.Update(
                minimumSalary,
                growthRate,
                progressionRate,
                annualMinimumSalary,
                annualGrowthRate,
                annualProgressionRate,
                now);
        }

        // Same SaveChanges as the parameter write: if the database rejects the mutation the
        // transaction rolls back and no audit row survives (T3-07).
        this.context.SalaryBandAudits.Add(audit);
        await this.context.SaveChangesAsync(cancellationToken);
        return await this.GetAsync(category, cancellationToken);
    }

    private async Task<int> GetGradeCountAsync(long companyId, ValuationCategory category, CancellationToken cancellationToken)
    {
        ScaleCategory scaleCategory = category == ValuationCategory.Administrative
            ? ScaleCategory.Administrative
            : ScaleCategory.Plant;
        long? scaleId = await this.context.SalaryScales
            .IgnoreQueryFilters()
            .Where(scale => scale.CompanyId == companyId && scale.Category == scaleCategory)
            .Select(scale => (long?)scale.Id)
            .SingleOrDefaultAsync(cancellationToken);
        return scaleId is null
            ? 0
            : await this.context.SalaryScaleBands
                .IgnoreQueryFilters()
                .CountAsync(band => band.SalaryScaleId == scaleId, cancellationToken);
    }

    private SalaryBandOutcome? Resolve(out long? tenantId)
    {
        tenantId = this.tenantContextAccessor.Current.TenantId;
        if (!this.tenantContextAccessor.Current.IsAuthenticated || tenantId is null)
        {
            return SalaryBandOutcome.NotAuthenticated;
        }

        if (this.tenantContextAccessor.Current.Kind != TenantKind.Customer || tenantId <= 0)
        {
            return SalaryBandOutcome.ReferenceTenant;
        }

        return null;
    }
}