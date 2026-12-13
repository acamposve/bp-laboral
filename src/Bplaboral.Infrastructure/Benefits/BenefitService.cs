using Bplaboral.Application.Benefits;
using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Benefits;

/// <summary>
/// BEN-1…BEN-6: tenant-scoped benefit rows. Totals/differences are computed on read; default
/// period is the most recent Benefit period by start date (BEN-5).
/// </summary>
public sealed class BenefitService : IBenefitService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly ICurrentUserAccessor currentUserAccessor;
    private readonly TimeProvider timeProvider;

    public BenefitService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        ICurrentUserAccessor currentUserAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.currentUserAccessor = currentUserAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<long?> GetDefaultPeriodIdAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return null;
        }

        return await this.context.Periods
            .IgnoreQueryFilters()
            .Where(period => period.TenantId == tenantId && period.Kind == PeriodKind.Benefit)
            .OrderByDescending(period => period.StartDate)
            .Select(period => (long?)period.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BenefitView>> ListAsync(long? periodId, CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return [];
        }

        periodId ??= await this.GetDefaultPeriodIdAsync(cancellationToken);
        if (periodId is null)
        {
            return [];
        }

        BenefitItem[] items = await this.context.Benefits
            .IgnoreQueryFilters()
            .Include(item => item.Period)
            .Where(item => item.TenantId == tenantId && item.PeriodId == periodId)
            .OrderBy(item => item.Name)
            .ToArrayAsync(cancellationToken);

        Dictionary<long, IReadOnlyList<BenefitLevelView>> levels = await this.LoadLevelsAsync(
            tenantId.Value,
            items.Select(item => item.Id).ToArray(),
            cancellationToken);

        return items
            .Select(item => ToView(item, levels.GetValueOrDefault(item.Id, [])))
            .ToArray();
    }

    public async Task<BenefitResult> CreateAsync(
        long periodId,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitResult(BenefitOutcome.NotAuthenticated);
        }

        Period? period = await this.LoadPeriodAsync(periodId, tenantId.Value, cancellationToken);
        if (period is null)
        {
            return new BenefitResult(BenefitOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            // H-10: closing a benefit period freezes its snapshot until an authorized reopen.
            return new BenefitResult(BenefitOutcome.PeriodClosed);
        }

        try
        {
            BenefitItem item = BenefitItem.Create(
                tenantId.Value,
                periodId,
                name,
                amount,
                headcount,
                frequency,
                kind,
                budget,
                this.timeProvider.GetUtcNow());
            this.context.Benefits.Add(item);
            await this.context.SaveChangesAsync(cancellationToken);
            // The response must carry the persisted numeric(18,2) representation, not the scale
            // of the submitted value (see PersistedResponseReader).
            BenefitItem persisted = await this.context.Benefits
                .ReadBackAsync(candidate => candidate.Id == item.Id && candidate.TenantId == tenantId, cancellationToken);
            return new BenefitResult(BenefitOutcome.Success, await this.ToViewAsync(persisted, tenantId.Value, cancellationToken));
        }
        catch (ArgumentException)
        {
            return new BenefitResult(BenefitOutcome.InvalidInput);
        }
    }

    public async Task<BenefitResult> UpdateAsync(
        long id,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitResult(BenefitOutcome.NotAuthenticated);
        }

        BenefitItem? item = await this.context.Benefits
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.TenantId == tenantId, cancellationToken);
        if (item is null)
        {
            return new BenefitResult(BenefitOutcome.NotFound);
        }

        Period? period = await this.LoadPeriodAsync(item.PeriodId, tenantId.Value, cancellationToken);
        if (period is null)
        {
            return new BenefitResult(BenefitOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            // H-10: closed-period rows are immutable through this service.
            return new BenefitResult(BenefitOutcome.PeriodClosed);
        }

        try
        {
            item.Update(name, amount, headcount, frequency, kind, budget, this.timeProvider.GetUtcNow());
            await this.context.SaveChangesAsync(cancellationToken);
            // Same reason as CreateAsync: answer with the stored representation.
            BenefitItem persisted = await this.context.Benefits
                .ReadBackAsync(candidate => candidate.Id == item.Id && candidate.TenantId == tenantId, cancellationToken);
            return new BenefitResult(BenefitOutcome.Success, await this.ToViewAsync(persisted, tenantId.Value, cancellationToken));
        }
        catch (ArgumentException)
        {
            return new BenefitResult(BenefitOutcome.InvalidInput);
        }
    }

    public async Task<BenefitResult> SetLevelsAsync(
        long benefitId,
        IReadOnlyList<long> levelIds,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitResult(BenefitOutcome.NotAuthenticated);
        }

        BenefitItem? item = await this.context.Benefits
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == benefitId && candidate.TenantId == tenantId, cancellationToken);
        if (item is null)
        {
            return new BenefitResult(BenefitOutcome.NotFound);
        }

        Period? period = await this.LoadPeriodAsync(item.PeriodId, tenantId.Value, cancellationToken);
        if (period is null)
        {
            return new BenefitResult(BenefitOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            // T4-04/H-10: a closed period freezes the assignment snapshot as well.
            return new BenefitResult(BenefitOutcome.PeriodClosed);
        }

        long[] requested = levelIds.Distinct().ToArray();
        if (requested.Length != levelIds.Count || requested.Any(id => id <= 0))
        {
            return new BenefitResult(BenefitOutcome.InvalidInput);
        }

        List<OrganizationalLevel> levels = await this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .Where(level => level.TenantId == tenantId && requested.Contains(level.Id))
            .ToListAsync(cancellationToken);
        if (levels.Count != requested.Length)
        {
            return new BenefitResult(BenefitOutcome.LevelNotFound);
        }

        if (levels.Any(level => !level.IsActive))
        {
            return new BenefitResult(BenefitOutcome.LevelInactive);
        }

        List<BenefitLevelAssignment> existing = await this.context.BenefitLevelAssignments
            .IgnoreQueryFilters()
            .Where(assignment => assignment.TenantId == tenantId && assignment.BenefitId == benefitId)
            .ToListAsync(cancellationToken);

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        foreach (BenefitLevelAssignment removed in existing.Where(assignment => !requested.Contains(assignment.LevelId)))
        {
            this.context.BenefitLevelAssignments.Remove(removed);
            this.context.BenefitLevelAudits.Add(BenefitLevelAudit.Create(
                tenantId.Value,
                benefitId,
                removed.LevelId,
                BenefitLevelAuditAction.Removed,
                this.currentUserAccessor.UserId,
                now));
        }

        foreach (long levelId in requested.Where(id => existing.All(assignment => assignment.LevelId != id)))
        {
            this.context.BenefitLevelAssignments.Add(
                BenefitLevelAssignment.Create(tenantId.Value, benefitId, levelId, now));
            this.context.BenefitLevelAudits.Add(BenefitLevelAudit.Create(
                tenantId.Value,
                benefitId,
                levelId,
                BenefitLevelAuditAction.Added,
                this.currentUserAccessor.UserId,
                now));
        }

        // One SaveChanges makes the replacement set and its audit trail atomic.
        await this.context.SaveChangesAsync(cancellationToken);
        return new BenefitResult(
            BenefitOutcome.Success,
            await this.ToViewAsync(item, tenantId.Value, cancellationToken));
    }

    private async Task<Dictionary<long, IReadOnlyList<BenefitLevelView>>> LoadLevelsAsync(
        long tenantId,
        long[] benefitIds,
        CancellationToken cancellationToken)
    {
        if (benefitIds.Length == 0)
        {
            return [];
        }

        var rows = await (from assignment in this.context.BenefitLevelAssignments.IgnoreQueryFilters()
                          join level in this.context.OrganizationalLevels.IgnoreQueryFilters()
                              on assignment.LevelId equals level.Id
                          where assignment.TenantId == tenantId
                              && level.TenantId == tenantId
                              && benefitIds.Contains(assignment.BenefitId)
                          orderby level.Order, level.Name
                          select new
                          {
                              assignment.BenefitId,
                              Level = new BenefitLevelView(level.Id, level.Name, level.Order, level.IsActive),
                          })
            .ToArrayAsync(cancellationToken);

        return rows
            .GroupBy(row => row.BenefitId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<BenefitLevelView>)group.Select(row => row.Level).ToArray());
    }

    private async Task<BenefitView> ToViewAsync(BenefitItem item, long tenantId, CancellationToken cancellationToken)
    {
        Dictionary<long, IReadOnlyList<BenefitLevelView>> levels = await this.LoadLevelsAsync(
            tenantId,
            [item.Id],
            cancellationToken);
        return ToView(item, levels.GetValueOrDefault(item.Id, []));
    }

    private async Task<Period?> LoadPeriodAsync(long periodId, long tenantId, CancellationToken cancellationToken)
    {
        return await this.context.Periods.IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                period => period.Id == periodId && period.TenantId == tenantId && period.Kind == PeriodKind.Benefit,
                cancellationToken);
    }

    private (long? TenantId, BenefitResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, new BenefitResult(BenefitOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, new BenefitResult(BenefitOutcome.ReferenceTenant));
        }

        return (current.TenantId, null);
    }

    private static BenefitView ToView(BenefitItem item, IReadOnlyList<BenefitLevelView> levels)
    {
        return new BenefitView(
            item.Id,
            item.PeriodId,
            item.Period != null ? item.Period.Name : string.Empty,
            item.Name,
            item.Amount,
            item.Headcount,
            item.Frequency,
            item.Kind,
            item.Budget,
            item.Total,
            item.Difference,
            levels);
    }
}