using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-02 cross-tenant matrix against real PostgreSQL. All data is synthetic.
/// </summary>
public sealed class TenantIsolationTests
{
    [SkippableFact]
    public async Task Customer_queries_see_only_their_tenant_and_shared_catalogs()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await SeedAsync(database);

        await using BplaboralDbContext customerA = CreateContext(
            database, new TenantContext(true, false, 10, TenantKind.Customer));
        Tenant[] tenants = await customerA.Tenants.OrderBy(t => t.Id).ToArrayAsync();
        CatalogItem[] items = await customerA.CatalogItems.OrderBy(i => i.Id).ToArrayAsync();

        Assert.Equal([10L], tenants.Select(t => t.Id));
        Assert.All(items, item => Assert.True(item.IsShared || item.TenantId == 10));
        Assert.DoesNotContain(items, item => item.TenantId == 83 && !item.IsShared);
        Assert.DoesNotContain(items, item => item.TenantId is 0 or 1 or 11);
        Assert.Equal(4, items.Count(item => item.IsShared));
    }

    [SkippableFact]
    public async Task Customer_queries_are_isolated_from_other_customers()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await SeedAsync(database);

        await using BplaboralDbContext customerA = CreateContext(
            database, new TenantContext(true, false, 10, TenantKind.Customer));
        await using BplaboralDbContext customerB = CreateContext(
            database, new TenantContext(true, false, 11, TenantKind.Customer));

        long[] aPrivateIds = await customerA.CatalogItems
            .Where(i => !i.IsShared)
            .Select(i => i.Id)
            .ToArrayAsync();
        long[] bPrivateIds = await customerB.CatalogItems
            .Where(i => !i.IsShared)
            .Select(i => i.Id)
            .ToArrayAsync();

        Assert.DoesNotContain(11, await customerA.Tenants.Select(t => t.Id).ToArrayAsync());
        Assert.DoesNotContain(10, await customerB.Tenants.Select(t => t.Id).ToArrayAsync());
        Assert.Empty(aPrivateIds.Intersect(bPrivateIds));
        Assert.Single(aPrivateIds);
        Assert.Single(bPrivateIds);
    }

    [SkippableFact]
    public async Task Reference_test_principal_without_admin_policy_cannot_read_operational_rows()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await SeedAsync(database);

        await using BplaboralDbContext reference83 = CreateContext(
            database, new TenantContext(true, false, 83, TenantKind.ReferenceTest));
        CatalogItem[] items = await reference83.CatalogItems.ToArrayAsync();

        Assert.Empty(await reference83.Tenants.ToArrayAsync());
        Assert.DoesNotContain(items, item => item.TenantId == 83 && !item.IsShared);
        Assert.DoesNotContain(items, item => item.TenantId is 0 or 1);
        Assert.All(items, item => Assert.True(item.IsShared));
    }

    [SkippableFact]
    public async Task Platform_admin_sees_reference_and_test_tenants_and_items()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await SeedAsync(database);

        await using BplaboralDbContext admin = CreateContext(
            database, new TenantContext(true, true, null, null));

        long[] tenantIds = await admin.Tenants.OrderBy(t => t.Id).Select(t => t.Id).ToArrayAsync();
        CatalogItem[] items = await admin.CatalogItems.ToArrayAsync();

        Assert.Equal([0L, 1L, 10L, 11L, 83L], tenantIds);
        Assert.Contains(items, item => item.TenantId == 83 && !item.IsShared);
        Assert.Contains(items, item => item.TenantId == 0);
        Assert.Contains(items, item => item.TenantId == 1);
    }

    [SkippableFact]
    public async Task Unauthenticated_context_reads_no_rows()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await SeedAsync(database);

        await using BplaboralDbContext anonymous = CreateContext(database, TenantContext.Anonymous);

        Assert.Empty(await anonymous.Tenants.ToArrayAsync());
        Assert.Empty(await anonymous.CatalogItems.ToArrayAsync());
    }

    private static BplaboralDbContext CreateContext(PostgresTestDatabase database, ITenantContext context)
    {
        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(new DatabaseOptions { ConnectionString = database.ConnectionString });
        return new BplaboralDbContext(builder.Options, new FixedTenantContextAccessor(context));
    }

    private static async Task SeedAsync(PostgresTestDatabase database)
    {
        await using BplaboralDbContext context = CreateContext(
            database, new TenantContext(false, true, null, null));
        await context.Database.MigrateAsync();

        Tenant customerA = Tenant.CreateCustomer(10, "Cliente sintético A");
        Tenant customerB = Tenant.CreateCustomer(11, "Cliente sintético B");
        Tenant reference83 = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant reference0 = Tenant.CreateReferenceTest(0, "Bucket sintético 0");
        Tenant reference1 = Tenant.CreateReferenceTest(1, "Bucket sintético 1");

        context.Tenants.AddRange(customerA, customerB, reference83, reference0, reference1);

        context.CatalogItems.AddRange(
            CatalogItem.CreateSharedItem(reference83, CatalogType.Competency, "Competencia sintética"),
            CatalogItem.CreateSharedItem(reference83, CatalogType.Sector, "Sector sintético"),
            CatalogItem.CreateSharedItem(reference83, CatalogType.ProductService, "Producto sintético"),
            CatalogItem.CreateSharedItem(reference83, CatalogType.Glossary, "Término sintético"),
            CatalogItem.CreateReferenceItem(reference83, CatalogType.Glossary, "Operativo sintético 83"),
            CatalogItem.CreateReferenceItem(reference0, CatalogType.Glossary, "Operativo sintético 0"),
            CatalogItem.CreateReferenceItem(reference1, CatalogType.Glossary, "Operativo sintético 1"),
            CatalogItem.CreateCustomerItem(customerA, CatalogType.Glossary, "Privado sintético A"),
            CatalogItem.CreateCustomerItem(customerB, CatalogType.Glossary, "Privado sintético B"));

        await context.SaveChangesAsync();
    }

    private sealed class FixedTenantContextAccessor(ITenantContext context) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = context;
    }
}