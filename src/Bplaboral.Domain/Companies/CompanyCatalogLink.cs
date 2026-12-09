namespace Bplaboral.Domain.Companies;

/// <summary>Sector selected during onboarding; the catalog item must be shared and active.</summary>
public sealed class CompanySector
{
    private CompanySector()
    {
    }

    private CompanySector(long companyId, long catalogItemId)
    {
        this.CompanyId = companyId;
        this.CatalogItemId = catalogItemId;
    }

    public long Id { get; private set; }

    public long CompanyId { get; private set; }

    public long CatalogItemId { get; private set; }

    public static CompanySector Create(long companyId, long catalogItemId)
    {
        if (companyId <= 0 || catalogItemId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(companyId));
        }

        return new CompanySector(companyId, catalogItemId);
    }
}

/// <summary>Product/service selected during onboarding; same shared catalog rule as sectors.</summary>
public sealed class CompanyProductService
{
    private CompanyProductService()
    {
    }

    private CompanyProductService(long companyId, long catalogItemId)
    {
        this.CompanyId = companyId;
        this.CatalogItemId = catalogItemId;
    }

    public long Id { get; private set; }

    public long CompanyId { get; private set; }

    public long CatalogItemId { get; private set; }

    public static CompanyProductService Create(long companyId, long catalogItemId)
    {
        if (companyId <= 0 || catalogItemId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(companyId));
        }

        return new CompanyProductService(companyId, catalogItemId);
    }
}