using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Catalogs;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-11 PostgreSQL tests: only active shared rows owned by tenant 83 are visible; internal
/// reference rows, 0/1 rows and customer rows never leak. Synthetic catalogs only.
/// </summary>
public sealed class SharedCatalogTests
{
    [SkippableFact]
    public async Task Customer_sees_only_active_shared_rows_owned_by_83()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        SeedCatalog(context);
        await context.SaveChangesAsync();
        var service = CreateService(context, 10, TenantKind.Customer);

        IReadOnlyList<SharedCatalogItemView> rows = await service.GetAsync(null);

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, row => row.Name == "Sector compartido" && row.CatalogType == CatalogType.Sector);
        Assert.Contains(rows, row => row.Name == "Producto compartido" && row.CatalogType == CatalogType.ProductService);
    }

    [SkippableFact]
    public async Task Type_filter_is_server_side_and_customer_private_rows_are_excluded()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        SeedCatalog(context);
        await context.SaveChangesAsync();
        var service = CreateService(context, 10, TenantKind.Customer);

        IReadOnlyList<SharedCatalogItemView> products = await service.GetAsync(CatalogType.ProductService);
        Assert.Single(products);
        Assert.Equal(CatalogType.ProductService, products[0].CatalogType);

        Assert.Empty(await service.GetAsync(CatalogType.Glossary));
    }

    [SkippableFact]
    public async Task Reference_non_admin_gets_no_shared_rows()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        SeedCatalog(context);
        await context.SaveChangesAsync();
        var service = CreateService(context, 83, TenantKind.ReferenceTest);

        Assert.Empty(await service.GetAsync(null));
    }

    [SkippableFact]
    public async Task Another_customer_sees_the_same_shared_catalog_but_not_customer_rows()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        SeedCatalog(context);
        await context.SaveChangesAsync();
        var serviceA = CreateService(context, 10, TenantKind.Customer);
        var serviceB = CreateService(context, 11, TenantKind.Customer);

        IReadOnlyList<SharedCatalogItemView> a = await serviceA.GetAsync(null);
        IReadOnlyList<SharedCatalogItemView> b = await serviceB.GetAsync(null);

        Assert.Equal(a.Select(row => row.Id), b.Select(row => row.Id));
        Assert.All(a, row => Assert.DoesNotContain(row.Name, new[] { "Privado cliente 10", "Interno 83", "Compartido 0" }));
    }

    private static SharedCatalogService CreateService(BplaboralDbContext context, long tenantId, TenantKind kind)
    {
        return new SharedCatalogService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, kind)));
    }

    private static void SeedCatalog(BplaboralDbContext context)
    {
        Tenant reference83 = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant reference0 = Tenant.CreateReferenceTest(0, "Referencia 0 sintética");
        Tenant reference1 = Tenant.CreateReferenceTest(1, "Referencia 1 sintética");
        Tenant customer10 = Tenant.CreateCustomer(10, "Cliente sintético 10");
        Tenant customer11 = Tenant.CreateCustomer(11, "Cliente sintético 11");
        context.Tenants.AddRange(reference83, reference0, reference1, customer10, customer11);

        context.CatalogItems.AddRange(
            CatalogItem.CreateSharedItem(reference83, CatalogType.Sector, "Sector compartido"),
            CatalogItem.CreateSharedItem(reference83, CatalogType.ProductService, "Producto compartido"),
            CatalogItem.CreateSharedItem(reference0, CatalogType.Sector, "Compartido 0"),
            CatalogItem.CreateSharedItem(reference1, CatalogType.Glossary, "Compartido 1"),
            CatalogItem.CreateReferenceItem(reference83, CatalogType.Sector, "Interno 83"),
            CatalogItem.CreateCustomerItem(customer10, CatalogType.Sector, "Privado cliente 10"));

        CatalogItem inactive = CatalogItem.CreateSharedItem(reference83, CatalogType.Competency, "Inactivo");
        inactive.Deactivate();
        context.CatalogItems.Add(inactive);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}