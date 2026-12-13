using Bplaboral.Application.Benefits;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T4-01/T4-04 PostgreSQL tests: tenant-scoped ordered levels and the benefit-to-level assignment
/// set, including closed periods, inactive levels and cross-tenant references. Synthetic data only.
/// </summary>
public sealed class BenefitLevelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Levels_are_tenant_scoped_and_unique_t4_01()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.AddRange(Tenant.CreateCustomer(10, "Cliente sintético"), Tenant.CreateCustomer(11, "Otro cliente"));
        await context.SaveChangesAsync();
        var levels = new BenefitLevelService(context, Accessor(10), NowProvider());

        BenefitLevelResult created = await levels.CreateAsync("Operativo", 1, default);
        Assert.Equal(BenefitLevelOutcome.Success, created.Outcome);
        Assert.Equal("Operativo", created.Level!.Name);
        Assert.True(created.Level.IsActive);

        // Case-insensitive duplicate name and duplicate order are rejected.
        Assert.Equal(BenefitLevelOutcome.DuplicateName, (await levels.CreateAsync("operativo", 2, default)).Outcome);
        Assert.Equal(BenefitLevelOutcome.DuplicateOrder, (await levels.CreateAsync("Directivo", 1, default)).Outcome);

        // The list is tenant-scoped and ordered.
        Assert.Equal(BenefitLevelOutcome.Success, (await levels.CreateAsync("Directivo", 0, default)).Outcome);
        IReadOnlyList<BenefitLevelView> tenantLevels = await levels.ListAsync(default);
        Assert.Equal(["Directivo", "Operativo"], tenantLevels.Select(level => level.Name).ToArray());

        var otherTenant = new BenefitLevelService(context, Accessor(11), NowProvider());
        Assert.Empty(await otherTenant.ListAsync(default));
        Assert.Equal(BenefitLevelOutcome.NotFound, (await otherTenant.DeactivateAsync(created.Level.Id, default)).Outcome);
    }

    [SkippableFact]
    public async Task Assignment_replaces_the_set_and_appears_in_the_benefit_view_t4_04()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        Period period = await SeedTenantPeriodAsync(context, tenantId);
        var benefits = new BenefitService(context, Accessor(tenantId), CurrentUser(7), NowProvider());
        var levels = new BenefitLevelService(context, Accessor(tenantId), NowProvider());
        BenefitResult benefit = await benefits.CreateAsync(period.Id, "Seguro", 100m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 100m);
        Assert.Equal(BenefitOutcome.Success, benefit.Outcome);
        BenefitLevelResult first = await levels.CreateAsync("Operativo", 1, default);
        BenefitLevelResult second = await levels.CreateAsync("Directivo", 2, default);

        BenefitResult assigned = await benefits.SetLevelsAsync(
            benefit.Item!.Id,
            [first.Level!.Id, second.Level!.Id],
            default);
        Assert.Equal(BenefitOutcome.Success, assigned.Outcome);
        Assert.Equal(2, assigned.Item!.Levels.Count);

        BenefitView listed = Assert.Single(await benefits.ListAsync(period.Id, default));
        Assert.Equal(["Operativo", "Directivo"], listed.Levels.Select(level => level.Name).ToArray());

        // Replacing the set is idempotent and removes only the omitted level.
        Assert.Equal(BenefitOutcome.Success, (await benefits.SetLevelsAsync(benefit.Item.Id, [second.Level.Id], default)).Outcome);
        Assert.Equal(BenefitOutcome.Success, (await benefits.SetLevelsAsync(benefit.Item.Id, [second.Level.Id], default)).Outcome);
        Assert.Equal(1, await context.BenefitLevelAssignments.IgnoreQueryFilters().CountAsync(assignment => assignment.BenefitId == benefit.Item.Id));
        Assert.Equal(["Directivo"], (await benefits.ListAsync(period.Id, default)).Single().Levels.Select(level => level.Name).ToArray());

        // T4-04: every add and removal is audited with the actor.
        List<BenefitLevelAudit> audits = await context.BenefitLevelAudits
            .IgnoreQueryFilters()
            .Where(audit => audit.BenefitId == benefit.Item.Id)
            .OrderBy(audit => audit.Id)
            .ToListAsync();
        Assert.Equal(3, audits.Count);
        Assert.Equal(2, audits.Count(audit => audit.Action == BenefitLevelAuditAction.Added));
        BenefitLevelAudit removed = Assert.Single(audits, audit => audit.Action == BenefitLevelAuditAction.Removed);
        Assert.Equal(first.Level.Id, removed.LevelId);
        Assert.All(audits, audit => Assert.Equal(7, audit.ActorUserId));
    }

    [SkippableFact]
    public async Task Assignment_rejects_inactive_levels_closed_periods_and_cross_tenant_references_t4_04()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        Period period = await SeedTenantPeriodAsync(context, tenantId);
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente"));
        await context.SaveChangesAsync();
        var benefits = new BenefitService(context, Accessor(tenantId), CurrentUser(7), NowProvider());
        var levels = new BenefitLevelService(context, Accessor(tenantId), NowProvider());
        BenefitResult benefit = await benefits.CreateAsync(period.Id, "Seguro", 100m, 1, BenefitFrequency.Annual, BenefitKind.Fixed, 100m);
        BenefitLevelResult level = await levels.CreateAsync("Operativo", 1, default);

        // A level from another tenant is not found, never silently accepted.
        OrganizationalLevel foreign = OrganizationalLevel.Create(11, "Ajeno", 9, Now);
        context.OrganizationalLevels.Add(foreign);
        await context.SaveChangesAsync();
        Assert.Equal(
            BenefitOutcome.LevelNotFound,
            (await benefits.SetLevelsAsync(benefit.Item!.Id, [foreign.Id], default)).Outcome);

        // A level of the same tenant can be deactivated; it then rejects new assignments.
        Assert.Equal(BenefitLevelOutcome.Success, (await levels.DeactivateAsync(level.Level!.Id, default)).Outcome);
        Assert.Equal(
            BenefitOutcome.LevelInactive,
            (await benefits.SetLevelsAsync(benefit.Item.Id, [level.Level.Id], default)).Outcome);
        Assert.Equal(BenefitLevelOutcome.Success, (await levels.ReactivateAsync(level.Level.Id, default)).Outcome);

        // A closed period freezes the assignment snapshot.
        period.Close();
        await context.SaveChangesAsync();
        Assert.Equal(
            BenefitOutcome.PeriodClosed,
            (await benefits.SetLevelsAsync(benefit.Item.Id, [level.Level.Id], default)).Outcome);
    }

    private static async Task<Period> SeedTenantPeriodAsync(BplaboralDbContext context, long tenantId)
    {
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético"));
        Period period = Period.Create(tenantId, PeriodKind.Benefit, "Beneficios 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        return period;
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