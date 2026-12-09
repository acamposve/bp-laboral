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
/// T1-03 PostgreSQL tests. The shared catalog rows and tenant/users are synthetic; no real
/// company data is used.
/// </summary>
public sealed class CompanyOnboardingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Onboarding_creates_company_links_and_default_matrices_atomically()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, CatalogItem sector, CatalogItem product) = await SeedAsync(context);
        var service = new CompanyOnboardingService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, customer.Id, TenantKind.Customer)),
            new FixedTimeProvider(Now));

        CompanyOnboardingResult result = await service.OnboardAsync(user.Id, "Empresa sintética", sector.Id, product.Id);

        Assert.Equal(CompanyOnboardingOutcome.Created, result.Outcome);
        Company company = await context.Companies.IgnoreQueryFilters().SingleAsync(entity => entity.TenantId == customer.Id);
        Assert.Equal(user.Id, company.AdminUserId);
        Assert.Single(await context.CompanySectors.IgnoreQueryFilters().Where(link => link.CompanyId == company.Id).ToArrayAsync());
        Assert.Single(await context.CompanyProductServices.IgnoreQueryFilters().Where(link => link.CompanyId == company.Id).ToArrayAsync());
        CompanyMatrix[] matrices = await context.CompanyMatrices.IgnoreQueryFilters().Where(matrix => matrix.CompanyId == company.Id).ToArrayAsync();
        Assert.Equal(2, matrices.Length);
        Assert.Contains(matrices, matrix => matrix.MatrixType == CompanyMatrixType.Results);
        Assert.Contains(matrices, matrix => matrix.MatrixType == CompanyMatrixType.Hierarchy);
        Assert.All(matrices, matrix => Assert.Equal("{}", matrix.PayloadJson));
    }

    [SkippableFact]
    public async Task Invalid_catalog_selection_does_not_create_a_partial_company()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, CatalogItem sector, _) = await SeedAsync(context);
        var service = new CompanyOnboardingService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, customer.Id, TenantKind.Customer)),
            new FixedTimeProvider(Now));

        CompanyOnboardingResult result = await service.OnboardAsync(user.Id, "Empresa sintética", sector.Id, 999_999);

        Assert.Equal(CompanyOnboardingOutcome.InvalidProductService, result.Outcome);
        Assert.Empty(await context.Companies.IgnoreQueryFilters().ToArrayAsync());
        Assert.Empty(await context.CompanyMatrices.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Duplicate_onboarding_is_rejected_without_a_second_company()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, CatalogItem sector, CatalogItem product) = await SeedAsync(context);
        var service = new CompanyOnboardingService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, customer.Id, TenantKind.Customer)),
            new FixedTimeProvider(Now));

        Assert.Equal(CompanyOnboardingOutcome.Created, (await service.OnboardAsync(user.Id, "Empresa sintética", sector.Id, product.Id)).Outcome);
        Assert.Equal(CompanyOnboardingOutcome.AlreadyExists, (await service.OnboardAsync(user.Id, "Otra empresa", sector.Id, product.Id)).Outcome);
        Assert.Single(await context.Companies.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Reference_tenant_and_foreign_user_are_rejected()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (Tenant customer, AppUser user, CatalogItem sector, CatalogItem product) = await SeedAsync(context);
        Tenant reference = await context.Tenants.IgnoreQueryFilters().SingleAsync(tenant => tenant.Id == 83);

        var referenceService = new CompanyOnboardingService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, reference.Id, TenantKind.ReferenceTest)),
            new FixedTimeProvider(Now));
        var foreignService = new CompanyOnboardingService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, 11, TenantKind.Customer)),
            new FixedTimeProvider(Now));

        Assert.Equal(CompanyOnboardingOutcome.ReferenceTenant, (await referenceService.OnboardAsync(user.Id, "Empresa sintética", sector.Id, product.Id)).Outcome);
        Assert.Equal(CompanyOnboardingOutcome.UserNotInTenant, (await foreignService.OnboardAsync(user.Id, "Empresa sintética", sector.Id, product.Id)).Outcome);
        Assert.Empty(await context.Companies.IgnoreQueryFilters().ToArrayAsync());
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(Tenant Customer, AppUser User, CatalogItem Sector, CatalogItem Product)> SeedAsync(
        BplaboralDbContext context)
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        CatalogItem sector = CatalogItem.CreateSharedItem(reference, CatalogType.Sector, "Sector sintético");
        CatalogItem product = CatalogItem.CreateSharedItem(reference, CatalogType.ProductService, "Producto sintético");
        AppUser user = AppUser.Create(10, "onboarding@example.invalid", "onboarding@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        context.Tenants.AddRange(reference, customer);
        context.CatalogItems.AddRange(sector, product);
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();
        return (customer, user, sector, product);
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