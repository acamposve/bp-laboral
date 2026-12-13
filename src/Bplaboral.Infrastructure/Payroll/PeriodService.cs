using Bplaboral.Application.Departments;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// Tenant-scoped period service. Every query carries an explicit <c>TenantId ==</c>
/// predicate; overlaps and duplicate names are rejected (PER-4); reopening is admin-only
/// (PER-2) — the controller enforces the policy, this service records the action.
/// </summary>
public sealed class PeriodService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    ICurrentUserAccessor currentUserAccessor,
    TimeProvider timeProvider) : IPeriodService
{
    public async Task<IReadOnlyList<PeriodResult>> ListAsync(PeriodKind kind, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        List<Period> periods = await context.Periods
            .IgnoreQueryFilters()
            .Where(candidate => candidate.TenantId == tenantId && candidate.Kind == kind)
            .OrderByDescending(candidate => candidate.StartDate)
            .ToListAsync(cancellationToken);
        return [.. periods.Select(candidate => new PeriodResult(PeriodOutcome.Success, ToView(candidate)))];
    }

    public async Task<PeriodResult> CreateAsync(PeriodKind kind, string name, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        if (!Enum.IsDefined(kind) || endDate < startDate)
        {
            return new PeriodResult(PeriodOutcome.InvalidRange);
        }

        string normalizedName = Period.Normalize(name);
        bool duplicate = await context.Periods
            .IgnoreQueryFilters()
            .AnyAsync(candidate => candidate.TenantId == tenantId
                && candidate.Kind == kind
                && candidate.NormalizedName == normalizedName, cancellationToken);
        if (duplicate)
        {
            return new PeriodResult(PeriodOutcome.DuplicateName);
        }

        // PER-4: reject overlaps with same-kind periods.
        List<Period> sameKind = await context.Periods
            .IgnoreQueryFilters()
            .Where(candidate => candidate.TenantId == tenantId && candidate.Kind == kind)
            .ToListAsync(cancellationToken);
        if (sameKind.Any(existing => Period.Overlaps(kind, startDate, endDate, existing.StartDate, existing.EndDate)))
        {
            return new PeriodResult(PeriodOutcome.Overlap);
        }

        Period created = Period.Create(tenantId, kind, name, startDate, endDate, timeProvider.GetUtcNow());
        context.Periods.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        return new PeriodResult(PeriodOutcome.Success, ToView(created));
    }

    public async Task<PeriodResult> CloseAsync(long periodId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PeriodResult(PeriodOutcome.NotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            return new PeriodResult(PeriodOutcome.AlreadyClosed);
        }

        PeriodStatus previous = period.Status;
        period.Close();
        context.PeriodAudits.Add(PeriodAudit.Create(
            tenantId,
            period.Id,
            PeriodAuditAction.Closed,
            currentUserAccessor.UserId,
            previous,
            period.Status,
            timeProvider.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
        return new PeriodResult(PeriodOutcome.Success, ToView(period));
    }

    public async Task<PeriodResult> ReopenAsync(long periodId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PeriodResult(PeriodOutcome.NotFound);
        }

        if (period.Status == PeriodStatus.Open)
        {
            return new PeriodResult(PeriodOutcome.AlreadyOpen);
        }

        PeriodStatus previous = period.Status;
        period.Reopen();
        context.PeriodAudits.Add(PeriodAudit.Create(
            tenantId,
            period.Id,
            PeriodAuditAction.Reopened,
            currentUserAccessor.UserId,
            previous,
            period.Status,
            timeProvider.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
        return new PeriodResult(PeriodOutcome.Success, ToView(period));
    }

    public async Task<PeriodAuditResult> ListAuditsAsync(long periodId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PeriodAuditResult(PeriodOutcome.NotFound, []);
        }

        List<PeriodAuditView> audits = await context.PeriodAudits
            .IgnoreQueryFilters()
            .Where(audit => audit.TenantId == tenantId && audit.PeriodId == periodId)
            .OrderBy(audit => audit.CreatedAtUtc)
            .ThenBy(audit => audit.Id)
            .Select(audit => new PeriodAuditView(
                audit.Id,
                audit.PeriodId,
                audit.Action,
                audit.ActorUserId,
                audit.PreviousStatus,
                audit.NewStatus,
                audit.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new PeriodAuditResult(PeriodOutcome.Success, audits);
    }

    private static PeriodView ToView(Period period) =>
        new(period.Id, period.Name, period.Kind, period.Status, period.StartDate, period.EndDate);
}