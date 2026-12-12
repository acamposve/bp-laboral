using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Infrastructure.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T3-07: every successful salary-band edit appends one audit row with actor, action and the
/// old/new values. Rejected operations (invalid parameters, invalid actor, reference tenant,
/// missing scale) must write neither the parameters nor an audit row. Synthetic data only.
/// </summary>
public sealed class SalaryBandAuditTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 18, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Creating_band_parameters_writes_one_created_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 10);

        SalaryBandResult result = await CreateService(context, tenant.Id).SetAsync(
            ValuationCategory.Administrative,
            1000m,
            0.5m,
            0.9m,
            12_000m,
            0.5m,
            0.9m,
            actor.Id);

        Assert.Equal(SalaryBandOutcome.Success, result.Outcome);

        await using BplaboralDbContext fresh = database.CreateContext();
        SalaryBandAudit audit = await fresh.SalaryBandAudits.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(10, audit.TenantId);
        Assert.Equal(ValuationCategory.Administrative, audit.Category);
        Assert.Equal(actor.Id, audit.ActorUserId);
        Assert.Equal(SalaryBandAudit.CreatedAction, audit.Action);
        Assert.Null(audit.OldMinimumSalary);
        Assert.Null(audit.OldAnnualMinimumSalary);
        Assert.Equal(1000m, audit.NewMinimumSalary);
        Assert.Equal(0.5m, audit.NewGrowthRate);
        Assert.Equal(0.9m, audit.NewProgressionRate);
        Assert.Equal(12_000m, audit.NewAnnualMinimumSalary);
        Assert.Equal(Now, audit.CreatedAt);
    }

    [SkippableFact]
    public async Task Updating_band_parameters_writes_an_updated_row_with_the_previous_values()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 10);
        SalaryBandService service = CreateService(context, tenant.Id);

        Assert.Equal(
            SalaryBandOutcome.Success,
            (await service.SetAsync(
                ValuationCategory.Administrative,
                1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id)).Outcome);

        Assert.Equal(
            SalaryBandOutcome.Success,
            (await service.SetAsync(
                ValuationCategory.Administrative,
                1500m, 0.4m, 0.8m, 18_000m, 0.4m, 0.8m, actor.Id)).Outcome);

        await using BplaboralDbContext fresh = database.CreateContext();
        SalaryBandAudit[] audits = await fresh.SalaryBandAudits
            .IgnoreQueryFilters()
            .OrderBy(audit => audit.Id)
            .ToArrayAsync();

        Assert.Equal(2, audits.Length);
        Assert.Equal(SalaryBandAudit.CreatedAction, audits[0].Action);
        Assert.Equal(SalaryBandAudit.UpdatedAction, audits[1].Action);
        Assert.Equal(1000m, audits[1].OldMinimumSalary);
        Assert.Equal(0.5m, audits[1].OldGrowthRate);
        Assert.Equal(0.9m, audits[1].OldProgressionRate);
        Assert.Equal(12_000m, audits[1].OldAnnualMinimumSalary);
        Assert.Equal(1500m, audits[1].NewMinimumSalary);
        Assert.Equal(0.4m, audits[1].NewGrowthRate);
        Assert.Equal(0.8m, audits[1].NewProgressionRate);
        Assert.Equal(18_000m, audits[1].NewAnnualMinimumSalary);
    }

    [SkippableFact]
    public async Task Rejected_parameter_values_write_no_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 10);

        SalaryBandResult result = await CreateService(context, tenant.Id).SetAsync(
            ValuationCategory.Administrative,
            0m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id);

        Assert.Equal(SalaryBandOutcome.InvalidParameters, result.Outcome);
        Assert.Empty(await context.SalaryBandParameters.IgnoreQueryFilters().ToArrayAsync());
        Assert.Empty(await context.SalaryBandAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Missing_scale_writes_no_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 10, withScale: false);

        SalaryBandResult result = await CreateService(context, tenant.Id).SetAsync(
            ValuationCategory.Administrative,
            1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id);

        Assert.Equal(SalaryBandOutcome.ScaleMissing, result.Outcome);
        Assert.Empty(await context.SalaryBandParameters.IgnoreQueryFilters().ToArrayAsync());
        Assert.Empty(await context.SalaryBandAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task An_actor_from_another_tenant_is_rejected_without_writes()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, _) = await SeedCustomerAsync(context, 10);
        (_, AppUser foreignActor) = await SeedCustomerAsync(context, 11);

        SalaryBandResult result = await CreateService(context, tenant.Id).SetAsync(
            ValuationCategory.Administrative,
            1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, foreignActor.Id);

        Assert.Equal(SalaryBandOutcome.InvalidActor, result.Outcome);
        Assert.Empty(await context.SalaryBandParameters.IgnoreQueryFilters().ToArrayAsync());
        Assert.Empty(await context.SalaryBandAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Reference_tenant_writes_no_audit_row()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 83);
        var reference = new SalaryBandService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, tenant.Id, TenantKind.ReferenceTest)),
            new FixedTimeProvider(Now));

        SalaryBandResult result = await reference.SetAsync(
            ValuationCategory.Administrative,
            1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id);

        Assert.Equal(SalaryBandOutcome.ReferenceTenant, result.Outcome);
        Assert.Empty(await context.SalaryBandAudits.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Audit_rows_are_scoped_to_the_active_tenant()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant tenant, AppUser actor) = await SeedCustomerAsync(context, 10);
        Assert.Equal(
            SalaryBandOutcome.Success,
            (await CreateService(context, tenant.Id).SetAsync(
                ValuationCategory.Administrative,
                1000m, 0.5m, 0.9m, 12_000m, 0.5m, 0.9m, actor.Id)).Outcome);

        await using BplaboralDbContext otherTenant = database.CreateContext(
            new TenantContext(true, false, 11, TenantKind.Customer));
        Assert.Empty(await otherTenant.SalaryBandAudits.ToArrayAsync());
    }

    private static SalaryBandService CreateService(BplaboralDbContext context, long tenantId)
    {
        return new SalaryBandService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedTimeProvider(Now));
    }

    private static async Task<(Tenant Tenant, AppUser Actor)> SeedCustomerAsync(
        BplaboralDbContext context,
        long tenantId,
        bool withScale = true)
    {
        Tenant tenant = Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}");
        AppUser actor = AppUser.Create(
            tenantId,
            $"audit-{tenantId}@example.invalid",
            $"audit-{tenantId}@example.invalid",
            "synthetic-hash",
            UserRole.Customer,
            false,
            null,
            false,
            Now);
        context.Tenants.Add(tenant);
        context.AppUsers.Add(actor);
        await context.SaveChangesAsync();

        Company company = Company.Create(tenantId, actor.Id, $"Empresa sintética {tenantId}", Now);
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        if (withScale)
        {
            SalaryScale scale = SalaryScale.Create(company.Id, ScaleCategory.Administrative, Now);
            context.SalaryScales.Add(scale);
            await context.SaveChangesAsync();
            context.SalaryScaleBands.AddRange(
                SalaryScaleBand.Create(scale.Id, new SalaryBand(0, 100, 1000m)),
                SalaryScaleBand.Create(scale.Id, new SalaryBand(101, 200, 1500m)),
                SalaryScaleBand.Create(scale.Id, new SalaryBand(201, 300, 2000m)));
            await context.SaveChangesAsync();
        }

        return (tenant, actor);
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

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}