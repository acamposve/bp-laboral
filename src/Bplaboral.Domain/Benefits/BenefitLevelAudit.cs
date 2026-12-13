namespace Bplaboral.Domain.Benefits;

/// <summary>T4-04: the audited assignment actions.</summary>
public enum BenefitLevelAuditAction
{
    Added = 1,
    Removed = 2,
}

/// <summary>
/// T4-04: append-only record of an assignment change, with the actor when the request carried an
/// authenticated user. The benefit/level rows keep their own history; this table records who
/// added or removed the assignment and when.
/// </summary>
public sealed class BenefitLevelAudit
{
    private BenefitLevelAudit()
    {
    }

    private BenefitLevelAudit(
        long tenantId,
        long benefitId,
        long levelId,
        BenefitLevelAuditAction action,
        long? actorUserId,
        DateTimeOffset createdAtUtc)
    {
        this.TenantId = tenantId;
        this.BenefitId = benefitId;
        this.LevelId = levelId;
        this.Action = action;
        this.ActorUserId = actorUserId;
        this.CreatedAtUtc = createdAtUtc;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long BenefitId { get; private set; }

    public long LevelId { get; private set; }

    public BenefitLevelAuditAction Action { get; private set; }

    public long? ActorUserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static BenefitLevelAudit Create(
        long tenantId,
        long benefitId,
        long levelId,
        BenefitLevelAuditAction action,
        long? actorUserId,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || benefitId <= 0 || levelId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action));
        }

        if (actorUserId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(actorUserId));
        }

        return new BenefitLevelAudit(tenantId, benefitId, levelId, action, actorUserId, now);
    }
}