namespace Bplaboral.Domain.Payroll;

/// <summary>
/// PER-1/PER-2/PER-4: one tenant-scoped period (payroll, benefit or evaluation) with an
/// explicit Open/Closed lifecycle. Overlaps and duplicate names are rejected (PER-4);
/// copy-forward is an explicit, audited action performed by the service layer (PER-3).
/// </summary>
public sealed class Period
{
    public const int MaxNameLength = 100;

    private Period()
    {
    }

    private Period(long tenantId, PeriodKind kind, string name, string normalizedName, DateOnly startDate, DateOnly endDate, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Kind = kind;
        this.Name = name;
        this.NormalizedName = normalizedName;
        this.Status = PeriodStatus.Open;
        this.StartDate = startDate;
        this.EndDate = endDate;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public PeriodKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string NormalizedName { get; private set; } = string.Empty;

    public PeriodStatus Status { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Close()
    {
        this.Status = PeriodStatus.Closed;
        this.Touch();
    }

    /// <summary>PER-2: reopening is an admin-only, audited action (the service enforces the role).</summary>
    public void Reopen()
    {
        this.Status = PeriodStatus.Open;
        this.Touch();
    }

    /// <summary>PER-4: two periods of the same kind overlap when their date ranges intersect.</summary>
    public static bool Overlaps(PeriodKind kind, DateOnly startA, DateOnly endA, DateOnly startB, DateOnly endB) =>
        startA <= endB && startB <= endA;

    private void Touch() => this.UpdatedAt = DateTimeOffset.UtcNow;

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();

    public static Period Create(long tenantId, PeriodKind kind, string name, DateOnly startDate, DateOnly endDate, DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A period name is required and must be at most 100 characters.", nameof(name));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("A period must end on or after its start date.", nameof(endDate));
        }

        DateTimeOffset now = createdAt ?? DateTimeOffset.UtcNow;
        return new Period(tenantId, kind, name.Trim(), Normalize(name), startDate, endDate, now);
    }
}