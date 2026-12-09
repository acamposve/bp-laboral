using Bplaboral.Application.Companies;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Companies;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-04 PostgreSQL tests: tenant-scoped profile, audit trail and server-side scale validation
/// (gap, overlap, invalid salary) without cross-company mixing. All data is synthetic.
/// </summary>
public sealed class CompanyProfileScalesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Profile_is_tenant_scoped_and_update_is_audited()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, Company company) = await SeedAsync(context);
        var service = CreateService(context, customer.Id);

        CompanyProfileView? before = await service.GetAsync();
        Assert.NotNull(before);
        Assert.Equal(company.Name, before!.Name);

        CompanyProfileResult result = await service.UpdateNameAsync(user.Id, "  Empresa actualizada  ");

        Assert.Equal(CompanyProfileOutcome.Success, result.Outcome);
        Assert.Equal("Empresa actualizada", (await context.Companies.IgnoreQueryFilters().AsNoTracking().SingleAsync()).Name);
        CompanyProfileView? after = await service.GetAsync();
        Assert.Equal("Empresa actualizada", after!.Name);
        CompanyProfileAudit audit = await context.CompanyProfileAudits.IgnoreQueryFilters().SingleAsync();
        Assert.Equal("ProfileNameUpdated", audit.Action);
        Assert.Equal("Empresa sintética", audit.OldValue);
        Assert.Equal("Empresa actualizada", audit.NewValue);
        Assert.Equal(user.Id, audit.ActorUserId);
    }

    [SkippableFact]
    public async Task Foreign_user_and_foreign_tenant_cannot_update_the_company()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, Company company) = await SeedAsync(context);
        var foreignUserService = CreateService(context, customer.Id);
        var foreignTenantService = CreateService(context, 11);

        Assert.Equal(CompanyProfileOutcome.UserNotInTenant, (await foreignUserService.UpdateNameAsync(999_999, "Empresa")).Outcome);
        Assert.Equal(CompanyProfileOutcome.UserNotInTenant, (await foreignTenantService.UpdateNameAsync(user.Id, "Empresa")).Outcome);
        Assert.Equal(company.Name, (await context.Companies.IgnoreQueryFilters().SingleAsync()).Name);
    }

    [SkippableFact]
    public async Task Reference_tenant_is_rejected()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var service = CreateService(context, 83, TenantKind.ReferenceTest);

        Assert.Equal(CompanyProfileOutcome.ReferenceTenant, (await service.UpdateNameAsync(1, "Empresa")).Outcome);
        Assert.Null(await service.GetAsync());
    }

    [SkippableFact]
    public async Task Valid_scale_is_stored_and_invalid_gap_or_overlap_does_not_replace_it()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, _) = await SeedAsync(context);
        var service = CreateService(context, customer.Id);

        CompanyProfileResult valid = await service.ReplaceScaleAsync(
            user.Id,
            ScaleCategory.Administrative,
            [new SalaryBand(0, 100, 1_500m), new SalaryBand(101, 200, 2_000m)]);
        Assert.Equal(CompanyProfileOutcome.Success, valid.Outcome);
        Assert.Equal(2, await context.SalaryScaleBands.IgnoreQueryFilters().CountAsync());

        CompanyProfileResult gap = await service.ReplaceScaleAsync(
            user.Id,
            ScaleCategory.Administrative,
            [new SalaryBand(0, 100, 1_500m), new SalaryBand(102, 200, 2_000m)]);
        Assert.Equal(CompanyProfileOutcome.InvalidScale, gap.Outcome);
        Assert.Equal(ScaleValidationError.Gap, gap.ScaleError);
        Assert.Equal(2, await context.SalaryScaleBands.IgnoreQueryFilters().CountAsync());

        CompanyProfileResult overlap = await service.ReplaceScaleAsync(
            user.Id,
            ScaleCategory.Administrative,
            [new SalaryBand(0, 100, 1_500m), new SalaryBand(100, 200, 2_000m)]);
        Assert.Equal(ScaleValidationError.Overlap, overlap.ScaleError);
        Assert.Equal(2, await context.SalaryScaleBands.IgnoreQueryFilters().CountAsync());

        CompanyProfileView profile = (await service.GetAsync())!;
        ScaleSummary summary = Assert.Single(profile.Scales);
        Assert.Equal(ScaleCategory.Administrative, summary.Category);
        Assert.Equal(2, summary.BandCount);
        Assert.Contains(await context.CompanyProfileAudits.IgnoreQueryFilters().ToArrayAsync(), audit => audit.Action == "ScaleAdministrativeUpdated");
    }

    [SkippableFact]
    public async Task Invalid_salary_is_rejected_without_creating_a_scale()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, _) = await SeedAsync(context);
        var service = CreateService(context, customer.Id);

        CompanyProfileResult result = await service.ReplaceScaleAsync(
            user.Id,
            ScaleCategory.Plant,
            [new SalaryBand(0, 100, 0m)]);

        Assert.Equal(ScaleValidationError.InvalidSalary, result.ScaleError);
        Assert.Empty(await context.SalaryScales.IgnoreQueryFilters().ToArrayAsync());
        Assert.Empty(await context.SalaryScaleBands.IgnoreQueryFilters().ToArrayAsync());
    }

    private static CompanyProfileService CreateService(
        BplaboralDbContext context,
        long tenantId,
        TenantKind kind = TenantKind.Customer)
    {
        return new CompanyProfileService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, kind)),
            new FixedTimeProvider(Now));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(Tenant Customer, AppUser User, Company Company)> SeedAsync(BplaboralDbContext context)
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        AppUser user = AppUser.Create(10, "profile@example.invalid", "profile@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        context.Tenants.AddRange(reference, customer);
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();
        Company company = Company.Create(10, user.Id, "Empresa sintética", Now);
        context.Companies.Add(company);
        await context.SaveChangesAsync();
        return (customer, user, company);
    }

    private sealed class FixedTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}