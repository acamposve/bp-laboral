namespace Bplaboral.Domain.Benefits;

/// <summary>
/// T4-04: one benefit-to-level assignment. The period is the benefit row's period, so the
/// legacy (benefit, level, period) relation is expressed as (BenefitId, LevelId) plus
/// <see cref="BenefitItem.PeriodId"/>; the per-tenant unique index prevents duplicates.
/// </summary>
public sealed class BenefitLevelAssignment
{
    private BenefitLevelAssignment()
    {
    }

    private BenefitLevelAssignment(long tenantId, long benefitId, long levelId, DateTimeOffset now)
    {
        this.TenantId = tenantId;
        this.BenefitId = benefitId;
        this.LevelId = levelId;
        this.CreatedAt = now;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long BenefitId { get; private set; }

    public long LevelId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static BenefitLevelAssignment Create(long tenantId, long benefitId, long levelId, DateTimeOffset now)
    {
        if (tenantId <= 0 || benefitId <= 0 || levelId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        return new BenefitLevelAssignment(tenantId, benefitId, levelId, now);
    }
}