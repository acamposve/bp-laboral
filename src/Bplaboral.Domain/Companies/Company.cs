namespace Bplaboral.Domain.Companies;

/// <summary>
/// Tenant-owned company created by the onboarding workflow. Scale assignment is deliberately
/// absent here; T1-04 owns that profile step.
/// </summary>
public sealed class Company
{
    private Company()
    {
    }

    private Company(
        long tenantId,
        long adminUserId,
        string name,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.AdminUserId = adminUserId;
        this.Name = name;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long AdminUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void UpdateName(string name, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("A company name is required and must be at most 200 characters.", nameof(name));
        }

        this.Name = name.Trim();
        this.UpdatedAt = now;
    }

    public static Company Create(
        long tenantId,
        long adminUserId,
        string name,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (adminUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adminUserId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("A company name is required and must be at most 200 characters.", nameof(name));
        }

        DateTimeOffset now = createdAt ?? DateTimeOffset.UtcNow;
        return new Company(tenantId, adminUserId, name.Trim(), now);
    }
}