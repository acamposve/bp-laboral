namespace Bplaboral.Domain.Payroll;

/// <summary>PER-2: the audited lifecycle actions of a period.</summary>
public enum PeriodAuditAction
{
    Closed = 1,
    Reopened = 2,
}

/// <summary>
/// PER-2: an append-only record of a period close/reopen, including the actor when the request
/// carried an authenticated user. The legacy had no equivalent trail (M-14).
/// </summary>
public sealed class PeriodAudit
{
    private PeriodAudit()
    {
    }

    private PeriodAudit(
        long tenantId,
        long periodId,
        PeriodAuditAction action,
        long? actorUserId,
        PeriodStatus previousStatus,
        PeriodStatus newStatus,
        DateTimeOffset createdAtUtc)
    {
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.Action = action;
        this.ActorUserId = actorUserId;
        this.PreviousStatus = previousStatus;
        this.NewStatus = newStatus;
        this.CreatedAtUtc = createdAtUtc;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    public PeriodAuditAction Action { get; private set; }

    /// <summary>Null only when the request carried no authenticated user id.</summary>
    public long? ActorUserId { get; private set; }

    public PeriodStatus PreviousStatus { get; private set; }

    public PeriodStatus NewStatus { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static PeriodAudit Create(
        long tenantId,
        long periodId,
        PeriodAuditAction action,
        long? actorUserId,
        PeriodStatus previousStatus,
        PeriodStatus newStatus,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || periodId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action));
        }

        if (previousStatus == newStatus)
        {
            throw new ArgumentException("A period audit must record a status change.", nameof(newStatus));
        }

        if (action == PeriodAuditAction.Closed && newStatus != PeriodStatus.Closed)
        {
            throw new ArgumentException("The closed action must end in Closed.", nameof(newStatus));
        }

        if (action == PeriodAuditAction.Reopened && newStatus != PeriodStatus.Open)
        {
            throw new ArgumentException("The reopened action must end in Open.", nameof(newStatus));
        }

        if (actorUserId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(actorUserId));
        }

        return new PeriodAudit(
            tenantId,
            periodId,
            action,
            actorUserId,
            previousStatus,
            newStatus,
            now);
    }
}