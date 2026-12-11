using Bplaboral.Domain.Payroll;

namespace Bplaboral.Domain.Benefits;

/// <summary>BEN-3: closed frequency set in periods per year.</summary>
public enum BenefitFrequency
{
    Annual = 1,
    Semiannual = 2,
    FourMonthly = 3,
    Quarterly = 4,
    Bimonthly = 6,
    Monthly = 12,
    TwiceMonthly = 24,
    Daily = 365,
}

/// <summary>BEN-6: closed fixed/occasional classification.</summary>
public enum BenefitKind
{
    Fixed = 1,
    Occasional = 2,
}

/// <summary>
/// BEN-1…BEN-6: benefit row. Total and difference are always derived in server code and are
/// never persisted. Money is decimal(18,2); headcount is explicit input, not payroll-derived.
/// </summary>
public sealed class BenefitItem
{
    public const int MaxNameLength = 200;

    private BenefitItem()
    {
    }

    private BenefitItem(
        long tenantId,
        long periodId,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.Name = name;
        this.Amount = amount;
        this.Headcount = headcount;
        this.Frequency = frequency;
        this.Kind = kind;
        this.Budget = budget;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    /// <summary>EF navigation for projections; never set by application code.</summary>
    public Period? Period { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public int Headcount { get; private set; }

    public BenefitFrequency Frequency { get; private set; }

    public BenefitKind Kind { get; private set; }

    public decimal Budget { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>BEN-1: derived total, never persisted. Amount × headcount × frequency.</summary>
    public decimal Total => this.Amount * this.Headcount * (int)this.Frequency;

    /// <summary>BEN-1: derived difference, never persisted.</summary>
    public decimal Difference => this.Budget - this.Total;

    public static BenefitItem Create(
        long tenantId,
        long periodId,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        DateTimeOffset now)
    {
        Validate(tenantId, periodId, name, amount, headcount, frequency, kind, budget);
        return new BenefitItem(
            tenantId,
            periodId,
            name.Trim(),
            amount,
            headcount,
            frequency,
            kind,
            budget,
            now);
    }

    public void Update(
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        DateTimeOffset now)
    {
        Validate(this.TenantId, this.PeriodId, name, amount, headcount, frequency, kind, budget);
        this.Name = name.Trim();
        this.Amount = amount;
        this.Headcount = headcount;
        this.Frequency = frequency;
        this.Kind = kind;
        this.Budget = budget;
        this.UpdatedAt = now;
    }

    private static void Validate(
        long tenantId,
        long periodId,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget)
    {
        if (tenantId <= 0 || periodId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException("A benefit name is required and must be at most 200 characters.", nameof(name));
        }

        if (amount < 0m || budget < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (headcount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(headcount));
        }

        if (!Enum.IsDefined(frequency) || !Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(frequency));
        }
    }
}