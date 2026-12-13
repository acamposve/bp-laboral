namespace Bplaboral.Domain.Benefits;

/// <summary>
/// T4-01: tenant-scoped organizational level used as the benefit matrix axis. Names are unique
/// per tenant (normalized) and the display order is unique per tenant; a level is deactivated,
/// never deleted, so historical assignments keep their label.
/// </summary>
public sealed class OrganizationalLevel
{
    public const int MaxNameLength = 200;

    public const int MinOrder = 0;

    public const int MaxOrder = 999;

    private OrganizationalLevel()
    {
    }

    private OrganizationalLevel(long tenantId, string name, int order, DateTimeOffset now)
    {
        this.TenantId = tenantId;
        this.Name = name;
        this.NormalizedName = Normalize(name);
        this.Order = order;
        this.IsActive = true;
        this.CreatedAt = now;
        this.UpdatedAt = now;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Upper-cased invariant name used by the per-tenant uniqueness index.</summary>
    public string NormalizedName { get; private set; } = string.Empty;

    /// <summary>Display order inside the tenant; unique among the tenant's levels.</summary>
    public int Order { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static OrganizationalLevel Create(long tenantId, string name, int order, DateTimeOffset now)
    {
        Validate(tenantId, name, order);
        return new OrganizationalLevel(tenantId, name.Trim(), order, now);
    }

    public void Update(string name, int order, DateTimeOffset now)
    {
        Validate(this.TenantId, name, order);
        this.Name = name.Trim();
        this.NormalizedName = Normalize(name);
        this.Order = order;
        this.UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        if (!this.IsActive)
        {
            return;
        }

        this.IsActive = false;
        this.UpdatedAt = now;
    }

    public void Reactivate(DateTimeOffset now)
    {
        if (this.IsActive)
        {
            return;
        }

        this.IsActive = true;
        this.UpdatedAt = now;
    }

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    private static void Validate(long tenantId, string name, int order)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A level name is required and must be at most 200 characters.", nameof(name));
        }

        if (order is < MinOrder or > MaxOrder)
        {
            throw new ArgumentOutOfRangeException(nameof(order), "The level order must be within 0–999.");
        }
    }
}