using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-09 payroll coverage against PostgreSQL: periods (PER-1..PER-4) and entries
/// (NOM-1..NOM-4, FRE-3, FRE-5). Synthetic data only.
/// </summary>
public sealed class PayrollTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 19, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 31);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private static async Task<(PostgresTestDatabase Db, BplaboralDbContext Context, Department Dept, JobRole Job)> SeedAsync()
    {
        PostgresTestDatabase database = await CreateMigratedAsync();
        BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();
        return (database, context, department, job);
    }

    [Fact]
    public async Task Period_create_rejects_duplicates_and_overlaps()
    {
        PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = BuildPeriod(context, 10);

        Assert.Equal(PeriodOutcome.Success, (await service.CreateAsync(PeriodKind.Payroll, "Enero", Start, End, default)).Outcome);
        Assert.Equal(PeriodOutcome.DuplicateName, (await service.CreateAsync(PeriodKind.Payroll, "enero", Start, End, default)).Outcome);
        Assert.Equal(
            PeriodOutcome.Overlap,
            (await service.CreateAsync(PeriodKind.Payroll, "Enero alterno", Start.AddDays(3), End.AddDays(3), default)).Outcome);
        Assert.Equal(
            PeriodOutcome.Success,
            (await service.CreateAsync(PeriodKind.Payroll, "Febrero", Start.AddMonths(1), End.AddMonths(1), default)).Outcome);
    }

    [Fact]
    public async Task Payroll_entry_derives_factor_and_rejects_closed_periods()
    {
        PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var periods = BuildPeriod(context, 10);
        PeriodResult period = await periods.CreateAsync(PeriodKind.Payroll, "Enero", Start, End, default);
        Assert.Equal(PeriodOutcome.Success, period.Outcome);

        var payroll = BuildPayroll(context, 10);
        PayrollResult result = await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 1000m, 15000m, 0m, null, default);
        Assert.Equal(PayrollOutcome.Success, result.Outcome);
        Assert.Equal(1000m, result.Entry!.BaseSalary);
        Assert.Equal(15.00m, result.Entry.Factor);
        Assert.False(result.Entry.FactorOutOfRange);

        // H-02/DES-6: the base salary is updated apart from the monthly income.
        PayrollResult updated = await payroll.UpdateAsync(result.Entry.Id, 1200m, 1500m, 18000m, 0m, null, default);
        Assert.Equal(PayrollOutcome.Success, updated.Outcome);
        Assert.Equal(1200m, updated.Entry!.BaseSalary);
        Assert.Equal(1500m, updated.Entry.MonthlySalary);
        Assert.Equal(12.00m, updated.Entry.Factor);

        // One entry per job per period.
        Assert.Equal(
            PayrollOutcome.DuplicateEntry,
            (await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 1000m, 15000m, 0m, null, default)).Outcome);

        // Close the period: mutations are rejected (NOM-7).
        await periods.CloseAsync(period.Period!.Id, default);
        Assert.Equal(
            PayrollOutcome.PeriodClosed,
            (await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 1000m, 16000m, 0m, null, default)).Outcome);
        Assert.Equal(
            PayrollOutcome.PeriodClosed,
            (await payroll.UpdateAsync(result.Entry!.Id, 1000m, 1000m, 16000m, 0m, null, default)).Outcome);
    }

    [Fact]
    public async Task Payroll_entries_cannot_cross_tenants()
    {
        PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department foreignDepartment = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(foreignDepartment);
        await context.SaveChangesAsync();
        JobRole foreignJob = JobRole.Create(11, foreignDepartment.Id, foreignDepartment.Category, "Ajeno", null, null, Now);
        context.JobRoles.Add(foreignJob);
        await context.SaveChangesAsync();

        var periods = BuildPeriod(context, 10);
        PeriodResult period = await periods.CreateAsync(PeriodKind.Payroll, "Enero", Start, End, default);

        var payroll = BuildPayroll(context, 10);
        Assert.Equal(PayrollOutcome.JobNotFound, (await payroll.CreateAsync(period.Period!.Id, foreignJob.Id, 1000m, 1000m, 15000m, 0m, null, default)).Outcome);
        Assert.Empty(await context.PayrollEntries.IgnoreQueryFilters().ToListAsync());
    }

    [SkippableFact]
    public async Task Payroll_entry_requires_a_payroll_period_h9()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var periods = BuildPeriod(context, 10);
        PeriodResult benefitPeriod = await periods.CreateAsync(PeriodKind.Benefit, "Beneficios", Start, End, default);
        Assert.Equal(PeriodOutcome.Success, benefitPeriod.Outcome);

        var payroll = BuildPayroll(context, 10);
        Assert.Equal(
            PayrollOutcome.InvalidPeriodKind,
            (await payroll.CreateAsync(benefitPeriod.Period!.Id, job.Id, 1000m, 1000m, 15000m, 0m, null, default)).Outcome);
        Assert.Empty(await context.PayrollEntries.IgnoreQueryFilters().ToListAsync());
    }

    [SkippableFact]
    public async Task Payroll_entry_is_deactivated_logically_and_reactivated_m12()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var periods = BuildPeriod(context, 10);
        PeriodResult period = await periods.CreateAsync(PeriodKind.Payroll, "Enero", Start, End, default);
        Assert.Equal(PeriodOutcome.Success, period.Outcome);
        var payroll = BuildPayroll(context, 10);
        PayrollResult created = await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 1000m, 15000m, 0m, null, default);
        Assert.Equal(PayrollOutcome.Success, created.Outcome);
        long entryId = created.Entry!.Id;
        Assert.True(created.Entry.IsActive);

        PayrollResult deactivated = await payroll.DeactivateAsync(entryId, default);
        Assert.Equal(PayrollOutcome.Success, deactivated.Outcome);
        Assert.False(deactivated.Entry!.IsActive);

        // M-12: the row and its amounts are kept, with the actor and instant of the deactivation.
        PayrollEntry stored = await context.PayrollEntries.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == entryId);
        Assert.False(stored.IsActive);
        Assert.Equal(7, stored.DeactivatedByUserId);
        Assert.NotNull(stored.DeactivatedAtUtc);
        Assert.Equal(1000m, stored.MonthlySalary);

        // Active-only reads exclude it; the administrative read still shows it.
        Assert.Empty(await payroll.ListAsync(period.Period!.Id, default));
        PayrollEntryView inactive = Assert.Single(await payroll.ListIncludingInactiveAsync(period.Period!.Id, default));
        Assert.False(inactive.IsActive);

        // It cannot be edited while inactive, and the same job/period cannot be duplicated.
        Assert.Equal(
            PayrollOutcome.EntryInactive,
            (await payroll.UpdateAsync(entryId, 1000m, 1000m, 16000m, 0m, null, default)).Outcome);
        Assert.Equal(
            PayrollOutcome.DuplicateEntry,
            (await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 1000m, 16000m, 0m, null, default)).Outcome);

        // NOM-7/PER-2: a closed period freezes the snapshot, so it rejects both transitions.
        await periods.CloseAsync(period.Period!.Id, default);
        Assert.Equal(PayrollOutcome.PeriodClosed, (await payroll.DeactivateAsync(entryId, default)).Outcome);
        Assert.Equal(PayrollOutcome.PeriodClosed, (await payroll.ReactivateAsync(entryId, default)).Outcome);

        await periods.ReopenAsync(period.Period!.Id, default);
        PayrollResult reactivated = await payroll.ReactivateAsync(entryId, default);
        Assert.Equal(PayrollOutcome.Success, reactivated.Outcome);
        Assert.True(reactivated.Entry!.IsActive);
        Assert.Single(await payroll.ListAsync(period.Period!.Id, default));
    }

    [SkippableFact]
    public async Task Period_close_and_reopen_are_audited_m14()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var periods = BuildPeriod(context, 10);
        PeriodResult created = await periods.CreateAsync(PeriodKind.Payroll, "Enero", Start, End, default);
        long periodId = created.Period!.Id;

        Assert.Equal(PeriodOutcome.Success, (await periods.CloseAsync(periodId, default)).Outcome);
        Assert.Equal(PeriodOutcome.Success, (await periods.ReopenAsync(periodId, default)).Outcome);

        PeriodAuditResult audits = await periods.ListAuditsAsync(periodId, default);
        Assert.Equal(PeriodOutcome.Success, audits.Outcome);
        Assert.Equal(2, audits.Audits.Count);

        PeriodAuditView closed = audits.Audits[0];
        Assert.Equal(PeriodAuditAction.Closed, closed.Action);
        Assert.Equal(PeriodStatus.Open, closed.PreviousStatus);
        Assert.Equal(PeriodStatus.Closed, closed.NewStatus);
        Assert.Equal(7, closed.ActorUserId);

        PeriodAuditView reopened = audits.Audits[1];
        Assert.Equal(PeriodAuditAction.Reopened, reopened.Action);
        Assert.Equal(PeriodStatus.Closed, reopened.PreviousStatus);
        Assert.Equal(PeriodStatus.Open, reopened.NewStatus);
        Assert.Equal(7, reopened.ActorUserId);

        // The trail is tenant-scoped: another tenant cannot see this period or its audit.
        var otherTenant = BuildPeriod(context, 11);
        Assert.Equal(PeriodOutcome.NotFound, (await otherTenant.ListAuditsAsync(periodId, default)).Outcome);
    }

    private static PeriodService BuildPeriod(BplaboralDbContext context, long tenantId) =>
        new(
            context,
            new FixedPayrollTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedPayrollCurrentUserAccessor(7),
            new FixedPayrollTimeProvider(Now));

    private static PayrollService BuildPayroll(BplaboralDbContext context, long tenantId) =>
        new(
            context,
            new FixedPayrollTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedPayrollCurrentUserAccessor(7),
            new FixedPayrollTimeProvider(Now));

    private sealed class FixedPayrollTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedPayrollCurrentUserAccessor(long userId)
        : Bplaboral.Application.Departments.ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedPayrollTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}