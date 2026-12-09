using Bplaboral.Domain.Companies;

namespace Bplaboral.UnitTests.Companies;

public sealed class SalaryScaleValidationTests
{
    [Fact]
    public void Contiguous_bands_are_valid()
    {
        SalaryBand[] bands =
        [
            new(0, 100, 1_500m),
            new(101, 200, 2_000m),
        ];

        Assert.Equal(ScaleValidationError.None, SalaryScaleValidation.Validate(bands));
    }

    [Fact]
    public void Empty_invalid_and_negative_bands_are_rejected()
    {
        Assert.Equal(ScaleValidationError.Empty, SalaryScaleValidation.Validate([]));
        Assert.Equal(ScaleValidationError.InvalidRange, SalaryScaleValidation.Validate([new(-1, 10, 1_000m)]));
        Assert.Equal(ScaleValidationError.InvalidRange, SalaryScaleValidation.Validate([new(10, 9, 1_000m)]));
        Assert.Equal(ScaleValidationError.InvalidSalary, SalaryScaleValidation.Validate([new(0, 10, 0m)]));
    }

    [Fact]
    public void Overlap_and_gap_are_explicit_errors()
    {
        Assert.Equal(
            ScaleValidationError.Overlap,
            SalaryScaleValidation.Validate([new(0, 100, 1_000m), new(100, 200, 2_000m)]));
        Assert.Equal(
            ScaleValidationError.Gap,
            SalaryScaleValidation.Validate([new(0, 100, 1_000m), new(102, 200, 2_000m)]));
        Assert.Equal(
            ScaleValidationError.Gap,
            SalaryScaleValidation.Validate([new(1, 100, 1_000m)]));
    }
}