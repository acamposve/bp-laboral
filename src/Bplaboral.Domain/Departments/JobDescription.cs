namespace Bplaboral.Domain.Departments;

/// <summary>
/// T2-06: structured job description, one per job (cargo). Plain text only — the legacy
/// rich-text generation is quarantined by the ETL slice, never merged here. The category
/// mirrors the job's category so admin/workshop forms render only relevant sections.
/// </summary>
public sealed class JobDescription
{
    public const int MaxItemLength = 1000;
    public const int MaxItemsPerSection = 15;

    private JobDescription()
    {
    }

    private JobDescription(long tenantId, long jobRoleId, DepartmentCategory category, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.JobRoleId = jobRoleId;
        this.Category = category;
        this.Status = JobDescriptionStatus.Draft;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long JobRoleId { get; private set; }

    public DepartmentCategory Category { get; private set; }

    public JobDescriptionStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<JobDescriptionItem> items = [];

    public IReadOnlyList<JobDescriptionItem> Items => this.items;

    /// <summary>Infrastructure-only: appends an ordered item during a transactional save.</summary>
    public void AddItem(JobDescriptionItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        this.items.Add(item);
        this.Touch();
    }

    /// <summary>Sections relevant for the description's category (T2-07: forms render only these).</summary>
    public static IReadOnlyList<JobDescriptionSection> RelevantSections(DepartmentCategory category) =>
        category == DepartmentCategory.Workshop
            ? [JobDescriptionSection.Purpose, JobDescriptionSection.Functions, JobDescriptionSection.Activities, JobDescriptionSection.Competencies, JobDescriptionSection.Requirements, JobDescriptionSection.Environment, JobDescriptionSection.Risks, JobDescriptionSection.Approvals]
            : [JobDescriptionSection.Purpose, JobDescriptionSection.Functions, JobDescriptionSection.Activities, JobDescriptionSection.Competencies, JobDescriptionSection.Requirements, JobDescriptionSection.Approvals];

    /// <summary>Sections that must be non-empty before the description can be marked complete.</summary>
    public static IReadOnlyList<JobDescriptionSection> RequiredSections(DepartmentCategory category) =>
        category == DepartmentCategory.Workshop
            ? [JobDescriptionSection.Purpose, JobDescriptionSection.Functions, JobDescriptionSection.Environment, JobDescriptionSection.Risks]
            : [JobDescriptionSection.Purpose, JobDescriptionSection.Functions];

    public static int MaxItems(JobDescriptionSection section) =>
        section == JobDescriptionSection.Purpose || section == JobDescriptionSection.Approvals
            ? 1
            : MaxItemsPerSection;

    public void MarkComplete()
    {
        this.Status = JobDescriptionStatus.Complete;
        this.Touch();
    }

    public void MarkDraft()
    {
        this.Status = JobDescriptionStatus.Draft;
        this.Touch();
    }

    internal void Touch() => this.UpdatedAt = DateTimeOffset.UtcNow;

    /// <summary>Timestamp update used by the persistence layer after transactional saves.</summary>
    public void NoteSaved(DateTimeOffset now) => this.UpdatedAt = now;

    public static JobDescription Create(
        long tenantId,
        long jobRoleId,
        DepartmentCategory category,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0 || jobRoleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        DateTimeOffset now = createdAt ?? DateTimeOffset.UtcNow;
        return new JobDescription(tenantId, jobRoleId, category, now);
    }
}

/// <summary>One ordered text entry inside a description section. Plain text, no HTML.</summary>
public sealed class JobDescriptionItem
{
    public const int MaxTextLength = JobDescriptionItemDefaults.TextLength;

    private JobDescriptionItem()
    {
    }

    private JobDescriptionItem(long tenantId, long descriptionId, JobDescriptionSection section, int position, string text)
    {
        this.TenantId = tenantId;
        this.DescriptionId = descriptionId;
        this.Section = section;
        this.Position = position;
        this.Text = text;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long DescriptionId { get; private set; }

    public JobDescriptionSection Section { get; private set; }

    /// <summary>Zero-based order inside the section; legacy order is preserved on import.</summary>
    public int Position { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public static JobDescriptionItem Create(
        long tenantId,
        long descriptionId,
        JobDescriptionSection section,
        int position,
        string text)
    {
        if (tenantId <= 0 || descriptionId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(section))
        {
            throw new ArgumentOutOfRangeException(nameof(section));
        }

        if (position < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("A description item requires text.", nameof(text));
        }

        string trimmed = text.Trim();
        if (trimmed.Length > JobDescriptionItem.MaxTextLength)
        {
            throw new ArgumentException($"A description item must be at most {JobDescriptionItem.MaxTextLength} characters.", nameof(text));
        }

        return new JobDescriptionItem(tenantId, descriptionId, section, position, trimmed);
    }
}

internal static class JobDescriptionItemDefaults
{
    public const int TextLength = 1000;
}