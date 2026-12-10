namespace Bplaboral.Domain.Tenancy;

/// <summary>
/// Base catalog entry for Slice 1. A shared row must belong to a reference/test tenant and is
/// read-only to customers; a customer row belongs to exactly one customer tenant.
/// </summary>
public sealed class CatalogItem
{
    private CatalogItem()
    {
    }

    private CatalogItem(
        long tenantId,
        CatalogType catalogType,
        string name,
        bool isShared,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.CatalogType = catalogType;
        this.Name = name;
        this.NormalizedName = name.ToLowerInvariant();
        this.IsShared = isShared;
        this.IsActive = true;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public CatalogType CatalogType { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    /// <summary>True only for the approved read-only shared catalogs.</summary>
    public bool IsShared { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static CatalogItem CreateCustomerItem(
        Tenant owner,
        CatalogType catalogType,
        string name,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.Customer)
        {
            throw new InvalidOperationException("Customer catalog items must belong to a customer tenant.");
        }

        return Create(owner, catalogType, name, isShared: false, createdAt);
    }

    public static CatalogItem CreateSharedItem(
        Tenant owner,
        CatalogType catalogType,
        string name,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.ReferenceTest)
        {
            throw new InvalidOperationException("Shared catalog items must belong to a reference/test tenant.");
        }

        return Create(owner, catalogType, name, isShared: true, createdAt);
    }

    public void Deactivate()
    {
        this.IsActive = false;
    }

    public void Activate()
    {
        this.IsActive = true;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("A catalog item name is required and must be at most 200 characters.", nameof(name));
        }

        this.Name = name.Trim();
        this.NormalizedName = this.Name.ToLowerInvariant();
    }

    /// <summary>Operational/reference row for a reference/test tenant; never shared.</summary>
    public static CatalogItem CreateReferenceItem(
        Tenant owner,
        CatalogType catalogType,
        string name,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.ReferenceTest)
        {
            throw new InvalidOperationException("Reference catalog rows must belong to a reference/test tenant.");
        }

        return Create(owner, catalogType, name, isShared: false, createdAt);
    }

    private static CatalogItem Create(
        Tenant owner,
        CatalogType catalogType,
        string name,
        bool isShared,
        DateTimeOffset? createdAt)
    {
        if (!Enum.IsDefined(catalogType))
        {
            throw new ArgumentOutOfRangeException(nameof(catalogType));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("A catalog item name is required and must be at most 200 characters.", nameof(name));
        }

        return new CatalogItem(
            owner.Id,
            catalogType,
            name.Trim(),
            isShared,
            createdAt ?? DateTimeOffset.UtcNow);
    }
}