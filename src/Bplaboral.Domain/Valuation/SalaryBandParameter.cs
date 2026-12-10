namespace Bplaboral.Domain.Valuation;

/// <summary>
/// Explicit per-tenant/category band parameters. There is no <c>por_defecto</c> fallback and
/// no legacy default is applied when a parameter row is absent (BAN-4/BAN-5).
/// </summary>
public sealed class SalaryBandParameter
{
    private SalaryBandParameter()
    {
    }

    private SalaryBandParameter(
        long tenantId,
        ValuationCategory category,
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
        this.MinimumSalary = minimumSalary;
        this.GrowthRate = growthRate;
        this.ProgressionRate = progressionRate;
        this.AnnualMinimumSalary = annualMinimumSalary;
        this.AnnualGrowthRate = annualGrowthRate;
        this.AnnualProgressionRate = annualProgressionRate;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public ValuationCategory Category { get; private set; }

    public decimal MinimumSalary { get; private set; }

    /// <summary>Fraction, e.g. 0.50 for 50 %.</summary>
    public decimal GrowthRate { get; private set; }

    /// <summary>Fraction, e.g. 0.90 for 90 %.</summary>
    public decimal ProgressionRate { get; private set; }

    public decimal AnnualMinimumSalary { get; private set; }

    public decimal AnnualGrowthRate { get; private set; }

    public decimal AnnualProgressionRate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static SalaryBandParameter Create(
        long tenantId,
        ValuationCategory category,
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        DateTimeOffset now)
    {
        Validate(tenantId, category, minimumSalary, growthRate, progressionRate);
        ValidateAnnual(annualMinimumSalary, annualGrowthRate, annualProgressionRate);
        return new SalaryBandParameter(
            tenantId,
            category,
            minimumSalary,
            growthRate,
            progressionRate,
            annualMinimumSalary,
            annualGrowthRate,
            annualProgressionRate,
            now);
    }

    public void Update(
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        DateTimeOffset now)
    {
        Validate(this.TenantId, this.Category, minimumSalary, growthRate, progressionRate);
        ValidateAnnual(annualMinimumSalary, annualGrowthRate, annualProgressionRate);
        this.MinimumSalary = minimumSalary;
        this.GrowthRate = growthRate;
        this.ProgressionRate = progressionRate;
        this.AnnualMinimumSalary = annualMinimumSalary;
        this.AnnualGrowthRate = annualGrowthRate;
        this.AnnualProgressionRate = annualProgressionRate;
        this.UpdatedAt = now;
    }

    private static void ValidateAnnual(decimal annualMinimum, decimal annualGrowth, decimal annualProgression)
    {
        if (annualMinimum <= 0m || annualGrowth < 0m || annualProgression < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(annualMinimum));
        }
    }

    private static void Validate(long tenantId, ValuationCategory category, decimal minimum, decimal growth, decimal progression)
    {
        if (tenantId <= 0 || !Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (minimum <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(minimum));
        }

        if (growth < 0m || progression < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(growth));
        }
    }
}