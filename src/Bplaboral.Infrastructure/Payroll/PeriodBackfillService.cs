using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// T3-13 / G-08 B: local-only synthetic backfill. The active tenant comes from the authenticated
/// context, reference/test tenants 83/0/1 are refused, and every query carries an explicit
/// <c>TenantId ==</c> predicate. The service creates/reuses <see cref="PeriodKind.Payroll"/>
/// periods only; it never reuses a benefit/evaluation period and never writes a payroll row.
/// </summary>
public sealed class PeriodBackfillService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    TimeProvider timeProvider) : IPeriodBackfillService
{
    public async Task<PeriodBackfillResult> BackfillAsync(
        IReadOnlyList<LegacyPayrollPeriodRow> rows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        ITenantContext current = tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is not long tenantId)
        {
            return new PeriodBackfillResult(PeriodBackfillOutcome.NotAuthenticated);
        }

        // A-003/D-06: reference/test tenants are evidence, never customer backfill targets.
        if (current.Kind != TenantKind.Customer || tenantId <= 0 || tenantId is 0 or 1 or 83)
        {
            return new PeriodBackfillResult(PeriodBackfillOutcome.ReferenceTenant);
        }

        Tenant? tenant = await context.Tenants
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken);
        if (tenant is not { Kind: TenantKind.Customer, IsActive: true })
        {
            return new PeriodBackfillResult(PeriodBackfillOutcome.ReferenceTenant);
        }

        if (rows.Count == 0)
        {
            return new PeriodBackfillResult(PeriodBackfillOutcome.EmptyInput);
        }

        ValidateRows(rows);

        var issues = new List<PeriodBackfillIssue>();
        var codeCounts = new SortedDictionary<int, int>();
        foreach (LegacyPayrollPeriodRow row in rows)
        {
            if (row.PeriodCode is null or 0)
            {
                issues.Add(new PeriodBackfillIssue(null, 1, PeriodBackfillReasons.MissingPeriodCode));
            }
            else if (row.PeriodCode < 0)
            {
                issues.Add(new PeriodBackfillIssue(row.PeriodCode, 1, PeriodBackfillReasons.InvalidPeriodCode));
            }
            else
            {
                int code = row.PeriodCode.Value;
                codeCounts[code] = codeCounts.GetValueOrDefault(code) + 1;
            }
        }

        int[] codes = codeCounts.Keys.ToArray();
        List<LegacyMonthCode> mappings = await context.LegacyMonthCodes
            .IgnoreQueryFilters()
            .Where(mapping => mapping.TenantId == tenantId && codes.Contains(mapping.Code))
            .ToListAsync(cancellationToken);
        Dictionary<int, LegacyMonthCode> mappingByCode = mappings.ToDictionary(mapping => mapping.Code);

        int assignedRows = 0;
        int periodsCreated = 0;
        int periodsReused = 0;
        var assignedByCode = new List<PeriodBackfillCodeCount>(codeCounts.Count);
        var plannedPeriods = new Dictionary<(DateOnly Start, DateOnly End), Period>();
        var reusedRanges = new HashSet<(DateOnly Start, DateOnly End)>();
        DateTimeOffset now = timeProvider.GetUtcNow();

        foreach ((int code, int rowsForCode) in codeCounts)
        {
            if (!mappingByCode.TryGetValue(code, out LegacyMonthCode? mapping))
            {
                issues.Add(new PeriodBackfillIssue(code, rowsForCode, PeriodBackfillReasons.UnmappedMonthCode));
                continue;
            }

            (DateOnly start, DateOnly end) = (mapping.StartDate, mapping.EndDate);
            Period? existing = await context.Periods
                .IgnoreQueryFilters()
                .Where(period => period.TenantId == tenantId
                    && period.Kind == PeriodKind.Payroll
                    && period.StartDate == start
                    && period.EndDate == end)
                .OrderBy(period => period.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (existing is not null)
            {
                if (reusedRanges.Add((start, end)))
                {
                    periodsReused++;
                }

                assignedRows += rowsForCode;
                assignedByCode.Add(new PeriodBackfillCodeCount(code, rowsForCode));
                continue;
            }

            if (plannedPeriods.TryGetValue((start, end), out Period? planned))
            {
                assignedRows += rowsForCode;
                assignedByCode.Add(new PeriodBackfillCodeCount(code, rowsForCode));
                continue;
            }

            bool overlaps = await context.Periods
                .IgnoreQueryFilters()
                .AnyAsync(
                    period => period.TenantId == tenantId
                        && period.Kind == PeriodKind.Payroll
                        && period.StartDate <= end
                        && period.EndDate >= start,
                    cancellationToken)
                || plannedPeriods.Keys.Any(period => period.Start <= end && period.End >= start);
            if (overlaps)
            {
                issues.Add(new PeriodBackfillIssue(code, rowsForCode, PeriodBackfillReasons.PeriodOverlap));
                continue;
            }

            string normalizedName = Period.Normalize(mapping.Label);
            bool nameConflict = await context.Periods
                .IgnoreQueryFilters()
                .AnyAsync(
                    period => period.TenantId == tenantId
                        && period.Kind == PeriodKind.Payroll
                        && period.NormalizedName == normalizedName,
                    cancellationToken)
                || plannedPeriods.Values.Any(period => period.NormalizedName == normalizedName);
            if (nameConflict)
            {
                issues.Add(new PeriodBackfillIssue(code, rowsForCode, PeriodBackfillReasons.PeriodNameConflict));
                continue;
            }

            Period created = Period.Create(tenantId, PeriodKind.Payroll, mapping.Label, start, end, now);
            context.Periods.Add(created);
            plannedPeriods.Add((start, end), created);
            periodsCreated++;
            assignedRows += rowsForCode;
            assignedByCode.Add(new PeriodBackfillCodeCount(code, rowsForCode));
        }

        // A single SaveChanges keeps the run atomic; a second run creates nothing and reuses every
        // period it already produced.
        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        List<PeriodBackfillIssue> unresolved = issues
            .GroupBy(issue => (issue.PeriodCode, issue.Reason))
            .Select(group => new PeriodBackfillIssue(
                group.Key.PeriodCode,
                group.Sum(issue => issue.Rows),
                group.Key.Reason))
            .OrderBy(issue => issue.PeriodCode ?? int.MinValue)
            .ThenBy(issue => issue.Reason, StringComparer.Ordinal)
            .ToList();

        return new PeriodBackfillResult(
            PeriodBackfillOutcome.Success,
            new PeriodBackfillReport(
                rows.Count,
                assignedRows,
                rows.Count - assignedRows,
                periodsCreated,
                periodsReused,
                assignedByCode,
                unresolved));
    }

    private static void ValidateRows(IReadOnlyList<LegacyPayrollPeriodRow> rows)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (LegacyPayrollPeriodRow row in rows)
        {
            if (row.RowNumber <= 0 || string.IsNullOrWhiteSpace(row.LegacyRowId))
            {
                throw new ArgumentException(
                    "Every backfill row needs a positive row number and a legacy row id.",
                    nameof(rows));
            }

            if (!seen.Add(row.LegacyRowId.Trim()))
            {
                throw new ArgumentException(
                    $"Duplicate legacy row id '{row.LegacyRowId}' in the backfill input.",
                    nameof(rows));
            }
        }
    }
}