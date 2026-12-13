using Bplaboral.Application.Departments;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// Tenant-scoped payroll service. Every query carries an explicit <c>TenantId ==</c>
/// predicate; the factor is derived server-side (NOM-1/NOM-2); closed periods reject
/// mutations (NOM-7); one entry per job per period.
/// </summary>
public sealed class PayrollService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    ICurrentUserAccessor currentUserAccessor,
    TimeProvider timeProvider) : IPayrollService
{
    public Task<IReadOnlyList<PayrollEntryView>> ListAsync(long periodId, CancellationToken cancellationToken = default) =>
        this.ListCoreAsync(periodId, includeInactive: false, cancellationToken);

    public Task<IReadOnlyList<PayrollEntryView>> ListIncludingInactiveAsync(long periodId, CancellationToken cancellationToken = default) =>
        this.ListCoreAsync(periodId, includeInactive: true, cancellationToken);

    private async Task<IReadOnlyList<PayrollEntryView>> ListCoreAsync(
        long periodId,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        List<PayrollEntryView> entries = await context.PayrollEntries
            .IgnoreQueryFilters()
            .Where(entry => entry.TenantId == tenantId
                && entry.PeriodId == periodId
                && (includeInactive || entry.IsActive))
            .OrderBy(entry => entry.JobRoleId)
            .Select(entry => new PayrollEntryView(
                entry.Id,
                entry.PeriodId,
                entry.Period != null ? entry.Period.Name : string.Empty,
                entry.JobRoleId,
                entry.JobRole != null ? entry.JobRole.Name : string.Empty,
                entry.Department != null ? entry.Department.Name : string.Empty,
                entry.BaseSalary,
                entry.MonthlySalary,
                entry.AnnualPackage,
                entry.ForeignCurrencyMonthly,
                entry.Factor,
                entry.FactorOutOfRange,
                entry.TenureYears,
                entry.IsActive))
            .ToListAsync(cancellationToken);
        return entries;
    }

    public async Task<PayrollResult> CreateAsync(long periodId, long jobRoleId, decimal baseSalary, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == periodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PayrollResult(PayrollOutcome.PeriodNotFound);
        }

        if (period.Kind != PeriodKind.Payroll)
        {
            // H-09: a payroll entry belongs to a payroll period; PER-1 keeps the three kinds apart.
            return new PayrollResult(PayrollOutcome.InvalidPeriodKind);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            return new PayrollResult(PayrollOutcome.PeriodClosed);
        }

        JobRole? job = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == jobRoleId && candidate.TenantId == tenantId, cancellationToken);
        if (job is null)
        {
            return new PayrollResult(PayrollOutcome.JobNotFound);
        }

        if (baseSalary < 0m || baseSalary > monthlySalary || monthlySalary <= 0m
            || annualPackage < monthlySalary || foreignCurrencyMonthly < 0m)
        {
            // NOM-3/NOM-4: positive monthly salary, base <= monthly <= annual.
            return new PayrollResult(PayrollOutcome.InvalidAmounts);
        }

        bool duplicate = await context.PayrollEntries
            .IgnoreQueryFilters()
            .AnyAsync(candidate => candidate.TenantId == tenantId
                && candidate.PeriodId == periodId
                && candidate.JobRoleId == jobRoleId, cancellationToken);
        if (duplicate)
        {
            return new PayrollResult(PayrollOutcome.DuplicateEntry);
        }

        PayrollEntry created = PayrollEntry.Create(
            tenantId,
            periodId,
            job.DepartmentId,
            jobRoleId,
            baseSalary,
            monthlySalary,
            annualPackage,
            foreignCurrencyMonthly,
            timeProvider.GetUtcNow(),
            tenureYears);
        context.PayrollEntries.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        // The response must carry the persisted numeric(18,2) representation, not the scale of
        // the submitted value (see PersistedResponseReader).
        PayrollEntry persisted = await context.PayrollEntries
            .ReadBackAsync(candidate => candidate.Id == created.Id && candidate.TenantId == tenantId, cancellationToken);
        return new PayrollResult(PayrollOutcome.Success, ToView(persisted, job.Name, string.Empty));
    }

    public async Task<PayrollResult> UpdateAsync(long entryId, decimal baseSalary, decimal monthlySalary, decimal annualPackage, decimal foreignCurrencyMonthly, int? tenureYears, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        PayrollEntry? entry = await context.PayrollEntries
            .IgnoreQueryFilters()
            .Include(candidate => candidate.JobRole)
            .SingleOrDefaultAsync(candidate => candidate.Id == entryId && candidate.TenantId == tenantId, cancellationToken);
        if (entry is null)
        {
            return new PayrollResult(PayrollOutcome.JobNotFound);
        }

        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == entry.PeriodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PayrollResult(PayrollOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            return new PayrollResult(PayrollOutcome.PeriodClosed);
        }

        if (!entry.IsActive)
        {
            // M-12: a deactivated entry is read-only until it is explicitly reactivated.
            return new PayrollResult(PayrollOutcome.EntryInactive);
        }

        if (baseSalary < 0m || baseSalary > monthlySalary || monthlySalary <= 0m
            || annualPackage < monthlySalary || foreignCurrencyMonthly < 0m)
        {
            return new PayrollResult(PayrollOutcome.InvalidAmounts);
        }

        entry.UpdateAmounts(baseSalary, monthlySalary, annualPackage, foreignCurrencyMonthly);
        entry.SetTenureYears(tenureYears);
        await context.SaveChangesAsync(cancellationToken);
        // Answer with the stored representation; the job name was read from the loaded navigation.
        PayrollEntry persisted = await context.PayrollEntries
            .ReadBackAsync(candidate => candidate.Id == entry.Id && candidate.TenantId == tenantId, cancellationToken);
        return new PayrollResult(PayrollOutcome.Success, ToView(persisted, entry.JobRole != null ? entry.JobRole.Name : string.Empty, string.Empty));
    }

    public async Task<PayrollResult> DeactivateAsync(long entryId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        PayrollEntry? entry = await context.PayrollEntries
            .IgnoreQueryFilters()
            .Include(candidate => candidate.JobRole)
            .SingleOrDefaultAsync(candidate => candidate.Id == entryId && candidate.TenantId == tenantId, cancellationToken);
        if (entry is null)
        {
            return new PayrollResult(PayrollOutcome.EntryNotFound);
        }

        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == entry.PeriodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PayrollResult(PayrollOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            // NOM-7/PER-2: a closed period is an immutable snapshot; reopening is audited.
            return new PayrollResult(PayrollOutcome.PeriodClosed);
        }

        entry.Deactivate(currentUserAccessor.UserId, timeProvider.GetUtcNow());
        await context.SaveChangesAsync(cancellationToken);
        PayrollEntry persisted = await context.PayrollEntries
            .ReadBackAsync(candidate => candidate.Id == entry.Id && candidate.TenantId == tenantId, cancellationToken);
        return new PayrollResult(
            PayrollOutcome.Success,
            ToView(persisted, entry.JobRole != null ? entry.JobRole.Name : string.Empty, string.Empty));
    }

    public async Task<PayrollResult> ReactivateAsync(long entryId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        PayrollEntry? entry = await context.PayrollEntries
            .IgnoreQueryFilters()
            .Include(candidate => candidate.JobRole)
            .SingleOrDefaultAsync(candidate => candidate.Id == entryId && candidate.TenantId == tenantId, cancellationToken);
        if (entry is null)
        {
            return new PayrollResult(PayrollOutcome.EntryNotFound);
        }

        Period? period = await context.Periods
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == entry.PeriodId && candidate.TenantId == tenantId, cancellationToken);
        if (period is null)
        {
            return new PayrollResult(PayrollOutcome.PeriodNotFound);
        }

        if (period.Status == PeriodStatus.Closed)
        {
            return new PayrollResult(PayrollOutcome.PeriodClosed);
        }

        entry.Reactivate(timeProvider.GetUtcNow());
        await context.SaveChangesAsync(cancellationToken);
        PayrollEntry persisted = await context.PayrollEntries
            .ReadBackAsync(candidate => candidate.Id == entry.Id && candidate.TenantId == tenantId, cancellationToken);
        return new PayrollResult(
            PayrollOutcome.Success,
            ToView(persisted, entry.JobRole != null ? entry.JobRole.Name : string.Empty, string.Empty));
    }

    private static PayrollEntryView ToView(PayrollEntry entry, string jobName, string departmentName) =>
        new(
            entry.Id,
            entry.PeriodId,
            entry.Period != null ? entry.Period.Name : string.Empty,
            entry.JobRoleId,
            jobName,
            departmentName,
            entry.BaseSalary,
            entry.MonthlySalary,
            entry.AnnualPackage,
            entry.ForeignCurrencyMonthly,
            entry.Factor,
            entry.FactorOutOfRange,
            entry.TenureYears,
            entry.IsActive);
}