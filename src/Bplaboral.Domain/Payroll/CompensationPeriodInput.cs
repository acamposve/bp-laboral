namespace Bplaboral.Domain.Payroll;

/// <summary>Sales and budget inputs for a period; zero means "n/d" in results (RES-7).</summary>
public sealed class CompensationPeriodInput
{
    private CompensationPeriodInput()
    {
    }

    private CompensationPeriodInput(
        long tenantId,
        long periodId,
        decimal sales,
        decimal budget,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.PeriodId = periodId;
        this.Sales = sales;
        this.Budget = budget;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long PeriodId { get; private set; }

    public decimal Sales { get; private set; }

    public decimal Budget { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CompensationPeriodInput Create(
        long tenantId,
        long periodId,
        decimal sales,
        decimal budget,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || periodId <= 0 || sales < 0m || budget < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        return new CompensationPeriodInput(tenantId, periodId, sales, budget, now);
    }

    public void Update(decimal sales, decimal budget, DateTimeOffset now)
    {
        if (sales < 0m || budget < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(sales));
        }

        this.Sales = sales;
        this.Budget = budget;
        this.UpdatedAt = now;
    }
}