using Bplaboral.Domain.Tenancy;

namespace Bplaboral.UnitTests.Catalogs;

public sealed class SharedCatalogContractTests
{
    [Fact]
    public void Shared_catalog_owner_is_reference_tenant_83()
    {
        Assert.Equal(83, Tenant.SharedCatalogTenantId);
    }

    [Fact]
    public void Shared_item_requires_reference_owner_and_is_active_by_default()
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        CatalogItem item = CatalogItem.CreateSharedItem(reference, CatalogType.Sector, "Sector sintético");

        Assert.True(item.IsShared);
        Assert.True(item.IsActive);
        Assert.Equal(83, item.TenantId);
    }

    [Fact]
    public void Customer_item_cannot_be_shared()
    {
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");

        Assert.Throws<InvalidOperationException>(() =>
            CatalogItem.CreateSharedItem(customer, CatalogType.Sector, "Sector sintético"));
    }
}