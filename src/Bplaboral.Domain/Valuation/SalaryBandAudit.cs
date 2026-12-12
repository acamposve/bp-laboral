namespace Bplaboral.Domain.Valuation;

/// <summary>
/// Append-only audit of salary-band parameter edits (T3-07). Each row snapshots the values before
/// and after a successful set, the acting user and the tenant/category. It stores business values
/// only: no credentials, worker identity or personal data.
/// </summary>
public sealed class SalaryBandAudit
{
    public const string CreatedAction = "Created";
    public const string UpdatedAction = "Updated";

    private SalaryBandAudit()
    {
    }

    private SalaryBandAudit(
        long tenantId,
        ValuationCategory category,
        long actorUserId,
        string action,
        SalaryBandParameter? previous,
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Category = category;
        this.ActorUserId = actorUserId;
        this.Action = action;
        this.OldMinimumSalary = previous?.MinimumSalary;
        this.OldGrowthRate = previous?.GrowthRate;
        this.OldProgressionRate = previous?.ProgressionRate;
        this.OldAnnualMinimumSalary = previous?.AnnualMinimumSalary;
        this.OldAnnualGrowthRate = previous?.AnnualGrowthRate;
        this.OldAnnualProgressionRate = previous?.AnnualProgressionRate;
        this.NewMinimumSalary = minimumSalary;
        this.NewGrowthRate = growthRate;
        this.NewProgressionRate = progressionRate;
        this.NewAnnualMinimumSalary = annualMinimumSalary;
        this.NewAnnualGrowthRate = annualGrowthRate;
        this.NewAnnualProgressionRate = annualProgressionRate;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public ValuationCategory Category { get; private set; }

    public long ActorUserId { get; private set; }

    /// <summary><see cref="CreatedAction"/> or <see cref="UpdatedAction"/>.</summary>
    public string Action { get; private set; } = string.Empty;

    public decimal? OldMinimumSalary { get; private set; }

    public decimal? OldGrowthRate { get; private set; }

    public decimal? OldProgressionRate { get; private set; }

    public decimal? OldAnnualMinimumSalary { get; private set; }

    public decimal? OldAnnualGrowthRate { get; private set; }

    public decimal? OldAnnualProgressionRate { get; private set; }

    public decimal NewMinimumSalary { get; private set; }

    public decimal NewGrowthRate { get; private set; }

    public decimal NewProgressionRate { get; private set; }

    public decimal NewAnnualMinimumSalary { get; private set; }

    public decimal NewAnnualGrowthRate { get; private set; }

    public decimal NewAnnualProgressionRate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Builds the audit row from the previous parameter row (null on creation) and the values that
    /// are about to be persisted. Called only after every validation has passed, so a rejected
    /// operation never produces an audit row.
    /// </summary>
    public static SalaryBandAudit Record(
        long tenantId,
        ValuationCategory category,
        long actorUserId,
        SalaryBandParameter? previous,
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || actorUserId <= 0 || !Enum.IsDefined(category))
        {
            throw new ArgumentException("Tenant, actor and category are required for a band audit row.");
        }

        if (minimumSalary <= 0m || growthRate < 0m || progressionRate < 0m
            || annualMinimumSalary <= 0m || annualGrowthRate < 0m || annualProgressionRate < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumSalary), "Band parameters cannot be audited with invalid values.");
        }

        return new SalaryBandAudit(
            tenantId,
            category,
            actorUserId,
            previous is null ? CreatedAction : UpdatedAction,
            previous,
            minimumSalary,
            growthRate,
            progressionRate,
            annualMinimumSalary,
            annualGrowthRate,
            annualProgressionRate,
            now);
    }
}