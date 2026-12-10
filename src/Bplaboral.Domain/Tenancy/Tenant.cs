namespace Bplaboral.Domain.Tenancy;

/// <summary>
/// A tenant registry entry. Customer tenants own customer data; reference/test tenants
/// (legacy 83, 0 and 1) are administrative evidence only.
/// </summary>
public sealed class Tenant
{
    /// <summary>The approved reference/test tenant that owns customer-readable shared catalogs.</summary>
    public const long SharedCatalogTenantId = 83;

    private Tenant()
    {
    }

    private Tenant(long id, string name, TenantKind kind, bool isActive, DateTimeOffset createdAt)
    {
        this.Id = id;
        this.Name = name;
        this.Kind = kind;
        this.IsActive = isActive;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public TenantKind Kind { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Tenant CreateCustomer(long id, string name, DateTimeOffset? createdAt = null)
    {
        return Create(id, name, TenantKind.Customer, createdAt);
    }

    public static Tenant CreateReferenceTest(long id, string name, DateTimeOffset? createdAt = null)
    {
        return Create(id, name, TenantKind.ReferenceTest, createdAt);
    }

    private static Tenant Create(
        long id,
        string name,
        TenantKind kind,
        DateTimeOffset? createdAt)
    {
        // 0 is the legacy reference/test bucket and is allowed only for ReferenceTest;
        // a customer tenant id must be positive.
        if (id < 0 || (kind == TenantKind.Customer && id == 0))
        {
            throw new ArgumentOutOfRangeException(nameof(id), "A tenant id is invalid for this kind.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A tenant name is required.", nameof(name));
        }

        return new Tenant(id, name.Trim(), kind, isActive: true, createdAt ?? DateTimeOffset.UtcNow);
    }
}