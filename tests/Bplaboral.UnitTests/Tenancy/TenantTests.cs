using Bplaboral.Domain.Tenancy;

namespace Bplaboral.UnitTests.Tenancy;

public sealed class TenantTests
{
    [Fact]
    public void Customer_and_reference_tenants_have_explicit_kinds()
    {
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético A");
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");

        Assert.Equal(TenantKind.Customer, customer.Kind);
        Assert.Equal(TenantKind.ReferenceTest, reference.Kind);
        Assert.True(customer.IsActive);
        Assert.True(reference.IsActive);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Tenant_id_must_be_positive(long id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tenant.CreateCustomer(id, "Cliente sintético"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Tenant_name_is_required(string name)
    {
        Assert.Throws<ArgumentException>(() => Tenant.CreateCustomer(10, name));
    }

    [Fact]
    public void Customer_catalog_items_belong_to_customer_tenants()
    {
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético A");
        CatalogItem item = CatalogItem.CreateCustomerItem(
            customer,
            CatalogType.Glossary,
            "Término sintético");

        Assert.False(item.IsShared);
        Assert.Equal(10, item.TenantId);
        Assert.Equal(CatalogType.Glossary, item.CatalogType);
    }

    [Fact]
    public void Shared_catalog_items_require_a_reference_tenant()
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        CatalogItem shared = CatalogItem.CreateSharedItem(
            reference,
            CatalogType.Competency,
            "Competencia sintética");

        Assert.True(shared.IsShared);
        Assert.Equal(83, shared.TenantId);

        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético A");
        Assert.Throws<InvalidOperationException>(() => CatalogItem.CreateSharedItem(
            customer,
            CatalogType.Competency,
            "No permitido"));
    }

    [Fact]
    public void Customer_catalog_items_cannot_be_owned_by_a_reference_tenant()
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");

        Assert.Throws<InvalidOperationException>(() => CatalogItem.CreateCustomerItem(
            reference,
            CatalogType.Glossary,
            "No permitido"));
    }
}