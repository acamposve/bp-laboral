namespace Bplaboral.Domain.Companies;

public enum ScaleCategory
{
    Administrative = 1,
    Plant = 2,
}

public sealed record SalaryBand(int FromPoints, int ToPoints, decimal MonthlySalary);

public enum ScaleValidationError
{
    None = 0,
    Empty = 1,
    InvalidRange = 2,
    InvalidSalary = 3,
    Overlap = 4,
    Gap = 5,
}

public static class SalaryScaleValidation
{
    /// <summary>
    /// Validates ordered bands for one company/category. Bands must start at 0, be contiguous,
    /// non-overlapping and have a positive salary; gaps and overlaps are explicit errors.
    /// </summary>
    public static ScaleValidationError Validate(IReadOnlyList<SalaryBand> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        if (bands.Count == 0)
        {
            return ScaleValidationError.Empty;
        }

        SalaryBand[] ordered = bands.OrderBy(band => band.FromPoints).ToArray();
        int expectedFrom = 0;
        foreach (SalaryBand band in ordered)
        {
            if (band.FromPoints < 0 || band.ToPoints < band.FromPoints)
            {
                return ScaleValidationError.InvalidRange;
            }

            if (band.MonthlySalary <= 0)
            {
                return ScaleValidationError.InvalidSalary;
            }

            if (band.FromPoints < expectedFrom)
            {
                return ScaleValidationError.Overlap;
            }

            if (band.FromPoints > expectedFrom)
            {
                return ScaleValidationError.Gap;
            }

            if (band.ToPoints == int.MaxValue)
            {
                return expectedFrom == 0 ? ScaleValidationError.InvalidRange : ScaleValidationError.None;
            }

            expectedFrom = band.ToPoints + 1;
        }

        return ScaleValidationError.None;
    }
}

/// <summary>One company/category salary scale header.</summary>
public sealed class SalaryScale
{
    private SalaryScale()
    {
    }

    private SalaryScale(long companyId, ScaleCategory category, DateTimeOffset createdAt)
    {
        this.CompanyId = companyId;
        this.Category = category;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long CompanyId { get; private set; }

    public ScaleCategory Category { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static SalaryScale Create(long companyId, ScaleCategory category, DateTimeOffset now)
    {
        if (companyId <= 0 || !Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(companyId));
        }

        return new SalaryScale(companyId, category, now);
    }

    public void Touch(DateTimeOffset now)
    {
        this.UpdatedAt = now;
    }
}

/// <summary>One contiguous score band with a monthly salary.</summary>
public sealed class SalaryScaleBand
{
    private SalaryScaleBand()
    {
    }

    private SalaryScaleBand(long salaryScaleId, int fromPoints, int toPoints, decimal monthlySalary)
    {
        this.SalaryScaleId = salaryScaleId;
        this.FromPoints = fromPoints;
        this.ToPoints = toPoints;
        this.MonthlySalary = monthlySalary;
    }

    public long Id { get; private set; }

    public long SalaryScaleId { get; private set; }

    public int FromPoints { get; private set; }

    public int ToPoints { get; private set; }

    public decimal MonthlySalary { get; private set; }

    public static SalaryScaleBand Create(long salaryScaleId, SalaryBand band)
    {
        if (salaryScaleId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(salaryScaleId));
        }

        return new SalaryScaleBand(salaryScaleId, band.FromPoints, band.ToPoints, band.MonthlySalary);
    }
}