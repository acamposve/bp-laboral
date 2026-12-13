using Bplaboral.Application.Benefits;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>BEN-1…BEN-6 PostgreSQL tests: derived totals, explicit headcount, default latest period and tenancy.</summary>
public sealed class BenefitsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 23, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Default_period_is_latest_start_and_totals_are_derived()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Period older = Period.Create(10, PeriodKind.Benefit, "Anterior", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Now);
        Period latest = Period.Create(10, PeriodKind.Benefit, "Actual", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), Now);
        context.Periods.AddRange(older, latest);
        await context.SaveChangesAsync();
        var service = new BenefitService(context, Accessor(10), CurrentUser(7), NowProvider());

        Assert.Equal(latest.Id, await service.GetDefaultPeriodIdAsync());
        Assert.Equal(BenefitOutcome.Success, (await service.CreateAsync(latest.Id, "Seguro", 100m, 3, BenefitFrequency.Quarterly, BenefitKind.Fixed, 2_000m)).Outcome);
        BenefitView row = Assert.Single(await service.ListAsync(null));
        Assert.Equal(latest.Id, row.PeriodId);
        Assert.Equal(1_200m, row.Total);
        Assert.Equal(800m, row.Difference);
        Assert.Equal(3, row.Headcount);
    }

    [SkippableFact]
    public async Task Benefit_cannot_attach_to_another_tenant_period()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.AddRange(Tenant.CreateCustomer(10, "Cliente sintético"), Tenant.CreateCustomer(11, "Otro cliente"));
        Period foreign = Period.Create(11, PeriodKind.Benefit, "Ajeno", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Now);
        context.Periods.Add(foreign);
        await context.SaveChangesAsync();
        var service = new BenefitService(context, Accessor(10), CurrentUser(7), NowProvider());

        Assert.Equal(BenefitOutcome.PeriodNotFound, (await service.CreateAsync(foreign.Id, "Seguro", 100m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 100m)).Outcome);
        Assert.Empty(await context.Benefits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Closed_benefit_period_rejects_create_and_update_h10()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Period period = Period.Create(10, PeriodKind.Benefit, "Beneficios 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        var service = new BenefitService(context, Accessor(10), CurrentUser(7), NowProvider());

        BenefitResult created = await service.CreateAsync(period.Id, "Seguro", 100m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 100m);
        Assert.Equal(BenefitOutcome.Success, created.Outcome);

        period.Close();
        await context.SaveChangesAsync();

        Assert.Equal(
            BenefitOutcome.PeriodClosed,
            (await service.CreateAsync(period.Id, "Otro", 100m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 100m)).Outcome);
        Assert.Equal(
            BenefitOutcome.PeriodClosed,
            (await service.UpdateAsync(created.Item!.Id, "Seguro", 200m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 200m)).Outcome);

        BenefitView stored = Assert.Single(await service.ListAsync(period.Id));
        Assert.Equal(100m, stored.Amount);
    }

    private static ITenantContextAccessor Accessor(long tenantId) =>
        new FixedTenantAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer));

    private static TimeProvider NowProvider() => new FixedTimeProvider(Now);

    private static Bplaboral.Application.Departments.ICurrentUserAccessor CurrentUser(long userId) =>
        new FixedCurrentUserAccessor(userId);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedCurrentUserAccessor(long userId)
        : Bplaboral.Application.Departments.ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}