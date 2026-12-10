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
        PayrollResult result = await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 15000m, 0m, null, default);
        Assert.Equal(PayrollOutcome.Success, result.Outcome);
        Assert.Equal(15.00m, result.Entry!.Factor);
        Assert.False(result.Entry.FactorOutOfRange);

        // One entry per job per period.
        Assert.Equal(
            PayrollOutcome.DuplicateEntry,
            (await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 15000m, 0m, null, default)).Outcome);

        // Close the period: mutations are rejected (NOM-7).
        await periods.CloseAsync(period.Period!.Id, default);
        Assert.Equal(
            PayrollOutcome.PeriodClosed,
            (await payroll.CreateAsync(period.Period!.Id, job.Id, 1000m, 16000m, 0m, null, default)).Outcome);
        Assert.Equal(
            PayrollOutcome.PeriodClosed,
            (await payroll.UpdateAsync(result.Entry!.Id, 1000m, 16000m, 0m, null, default)).Outcome);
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
        Assert.Equal(PayrollOutcome.JobNotFound, (await payroll.CreateAsync(period.Period!.Id, foreignJob.Id, 1000m, 15000m, 0m, null, default)).Outcome);
        Assert.Empty(await context.PayrollEntries.IgnoreQueryFilters().ToListAsync());
    }

    private static PeriodService BuildPeriod(BplaboralDbContext context, long tenantId) =>
        new(context, new FixedPayrollTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)), new FixedPayrollTimeProvider(Now));

    private static PayrollService BuildPayroll(BplaboralDbContext context, long tenantId) =>
        new(context, new FixedPayrollTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)), new FixedPayrollTimeProvider(Now));

    private sealed class FixedPayrollTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedPayrollTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}