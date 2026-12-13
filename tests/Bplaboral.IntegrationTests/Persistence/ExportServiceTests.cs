using Bplaboral.Application.Departments;
using Bplaboral.Application.Exports;
using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Exports;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Exports;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T3-15: CSV export projection, allowlist, tenant scoping and one audit row per successful
/// download. The data services are synthetic fakes; the period lookup and audit row use real
/// PostgreSQL so tenant predicates, FKs and query filters are exercised.
/// </summary>
public sealed class ExportServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 15, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Results_export_uses_the_allowlist_and_writes_one_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, tenant, actor, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(
            context,
            10,
            actor.Id,
            new FakeResults(ResultsFor(period)),
            new FakePayroll([]));

        ExportResult result = await service.ResultsAsync(period.Id);

        Assert.Equal(ExportOutcome.Success, result.Outcome);
        ExportTable table = Assert.IsType<ExportTable>(result.Table);
        Assert.Equal("resultados-" + period.Id + ".csv", table.FileName);
        Assert.Equal(
            [
                "periodo", "cargo", "departamento", "costo_anual", "grado", "rango",
                "compa_ratio", "diferencia_absoluta", "antiguedad",
                "diferencia_presupuesto", "diferencia_ventas", "ratio_ventas",
            ],
            table.Columns.Select(column => column.Header).ToArray());
        Assert.Single(table.Rows);
        Assert.Equal(
            [
                period.Name, "Analista, \"sintético\"", "Ventas sintéticas", "12000.00", "G5",
                "80–100 %", "1.2000", "600.00", "4", "500.00", "1,000.00", "25.00 %",
            ],
            table.Rows[0].ToArray());

        await using BplaboralDbContext fresh = database.CreateContext();
        ExportAudit audit = await fresh.ExportAudits.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(tenant.Id, audit.TenantId);
        Assert.Equal(actor.Id, audit.ActorUserId);
        Assert.Equal(ExportKind.Results, audit.Kind);
        Assert.Equal(period.Id, audit.PeriodId);
        Assert.Equal(1, audit.RowCount);
        Assert.Equal(table.FileName, audit.FileName);
        Assert.Equal(Now, audit.CreatedAt);
    }

    [SkippableFact]
    public async Task Payroll_export_uses_the_allowlist_and_writes_one_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, tenant, actor, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(
            context,
            10,
            actor.Id,
            new FakeResults(new CompensationResult(CompensationResultOutcome.PeriodNotFound)),
            new FakePayroll(
            [
                new PayrollEntryView(
                    1,
                    period.Id,
                    period.Name,
                    7,
                    "Analista, \"sintético\"",
                    "Ventas sintéticas",
                    900m,
                    1000m,
                    15000m,
                    250.75m,
                    15m,
                    false,
                    4,
                    true),
            ]));

        ExportResult result = await service.PayrollAsync(period.Id);

        Assert.Equal(ExportOutcome.Success, result.Outcome);
        ExportTable table = Assert.IsType<ExportTable>(result.Table);
        Assert.Equal("nomina-" + period.Id + ".csv", table.FileName);
        Assert.Equal(
            [
                "periodo", "cargo", "departamento", "sueldo_base", "salario_mensual", "paquete_anual",
                "divisa_mensual", "factor", "factor_fuera_rango", "antiguedad",
            ],
            table.Columns.Select(column => column.Header).ToArray());
        Assert.Equal(
            [
                period.Name, "Analista, \"sintético\"", "Ventas sintéticas", "900.00", "1000.00",
                "15000.00", "250.75", "15.00", "false", "4",
            ],
            Assert.Single(table.Rows).ToArray());

        await using BplaboralDbContext fresh = database.CreateContext();
        ExportAudit audit = await fresh.ExportAudits.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(tenant.Id, audit.TenantId);
        Assert.Equal(actor.Id, audit.ActorUserId);
        Assert.Equal(ExportKind.Payroll, audit.Kind);
        Assert.Equal(1, audit.RowCount);
    }

    [SkippableFact]
    public async Task Non_payroll_period_is_not_found_and_writes_no_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, _, actor, period) = await SeedAsync(database, 10, PeriodKind.Benefit);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(10));
        var service = BuildService(
            context,
            10,
            actor.Id,
            new FakeResults(ResultsFor(period)),
            new FakePayroll([]));

        Assert.Equal(ExportOutcome.PeriodNotFound, (await service.ResultsAsync(period.Id)).Outcome);
        Assert.Equal(ExportOutcome.PeriodNotFound, (await service.PayrollAsync(period.Id)).Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Empty(await fresh.ExportAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Reference_tenant_is_refused_without_an_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, _, actor, period) = await SeedAsync(database, 83, PeriodKind.Payroll, TenantKind.ReferenceTest);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(83, TenantKind.ReferenceTest));
        var service = BuildService(
            context,
            83,
            actor.Id,
            new FakeResults(ResultsFor(period)),
            new FakePayroll([]));

        Assert.Equal(ExportOutcome.ReferenceTenant, (await service.ResultsAsync(period.Id)).Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Empty(await fresh.ExportAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Anonymous_context_is_refused_without_an_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        var service = new ExportService(
            context,
            new FixedTenantAccessor(TenantContext.Anonymous),
            new FixedUserAccessor(0),
            new FakeResults(new CompensationResult(CompensationResultOutcome.NotAuthenticated)),
            new FakePayroll([]),
            new FixedTimeProvider(Now));

        Assert.Equal(ExportOutcome.NotAuthenticated, (await service.ResultsAsync(1)).Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Empty(await fresh.ExportAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Another_tenants_period_is_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, _, actor, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using BplaboralDbContext context = database.CreateContext(ContextFor(11));
        var service = BuildService(
            context,
            11,
            actor.Id,
            new FakeResults(ResultsFor(period)),
            new FakePayroll([]));

        Assert.Equal(ExportOutcome.PeriodNotFound, (await service.ResultsAsync(period.Id)).Outcome);
        await using BplaboralDbContext fresh = database.CreateContext();
        Assert.Empty(await fresh.ExportAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Audit_rows_are_scoped_to_the_active_tenant()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        var (_, _, actor, period) = await SeedAsync(database, 10, PeriodKind.Payroll);
        await using (BplaboralDbContext context = database.CreateContext(ContextFor(10)))
        {
            var service = BuildService(
                context,
                10,
                actor.Id,
                new FakeResults(ResultsFor(period)),
                new FakePayroll([]));
            Assert.Equal(ExportOutcome.Success, (await service.ResultsAsync(period.Id)).Outcome);
        }

        await using BplaboralDbContext other = database.CreateContext(ContextFor(11));
        Assert.Empty(await other.ExportAudits.ToArrayAsync());
    }

    private static CompensationResult ResultsFor(Period period) =>
        new(
            CompensationResultOutcome.Success,
            new CompensationResultView(
                period.Id,
                period.Name,
                4000m,
                5000m,
                12000m,
                "1,000.00",
                "25.00 %",
                "500.00",
                [
                    new CompensationResultRow(
                        7,
                        "Analista, \"sintético\"",
                        "Ventas sintéticas",
                        12000m,
                        "G5",
                        "80–100 %",
                        3000m,
                        3600m,
                        600m,
                        1.2m,
                        "4",
                        "1,000.00",
                        "25.00 %",
                        "500.00"),
                ]));

    private static ExportService BuildService(
        BplaboralDbContext context,
        long tenantId,
        long actorUserId,
        ICompensationResultService results,
        IPayrollService payroll)
    {
        return new ExportService(
            context,
            new FixedTenantAccessor(ContextFor(tenantId)),
            new FixedUserAccessor(actorUserId),
            results,
            payroll,
            new FixedTimeProvider(Now));
    }

    private static TenantContext ContextFor(long tenantId, TenantKind kind = TenantKind.Customer) =>
        new(IsAuthenticated: true, IsPlatformAdmin: false, TenantId: tenantId, Kind: kind);

    private static async Task<(PostgresTestDatabase Db, Tenant Tenant, AppUser Actor, Period Period)> SeedAsync(
        PostgresTestDatabase database,
        long tenantId,
        PeriodKind kind,
        TenantKind tenantKind = TenantKind.Customer)
    {
        DateTimeOffset now = Now;
        await using BplaboralDbContext seed = database.CreateContext();
        Tenant tenant = tenantKind == TenantKind.Customer
            ? Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}", now)
            : Tenant.CreateReferenceTest(tenantId, $"Referencia sintética {tenantId}", now);
        AppUser actor = AppUser.Create(
            tenantId,
            $"export-{tenantId}@example.invalid",
            $"EXPORT-{tenantId}@EXAMPLE.INVALID",
            "synthetic-hash",
            UserRole.TenantAdmin,
            isTrial: false,
            trialEndsAtUtc: null,
            requiresPasswordReset: false,
            now);
        seed.Tenants.Add(tenant);
        seed.AppUsers.Add(actor);
        await seed.SaveChangesAsync();
        Period period = Period.Create(
            tenantId,
            kind,
            kind == PeriodKind.Payroll ? "2026-01" : "Beneficios 2026",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 31),
            now);
        seed.Periods.Add(period);
        await seed.SaveChangesAsync();
        return (database, tenant, actor, period);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedUserAccessor(long userId) : ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeResults(CompensationResult result) : ICompensationResultService
    {
        public Task<CompensationResult> GetAsync(long periodId, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);

        public Task<CompensationResult> SetInputsAsync(
            long periodId,
            decimal sales,
            decimal budget,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakePayroll(IReadOnlyList<PayrollEntryView> rows) : IPayrollService
    {
        public Task<IReadOnlyList<PayrollEntryView>> ListAsync(
            long periodId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(rows);

        public Task<IReadOnlyList<PayrollEntryView>> ListIncludingInactiveAsync(
            long periodId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(rows);

        public Task<PayrollResult> DeactivateAsync(
            long entryId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> ReactivateAsync(
            long entryId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> CreateAsync(
            long periodId,
            long jobRoleId,
            decimal baseSalary,
            decimal monthlySalary,
            decimal annualPackage,
            decimal foreignCurrencyMonthly,
            int? tenureYears,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PayrollResult> UpdateAsync(
            long entryId,
            decimal baseSalary,
            decimal monthlySalary,
            decimal annualPackage,
            decimal foreignCurrencyMonthly,
            int? tenureYears,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}