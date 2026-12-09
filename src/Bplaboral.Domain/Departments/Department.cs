namespace Bplaboral.Domain.Departments;

/// <summary>Tenant-owned department used only for data-scope relations.</summary>
public sealed class Department
{
    private Department()
    {
    }

    private Department(long tenantId, string name, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Name = name;
        this.IsActive = true;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Deactivate()
    {
        this.IsActive = false;
    }

    public static Department Create(long tenantId, string name, DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException("A department name is required and must be at most 200 characters.", nameof(name));
        }

        return new Department(tenantId, name.Trim(), createdAt ?? DateTimeOffset.UtcNow);
    }
}

/// <summary>
/// Explicit user-to-department grant. TenantId is duplicated deliberately so composite FKs can
/// prove both the user and the department belong to the same tenant.
/// </summary>
public sealed class UserDepartmentAccess
{
    private UserDepartmentAccess()
    {
    }

    private UserDepartmentAccess(long tenantId, long userId, long departmentId, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.UserId = userId;
        this.DepartmentId = departmentId;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long UserId { get; private set; }

    public long DepartmentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static UserDepartmentAccess Create(
        long tenantId,
        long userId,
        long departmentId,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0 || userId <= 0 || departmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        return new UserDepartmentAccess(tenantId, userId, departmentId, createdAt ?? DateTimeOffset.UtcNow);
    }
}