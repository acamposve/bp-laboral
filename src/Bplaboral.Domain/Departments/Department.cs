namespace Bplaboral.Domain.Departments;

/// <summary>
/// T2-01: explicit department category replacing the legacy boolean `ca`. The legacy column
/// stored 1 (workshop) / 2 (administrative); the mapping is fixed and quarantined on import.
/// </summary>
public enum DepartmentCategory
{
    Administrative = 1,
    Workshop = 2,
}

/// <summary>
/// Department aggregate. Uniqueness is tenant + category + normalized name (T2-01); the
/// category is immutable after creation so dependent jobs/valuations never change meaning
/// silently (the legacy PHP allowed silent category edits).
/// </summary>
public sealed class Department
{
    public const int MaxNameLength = 200;

    private Department()
    {
    }

    private Department(long tenantId, string name, string normalizedName, DepartmentCategory category, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Name = name;
        this.NormalizedName = normalizedName;
        this.Category = category;
        this.IsActive = true;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public DepartmentCategory Category { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Deactivate()
    {
        this.IsActive = false;
    }

    public void Reactivate()
    {
        this.IsActive = true;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A department name is required and must be at most 200 characters.", nameof(name));
        }

        this.Name = name.Trim();
        this.NormalizedName = Normalize(this.Name);
    }

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();

    public static Department Create(
        long tenantId,
        string name,
        DepartmentCategory category,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A department name is required and must be at most 200 characters.", nameof(name));
        }

        string trimmed = name.Trim();
        return new Department(tenantId, trimmed, Normalize(trimmed), category, createdAt ?? DateTimeOffset.UtcNow);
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