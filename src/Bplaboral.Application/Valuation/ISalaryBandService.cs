using Bplaboral.Domain.Valuation;

namespace Bplaboral.Application.Valuation;

public sealed record SalaryBandParameterView(
    ValuationCategory Category,
    decimal MinimumSalary,
    decimal GrowthRate,
    decimal ProgressionRate,
    decimal AnnualMinimumSalary,
    decimal AnnualGrowthRate,
    decimal AnnualProgressionRate);

public enum SalaryBandOutcome
{
    Success = 0,
    NotFound = 1,
    InvalidParameters = 2,
    NotAuthenticated = 3,
    ReferenceTenant = 4,
    ScaleMissing = 5,
    InvalidActor = 6,
}

public sealed record SalaryBandResult(
    SalaryBandOutcome Outcome,
    SalaryBandParameterView? Parameters = null,
    SalaryBandCalculation? Calculation = null);

public interface ISalaryBandService
{
    Task<SalaryBandResult> GetAsync(ValuationCategory category, CancellationToken cancellationToken = default);

    Task<SalaryBandResult> SetAsync(
        ValuationCategory category,
        decimal minimumSalary,
        decimal growthRate,
        decimal progressionRate,
        decimal annualMinimumSalary,
        decimal annualGrowthRate,
        decimal annualProgressionRate,
        long actorUserId,
        CancellationToken cancellationToken = default);
}