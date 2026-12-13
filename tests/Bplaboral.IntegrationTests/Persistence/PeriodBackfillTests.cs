using System.Globalization;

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
/// T3-13 / G-08 B: synthetic local backfill against PostgreSQL. Covers multi-period creation,
/// idempotent re-runs, unresolved/zero/negative codes, period-kind separation, tenant isolation,
/// reference-tenant refusal, overlap/name conflicts and payroll→period referential integrity.
/// </summary>
public sealed class PeriodBackfillTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Backfill_creates_payroll_periods_and_is_idempotent()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedMappingsAsync(database, 10);
        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillService service = BuildService(context, 10);

        PeriodBackfillResult first = await service.BackfillAsync(ReadFixture());

        Assert.Equal(PeriodBackfillOutcome.Success, first.Outcome);
        PeriodBackfillReport report = Assert.IsType<PeriodBackfillReport>(first.Report);
        Assert.Equal(10, report.InputRows);
        Assert.Equal(6, report.AssignedRows);
        Assert.Equal(4, report.UnassignedRows);
        Assert.Equal(3, report.PeriodsCreated);
        Assert.Equal(0, report.PeriodsReused);
        Assert.Collection(
            report.AssignedRowsByCode,
            item =>
            {
                Assert.Equal(202601, item.PeriodCode);
                Assert.Equal(2, item.Rows);
            },
            item =>
            {
                Assert.Equal(202602, item.PeriodCode);
                Assert.Equal(3, item.Rows);
            },
            item =>
            {
                Assert.Equal(202603, item.PeriodCode);
                Assert.Equal(1, item.Rows);
            });
        Assert.Equal(3, report.UnresolvedCodes.Count);
        Assert.Contains(report.UnresolvedCodes, issue =>
            issue.PeriodCode == 999999 && issue.Rows == 1 && issue.Reason == PeriodBackfillReasons.UnmappedMonthCode);
        Assert.Contains(report.UnresolvedCodes, issue =>
            issue.PeriodCode is null && issue.Rows == 2 && issue.Reason == PeriodBackfillReasons.MissingPeriodCode);
        Assert.Contains(report.UnresolvedCodes, issue =>
            issue.PeriodCode == -5 && issue.Rows == 1 && issue.Reason == PeriodBackfillReasons.InvalidPeriodCode);

        await using (BplaboralDbContext fresh = CreateTenantContext(database, 10))
        {
            Period[] periods = await fresh.Periods
                .IgnoreQueryFilters()
                .Where(period => period.TenantId == 10)
                .OrderBy(period => period.StartDate)
                .ToArrayAsync();
            Assert.Equal(3, periods.Length);
            Assert.All(periods, period => Assert.Equal(PeriodKind.Payroll, period.Kind));
            Assert.Equal(new DateOnly(2026, 1, 1), periods[0].StartDate);
            Assert.Equal(new DateOnly(2026, 1, 31), periods[0].EndDate);
            Assert.Equal(new DateOnly(2026, 2, 28), periods[1].EndDate);
            Assert.Equal(new DateOnly(2026, 3, 31), periods[2].EndDate);
        }

        PeriodBackfillResult second = await service.BackfillAsync(ReadFixture());

        Assert.Equal(PeriodBackfillOutcome.Success, second.Outcome);
        PeriodBackfillReport replay = Assert.IsType<PeriodBackfillReport>(second.Report);
        Assert.Equal(0, replay.PeriodsCreated);
        Assert.Equal(3, replay.PeriodsReused);
        Assert.Equal(6, replay.AssignedRows);
        Assert.Equal(4, replay.UnassignedRows);

        await using (BplaboralDbContext fresh = CreateTenantContext(database, 10))
        {
            Assert.Equal(
                3,
                await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 10));
        }
    }

    [SkippableFact]
    public async Task Backfill_does_not_reuse_a_benefit_period_and_keeps_the_kinds_separate()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedMappingsAsync(database, 10);
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            seed.Periods.Add(Period.Create(10, PeriodKind.Benefit, "Beneficios enero", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Now));
            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [new LegacyPayrollPeriodRow(1, "SYNTH-KIND-001", 202601)]);

        Assert.Equal(PeriodBackfillOutcome.Success, result.Outcome);
        await using BplaboralDbContext fresh = CreateTenantContext(database, 10);
        Period[] periods = await fresh.Periods
            .IgnoreQueryFilters()
            .Where(period => period.TenantId == 10)
            .ToArrayAsync();
        Assert.Equal(2, periods.Length);
        Assert.Single(periods, period => period.Kind == PeriodKind.Benefit);
        Period payroll = Assert.Single(periods, period => period.Kind == PeriodKind.Payroll);
        Assert.Equal(new DateOnly(2026, 1, 1), payroll.StartDate);
        Assert.Equal(new DateOnly(2026, 1, 31), payroll.EndDate);
        Assert.Equal("2026-01", payroll.Name);
    }

    [SkippableFact]
    public async Task Two_codes_for_the_same_month_reuse_one_period()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            seed.LegacyMonthCodes.Add(LegacyMonthCode.Create(10, 202601, 2026, 1, "2026-01", Now));
            seed.LegacyMonthCodes.Add(LegacyMonthCode.Create(10, 202699, 2026, 1, "2026-01", Now));
            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [
                new LegacyPayrollPeriodRow(1, "SYNTH-ALIAS-001", 202601),
                new LegacyPayrollPeriodRow(2, "SYNTH-ALIAS-002", 202699),
            ]);

        PeriodBackfillReport report = Assert.IsType<PeriodBackfillReport>(result.Report);
        Assert.Equal(1, report.PeriodsCreated);
        Assert.Equal(2, report.AssignedRows);
        Assert.Equal(0, report.UnassignedRows);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(1, await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 10));
    }

    [SkippableFact]
    public async Task Empty_input_is_reported_without_writes()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await using BplaboralDbContext context = CreateTenantContext(database, 10);

        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync([]);

        Assert.Equal(PeriodBackfillOutcome.EmptyInput, result.Outcome);
        Assert.Null(result.Report);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(0, await fresh.Periods.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Anonymous_context_is_refused_without_writes()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        var service = new PeriodBackfillService(
            context,
            new FixedTenantAccessor(TenantContext.Anonymous),
            new FixedTimeProvider(Now));

        PeriodBackfillResult result = await service.BackfillAsync(
            [new LegacyPayrollPeriodRow(1, "SYNTH-ANON-001", 202601)]);

        Assert.Equal(PeriodBackfillOutcome.NotAuthenticated, result.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(0, await fresh.Periods.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Reference_tenants_are_refused_without_writes()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        foreach (long tenantId in new long[] { 0, 1, 83 })
        {
            await SeedReferenceTenantAsync(database, tenantId);
            if (tenantId > 0)
            {
                await SeedMappingsAsync(database, tenantId);
            }

            await using BplaboralDbContext context = CreateTenantContext(database, tenantId, TenantKind.ReferenceTest);
            PeriodBackfillResult result = await BuildService(context, tenantId, TenantKind.ReferenceTest).BackfillAsync(
                [new LegacyPayrollPeriodRow(1, $"SYNTH-REF-{tenantId}", 202601)]);

            Assert.Equal(PeriodBackfillOutcome.ReferenceTenant, result.Outcome);
        }

        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(0, await fresh.Periods.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Backfill_is_tenant_scoped_when_two_tenants_share_a_legacy_code()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedCustomerAsync(database, 11);
        await SeedMappingsAsync(database, 10);
        await SeedMappingsAsync(database, 11);

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [new LegacyPayrollPeriodRow(1, "SYNTH-SCOPE-001", 202601)]);

        Assert.Equal(PeriodBackfillOutcome.Success, result.Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(1, await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 10));
        Assert.Equal(0, await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 11));
    }

    [SkippableFact]
    public async Task Overlapping_payroll_period_is_reported_and_writes_nothing()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedMappingsAsync(database, 10);
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            seed.Periods.Add(Period.Create(10, PeriodKind.Payroll, "Quincena enero", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), Now));
            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [new LegacyPayrollPeriodRow(1, "SYNTH-OVERLAP-001", 202601)]);

        PeriodBackfillReport report = Assert.IsType<PeriodBackfillReport>(result.Report);
        Assert.Equal(0, report.PeriodsCreated);
        Assert.Equal(0, report.AssignedRows);
        Assert.Equal(1, report.UnassignedRows);
        Assert.Contains(report.UnresolvedCodes, issue =>
            issue.PeriodCode == 202601 && issue.Reason == PeriodBackfillReasons.PeriodOverlap);

        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(1, await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 10));
    }

    [SkippableFact]
    public async Task Name_conflicting_payroll_period_is_reported_and_writes_nothing()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedMappingsAsync(database, 10);
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            // Same normalized label, different dates: a name conflict without an overlap.
            seed.Periods.Add(Period.Create(10, PeriodKind.Payroll, "2026-01", new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28), Now));
            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [new LegacyPayrollPeriodRow(1, "SYNTH-NAME-001", 202601)]);

        PeriodBackfillReport report = Assert.IsType<PeriodBackfillReport>(result.Report);
        Assert.Equal(0, report.PeriodsCreated);
        Assert.Contains(report.UnresolvedCodes, issue =>
            issue.PeriodCode == 202601 && issue.Reason == PeriodBackfillReasons.PeriodNameConflict);

        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Equal(1, await fresh.Periods.IgnoreQueryFilters().CountAsync(period => period.TenantId == 10));
    }

    [SkippableFact]
    public async Task Payroll_rows_attach_to_exactly_one_backfilled_period()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await SeedCustomerAsync(database, 10);
        await SeedMappingsAsync(database, 10);
        Department department = Department.Create(10, "Ventas sintéticas", DepartmentCategory.Administrative, Now);
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            seed.Departments.Add(department);
            await seed.SaveChangesAsync();
            seed.JobRoles.Add(JobRole.Create(10, department.Id, department.Category, "Analista sintético", null, null, Now));
            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = CreateTenantContext(database, 10);
        PeriodBackfillResult result = await BuildService(context, 10).BackfillAsync(
            [
                new LegacyPayrollPeriodRow(1, "SYNTH-PAY-001", 202601),
                new LegacyPayrollPeriodRow(2, "SYNTH-PAY-002", 202602),
            ]);
        Assert.Equal(PeriodBackfillOutcome.Success, result.Outcome);

        Period[] periods = await context.Periods
            .IgnoreQueryFilters()
            .Where(period => period.TenantId == 10)
            .OrderBy(period => period.StartDate)
            .ToArrayAsync();
        Assert.Equal(2, periods.Length);
        long jobRoleId = await context.JobRoles
            .IgnoreQueryFilters()
            .Where(job => job.TenantId == 10)
            .Select(job => job.Id)
            .SingleAsync();

        var payroll = new PayrollService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, 10, TenantKind.Customer)),
            new FixedCurrentUserAccessor(7),
            new FixedTimeProvider(Now));

        Assert.Equal(PayrollOutcome.Success, (await payroll.CreateAsync(periods[0].Id, jobRoleId, 1000m, 1000m, 15000m, 0m, null)).Outcome);
        Assert.Equal(PayrollOutcome.Success, (await payroll.CreateAsync(periods[1].Id, jobRoleId, 1000m, 1000m, 15000m, 0m, null)).Outcome);

        IReadOnlyList<PayrollEntryView> january = await payroll.ListAsync(periods[0].Id);
        IReadOnlyList<PayrollEntryView> february = await payroll.ListAsync(periods[1].Id);
        Assert.Single(january);
        Assert.Single(february);
        Assert.Equal(periods[0].Id, january[0].PeriodId);
        Assert.Equal(periods[1].Id, february[0].PeriodId);

        PayrollEntry[] entries = await context.PayrollEntries
            .IgnoreQueryFilters()
            .Where(entry => entry.TenantId == 10)
            .ToArrayAsync();
        Assert.Equal(2, entries.Length);
        Assert.All(entries, entry => Assert.Contains(entry.PeriodId, periods.Select(period => period.Id)));
    }

    private static PeriodBackfillService BuildService(
        BplaboralDbContext context,
        long tenantId,
        TenantKind kind = TenantKind.Customer)
    {
        return new PeriodBackfillService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, tenantId, kind)),
            new FixedTimeProvider(Now));
    }

    private static BplaboralDbContext CreateTenantContext(
        PostgresTestDatabase database,
        long tenantId,
        TenantKind kind = TenantKind.Customer)
    {
        return database.CreateContext(new TenantContext(true, false, tenantId, kind));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private static async Task SeedCustomerAsync(PostgresTestDatabase database, long tenantId)
    {
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}"));
        await context.SaveChangesAsync();
    }

    private static async Task SeedReferenceTenantAsync(PostgresTestDatabase database, long tenantId)
    {
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateReferenceTest(tenantId, $"Referencia sintética {tenantId}"));
        await context.SaveChangesAsync();
    }

    private static async Task SeedMappingsAsync(PostgresTestDatabase database, long tenantId)
    {
        await using BplaboralDbContext context = database.CreateContext();
        context.LegacyMonthCodes.Add(LegacyMonthCode.Create(tenantId, 202601, 2026, 1, "2026-01", Now));
        context.LegacyMonthCodes.Add(LegacyMonthCode.Create(tenantId, 202602, 2026, 2, "2026-02", Now));
        context.LegacyMonthCodes.Add(LegacyMonthCode.Create(tenantId, 202603, 2026, 3, "2026-03", Now));
        await context.SaveChangesAsync();
    }

    private static IReadOnlyList<LegacyPayrollPeriodRow> ReadFixture()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Backfill", "legacy-periods.csv");
        string[] lines = File.ReadAllLines(path);
        var rows = new List<LegacyPayrollPeriodRow>();
        for (int index = 1; index < lines.Length; index++)
        {
            string line = lines[index];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] fields = line.Split(',');
            int? periodCode = null;
            if (!string.IsNullOrWhiteSpace(fields[1]))
            {
                if (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    throw new InvalidOperationException($"Invalid synthetic period code in row {index}.");
                }

                periodCode = parsed;
            }

            rows.Add(new LegacyPayrollPeriodRow(index, fields[0], periodCode));
        }

        return rows;
    }

    private sealed class FixedCurrentUserAccessor(long userId)
        : Bplaboral.Application.Departments.ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}