namespace Bplaboral.Domain.Departments;

/// <summary>
/// T2-05: job (legacy `cargo`) aggregate. A job belongs to exactly one tenant, one department
/// and one category, and the department's category must match the job's category. Uniqueness
/// is tenant + department + category + normalized name. Score/grade are optional at creation
/// but validated when present; grade derivation (re-grade workflow) stays gated behind D-02,
/// so grades are stored as provided and never derived here.
/// </summary>
public sealed class JobRole
{
    public const int MaxNameLength = 200;
    public const int MaxGradeLength = 20;

    private JobRole()
    {
    }

    private JobRole(
        long tenantId,
        long departmentId,
        DepartmentCategory category,
        string name,
        string normalizedName,
        int? score,
        string? grade,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.DepartmentId = departmentId;
        this.Category = category;
        this.Name = name;
        this.NormalizedName = normalizedName;
        this.Score = score;
        this.Grade = grade;
        this.IsActive = true;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long DepartmentId { get; private set; }

    public DepartmentCategory Category { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public int? Score { get; private set; }

    public string? Grade { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Reporting line (T2-05 extension): the job this one reports to, within the same tenant. Null = top of its line.</summary>
    public long? ParentJobRoleId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Rename(string name)
    {
        ValidateName(name);
        this.Name = name.Trim();
        this.NormalizedName = Normalize(this.Name);
        this.Touch();
    }

    public void AssignScore(int? score)
    {
        if (score is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "A job score must be zero or positive.");
        }

        this.Score = score;
        this.Touch();
    }

    public void AssignGrade(string? grade)
    {
        if (string.IsNullOrWhiteSpace(grade))
        {
            this.Grade = null;
        }
        else
        {
            string trimmed = grade.Trim();
            if (trimmed.Length > MaxGradeLength)
            {
                throw new ArgumentException($"A job grade must be at most {MaxGradeLength} characters.", nameof(grade));
            }

            this.Grade = trimmed;
        }

        this.Touch();
    }

    public void Deactivate()
    {
        this.IsActive = false;
        this.Touch();
    }

    public void Reactivate()
    {
        this.IsActive = true;
        this.Touch();
    }

    /// <summary>
    /// Assigns or clears the reporting line. Self-reference is rejected here; cycle
    /// detection needs the whole chain and belongs to the application service.
    /// </summary>
    public void AssignParent(long? parentJobRoleId)
    {
        if (parentJobRoleId == this.Id)
        {
            throw new ArgumentException("A job cannot report to itself.", nameof(parentJobRoleId));
        }

        this.ParentJobRoleId = parentJobRoleId;
        this.Touch();
    }

    private void Touch() => this.UpdatedAt = DateTimeOffset.UtcNow;

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();

    public static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A job name is required and must be at most 200 characters.", nameof(name));
        }
    }

    public static JobRole Create(
        long tenantId,
        long departmentId,
        DepartmentCategory departmentCategory,
        string name,
        int? score = null,
        string? grade = null,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (departmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(departmentId));
        }

        if (!Enum.IsDefined(departmentCategory))
        {
            throw new ArgumentOutOfRangeException(nameof(departmentCategory));
        }

        ValidateName(name);
        DateTimeOffset now = createdAt ?? DateTimeOffset.UtcNow;
        var job = new JobRole(tenantId, departmentId, departmentCategory, name.Trim(), Normalize(name), null, null, now);
        if (score is not null)
        {
            job.AssignScore(score);
        }

        if (!string.IsNullOrWhiteSpace(grade))
        {
            job.AssignGrade(grade);
        }

        return job;
    }
}