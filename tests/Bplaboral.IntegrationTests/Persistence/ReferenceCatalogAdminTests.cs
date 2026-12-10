using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Catalogs;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-12 PostgreSQL tests: admin-only reference catalog CRUD, shared only on 83, internal only
/// on 0/1, customer catalogs unreachable, inactive rows handled. Synthetic data only.
/// </summary>
public sealed class ReferenceCatalogAdminTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Admin_creates_shared_83_and_internal_0_without_crossing_customers()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var admin = CreateService(context, 83, isAdmin: true);

        ReferenceCatalogResult shared = await admin.CreateAsync(83, CatalogType.Sector, "Sector referencia", isShared: true);
        ReferenceCatalogResult internal0 = await admin.CreateAsync(0, CatalogType.Sector, "Sector interno", isShared: false);

        Assert.Equal(ReferenceCatalogOutcome.Success, shared.Outcome);
        Assert.True(shared.Item!.IsShared);
        Assert.Equal(ReferenceCatalogOutcome.Success, internal0.Outcome);
        Assert.False(internal0.Item!.IsShared);
        Assert.Equal(ReferenceCatalogOutcome.InvalidShared, (await admin.CreateAsync(0, CatalogType.Sector, "No compartido", isShared: true)).Outcome);
        Assert.Equal(ReferenceCatalogOutcome.InvalidTenant, (await admin.CreateAsync(10, CatalogType.Sector, "Cliente", isShared: false)).Outcome);
    }

    [SkippableFact]
    public async Task Duplicate_names_are_case_insensitively_rejected_and_rename_is_checked()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var admin = CreateService(context, 83, isAdmin: true);

        ReferenceCatalogResult first = await admin.CreateAsync(83, CatalogType.Sector, "Sector Referencia", isShared: true);
        Assert.Equal(ReferenceCatalogOutcome.Success, first.Outcome);
        Assert.Equal(ReferenceCatalogOutcome.Duplicate, (await admin.CreateAsync(83, CatalogType.Sector, "  sector referencia  ", isShared: true)).Outcome);

        ReferenceCatalogResult second = await admin.CreateAsync(83, CatalogType.Sector, "Otro Sector", isShared: true);
        Assert.Equal(ReferenceCatalogOutcome.Duplicate, (await admin.RenameAsync(second.Item!.Id, "SECTOR REFERENCIA")).Outcome);
        Assert.Equal(ReferenceCatalogOutcome.Success, (await admin.RenameAsync(second.Item.Id, "Sector Renombrado")).Outcome);
    }

    [SkippableFact]
    public async Task Admin_deactivates_shared_row_and_customer_read_path_hides_it()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var admin = CreateService(context, 83, isAdmin: true);
        ReferenceCatalogResult created = await admin.CreateAsync(83, CatalogType.Sector, "Sector compartido", isShared: true);
        var customerCatalog = new SharedCatalogService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, 10, TenantKind.Customer)));

        Assert.Single(await customerCatalog.GetAsync(CatalogType.Sector));
        Assert.Equal(ReferenceCatalogOutcome.Success, (await admin.DeactivateAsync(created.Item!.Id)).Outcome);
        Assert.Empty(await customerCatalog.GetAsync(CatalogType.Sector));
        Assert.Equal(ReferenceCatalogOutcome.Success, (await admin.ActivateAsync(created.Item.Id)).Outcome);
        Assert.Single(await customerCatalog.GetAsync(CatalogType.Sector));
    }

    [SkippableFact]
    public async Task Non_admin_cannot_list_or_mutate_and_customer_rows_are_not_found()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var customer = CreateService(context, 10, isAdmin: false);
        var admin = CreateService(context, 83, isAdmin: true);
        CatalogItem customerItem = await context.CatalogItems.IgnoreQueryFilters()
            .SingleAsync(item => item.Name == "Privado cliente");

        Assert.Empty(await customer.ListAsync(83, null));
        Assert.Equal(ReferenceCatalogOutcome.NotAdministrator, (await customer.CreateAsync(83, CatalogType.Sector, "No", true)).Outcome);
        Assert.Equal(ReferenceCatalogOutcome.NotFound, (await admin.RenameAsync(customerItem.Id, "No permitido")).Outcome);
    }

    private static ReferenceCatalogAdminService CreateService(BplaboralDbContext context, long tenantId, bool isAdmin)
    {
        return new ReferenceCatalogAdminService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, isAdmin, tenantId, TenantKind.ReferenceTest)));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task SeedAsync(BplaboralDbContext context)
    {
        Tenant ref83 = Tenant.CreateReferenceTest(83, "Referencia 83");
        Tenant ref0 = Tenant.CreateReferenceTest(0, "Referencia 0");
        Tenant ref1 = Tenant.CreateReferenceTest(1, "Referencia 1");
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        context.Tenants.AddRange(ref83, ref0, ref1, customer);
        context.CatalogItems.Add(CatalogItem.CreateCustomerItem(customer, CatalogType.Sector, "Privado cliente"));
        await context.SaveChangesAsync();
    }

    private sealed class FixedTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}