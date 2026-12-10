using System.Globalization;
using System.Text.Json;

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
/// T2-09/T2-10 detailed/direct valuation save. Score is always recomputed or explicitly direct;
/// grade comes from the company/category scale; acreditacion is independent; legacy job copies
/// are not overwritten.
/// </summary>
public sealed class ValuationDetailService : IValuationDetailService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public ValuationDetailService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<JobValuationView?> GetLatestAsync(long jobRoleId, CancellationToken cancellationToken = default)
    {
        long? tenantId = this.ResolveTenant();
        if (tenantId is null)
        {
            return null;
        }

        JobValuation? valuation = await this.context.JobValuations
            .IgnoreQueryFilters()
            .Where(row => row.TenantId == tenantId && row.JobRoleId == jobRoleId)
            .OrderByDescending(row => row.CreatedAt)
            .ThenByDescending(row => row.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (valuation is null)
        {
            return null;
        }

        ScaleContext? currentScale = await this.LoadScaleContextAsync(valuation.CompanyId, valuation.Category, cancellationToken);
        bool gradeChanged = false;
        if (currentScale is not null)
        {
            int? score = valuation.CanonicalScore ?? valuation.DirectScore;
            GradeDerivationResult currentGrade = GradeDerivationService.Derive(
                score,
                valuation.Category,
                currentScale.Scale,
                valuation.CanonicalScore is not null ? GradeScoreSource.CanonicalScore : GradeScoreSource.DirectScore);
            gradeChanged = !string.Equals(valuation.Grade, currentGrade.Grade, StringComparison.Ordinal);
        }

        bool isStale = currentScale is null
            || currentScale.Version != valuation.ScaleVersion
            || gradeChanged;
        return ToView(valuation, isStale, gradeChanged);
    }

    public async Task<ValuationSaveResult> SaveDetailedAsync(
        long jobRoleId,
        IReadOnlyDictionary<string, int?> factors,
        bool acreditacion,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, ValuationSaveResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new ValuationSaveResult(ValuationSaveOutcome.NotAuthenticated);
        }

        JobRole? job = await this.LoadJobAsync(jobRoleId, tenantId.Value, cancellationToken);
        if (job is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.JobNotFound);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidActor);
        }

        Company? company = await this.LoadCompanyAsync(tenantId.Value, cancellationToken);
        if (company is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.CompanyMissing);
        }

        ValuationCategory category = ToValuationCategory(job.Category);
        ScaleContext? scaleContext = await this.LoadScaleContextAsync(company.Id, category, cancellationToken);
        if (scaleContext is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.ScaleMissing);
        }

        GradeScale scale = scaleContext.Scale;
        ValuationScoreResult score = ValuationScoreService.Calculate(category, factors);
        if (!score.IsValid || score.Score is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidFactors, Errors: score.Errors);
        }

        GradeDerivationResult grade = GradeDerivationService.Derive(
            score.Score,
            category,
            scale,
            GradeScoreSource.CanonicalScore);
        string factorsJson = JsonSerializer.Serialize(
            factors.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
        JobValuation valuation = JobValuation.CreateDetailed(
            tenantId.Value,
            company.Id,
            job.Id,
            category,
            score.Score.Value,
            grade.Grade,
            grade.Status,
            factorsJson,
            acreditacion,
            actor.Id,
            this.timeProvider.GetUtcNow(),
            scaleContext.Version);
        this.context.JobValuations.Add(valuation);
        await this.context.SaveChangesAsync(cancellationToken);
        return new ValuationSaveResult(ValuationSaveOutcome.Success, ToView(valuation));
    }

    public async Task<ValuationSaveResult> SaveDirectAsync(
        long jobRoleId,
        int directScore,
        bool acreditacion,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (directScore is < 0 or > 1000)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidScore);
        }

        (long? tenantId, ValuationSaveResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new ValuationSaveResult(ValuationSaveOutcome.NotAuthenticated);
        }

        JobRole? job = await this.LoadJobAsync(jobRoleId, tenantId.Value, cancellationToken);
        if (job is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.JobNotFound);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidActor);
        }

        Company? company = await this.LoadCompanyAsync(tenantId.Value, cancellationToken);
        if (company is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.CompanyMissing);
        }

        ValuationCategory category = ToValuationCategory(job.Category);
        ScaleContext? scaleContext = await this.LoadScaleContextAsync(company.Id, category, cancellationToken);
        if (scaleContext is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.ScaleMissing);
        }

        GradeScale scale = scaleContext.Scale;
        GradeDerivationResult grade = GradeDerivationService.Derive(
            directScore,
            category,
            scale,
            GradeScoreSource.DirectScore);
        JobValuation valuation = JobValuation.CreateDirect(
            tenantId.Value,
            company.Id,
            job.Id,
            category,
            directScore,
            grade.Grade,
            grade.Status,
            acreditacion,
            actor.Id,
            this.timeProvider.GetUtcNow(),
            scaleContext.Version);
        this.context.JobValuations.Add(valuation);
        await this.context.SaveChangesAsync(cancellationToken);
        return new ValuationSaveResult(ValuationSaveOutcome.Success, ToView(valuation));
    }

    public async Task<ValuationSaveResult> RecalculateGradeAsync(
        long valuationId,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, ValuationSaveResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new ValuationSaveResult(ValuationSaveOutcome.NotAuthenticated);
        }

        JobValuation? previous = await this.context.JobValuations
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == valuationId && candidate.TenantId == tenantId,
                cancellationToken);
        if (previous is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.JobNotFound);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidActor);
        }

        int? score = previous.CanonicalScore ?? previous.DirectScore;
        if (score is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidScore);
        }

        ScaleContext? scaleContext = await this.LoadScaleContextAsync(previous.CompanyId, previous.Category, cancellationToken);
        if (scaleContext is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.ScaleMissing);
        }

        GradeScoreSource source = previous.CanonicalScore is not null
            ? GradeScoreSource.CanonicalScore
            : GradeScoreSource.DirectScore;
        GradeDerivationResult grade = GradeDerivationService.Derive(score, previous.Category, scaleContext.Scale, source);
        JobValuation recalculated = previous.Provenance == ValuationProvenance.Detailed
            ? JobValuation.CreateDetailed(
                previous.TenantId,
                previous.CompanyId,
                previous.JobRoleId,
                previous.Category,
                score.Value,
                grade.Grade,
                grade.Status,
                previous.FactorsJson ?? "{}",
                previous.Acreditacion,
                actor.Id,
                this.timeProvider.GetUtcNow(),
                scaleContext.Version,
                previous.Id)
            : JobValuation.CreateDirect(
                previous.TenantId,
                previous.CompanyId,
                previous.JobRoleId,
                previous.Category,
                score.Value,
                grade.Grade,
                grade.Status,
                previous.Acreditacion,
                actor.Id,
                this.timeProvider.GetUtcNow(),
                scaleContext.Version,
                previous.Id);
        this.context.JobValuations.Add(recalculated);
        await this.context.SaveChangesAsync(cancellationToken);
        return new ValuationSaveResult(ValuationSaveOutcome.Success, ToView(recalculated, isStale: false, gradeChanged: false));
    }

    public async Task<ValuationSaveResult> SaveIncompleteAsync(
        long jobRoleId,
        string reasonCode,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, ValuationSaveResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new ValuationSaveResult(ValuationSaveOutcome.NotAuthenticated);
        }

        JobRole? job = await this.LoadJobAsync(jobRoleId, tenantId.Value, cancellationToken);
        if (job is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.JobNotFound);
        }

        AppUser? actor = await this.LoadActorAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.InvalidActor);
        }

        Company? company = await this.LoadCompanyAsync(tenantId.Value, cancellationToken);
        if (company is null)
        {
            return new ValuationSaveResult(ValuationSaveOutcome.CompanyMissing);
        }

        JobValuation valuation = JobValuation.CreateIncomplete(
            tenantId.Value,
            company.Id,
            job.Id,
            ToValuationCategory(job.Category),
            reasonCode,
            actor.Id,
            this.timeProvider.GetUtcNow());
        this.context.JobValuations.Add(valuation);
        await this.context.SaveChangesAsync(cancellationToken);
        return new ValuationSaveResult(ValuationSaveOutcome.Success, ToView(valuation));
    }

    private (long? TenantId, ValuationSaveResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, new ValuationSaveResult(ValuationSaveOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, new ValuationSaveResult(ValuationSaveOutcome.ReferenceTenant));
        }

        return (current.TenantId, null);
    }

    private long? ResolveTenant() => this.Resolve().TenantId;

    private async Task<JobRole?> LoadJobAsync(long jobRoleId, long tenantId, CancellationToken cancellationToken)
    {
        return await this.context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                job => job.Id == jobRoleId && job.TenantId == tenantId,
                cancellationToken);
    }

    private async Task<AppUser?> LoadActorAsync(long actorUserId, long tenantId, CancellationToken cancellationToken)
    {
        AppUser? actor = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                user => user.Id == actorUserId && user.TenantId == tenantId,
                cancellationToken);
        return actor is { Status: UserStatus.Active } ? actor : null;
    }

    private async Task<Company?> LoadCompanyAsync(long tenantId, CancellationToken cancellationToken)
    {
        return await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(company => company.TenantId == tenantId, cancellationToken);
    }

    private sealed record ScaleContext(GradeScale Scale, uint Version);

    private async Task<ScaleContext?> LoadScaleContextAsync(long companyId, ValuationCategory category, CancellationToken cancellationToken)
    {
        ScaleCategory scaleCategory = category == ValuationCategory.Administrative
            ? ScaleCategory.Administrative
            : ScaleCategory.Plant;
        SalaryScale? scale = await this.context.SalaryScales
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.CompanyId == companyId && candidate.Category == scaleCategory,
                cancellationToken);
        if (scale is null)
        {
            return null;
        }

        SalaryScaleBand[] bands = await this.context.SalaryScaleBands
            .IgnoreQueryFilters()
            .Where(band => band.SalaryScaleId == scale.Id)
            .OrderBy(band => band.FromPoints)
            .ToArrayAsync(cancellationToken);
        if (bands.Length == 0)
        {
            return null;
        }

        GradeBand[] gradeBands = bands
            .Select((band, index) => new GradeBand(
                (index + 1).ToString(CultureInfo.InvariantCulture),
                band.FromPoints,
                band.ToPoints))
            .ToArray();
        uint version = this.context.Entry(scale).Property<uint>("xmin").CurrentValue;
        return new ScaleContext(new GradeScale(category, gradeBands), version);
    }

    private static ValuationCategory ToValuationCategory(DepartmentCategory category)
    {
        return category == DepartmentCategory.Administrative
            ? ValuationCategory.Administrative
            : ValuationCategory.Workshop;
    }

    private static JobValuationView ToView(JobValuation valuation, bool isStale = false, bool gradeChanged = false)
    {
        return new JobValuationView(
            valuation.Id,
            valuation.JobRoleId,
            valuation.Category,
            valuation.CanonicalScore,
            valuation.DirectScore,
            valuation.Grade,
            valuation.GradeStatus,
            valuation.Provenance,
            valuation.Acreditacion,
            valuation.FactorsJson,
            valuation.ReasonCode,
            valuation.CreatedAt,
            valuation.ScaleVersion,
            isStale,
            gradeChanged,
            valuation.RecalculatedFromId);
    }
}