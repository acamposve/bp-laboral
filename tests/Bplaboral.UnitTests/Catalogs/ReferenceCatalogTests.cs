using Bplaboral.Domain.Tenancy;

namespace Bplaboral.UnitTests.Catalogs;

public sealed class ReferenceCatalogTests
{
    [Fact]
    public void Catalog_item_normalizes_name_and_rename_updates_it()
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        CatalogItem item = CatalogItem.CreateSharedItem(reference, CatalogType.Sector, "  Sector Síntesis  ");

        Assert.Equal("Sector Síntesis", item.Name);
        Assert.Equal("sector síntesis", item.NormalizedName);

        item.Rename("  Otro Sector  ");
        Assert.Equal("Otro Sector", item.Name);
        Assert.Equal("otro sector", item.NormalizedName);
    }

    [Fact]
    public void Inactive_item_can_be_reactivated_by_domain_rule()
    {
        Tenant reference = Tenant.CreateReferenceTest(0, "Referencia sintética");
        CatalogItem item = CatalogItem.CreateReferenceItem(reference, CatalogType.Sector, "Interno");

        item.Deactivate();
        Assert.False(item.IsActive);
        item.Activate();
        Assert.True(item.IsActive);
    }
}