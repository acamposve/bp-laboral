using Bplaboral.Domain.Benefits;

namespace Bplaboral.Application.Benefits;

public sealed record BenefitView(
    long Id,
    long PeriodId,
    string PeriodName,
    string Name,
    decimal Amount,
    int Headcount,
    BenefitFrequency Frequency,
    BenefitKind Kind,
    decimal Budget,
    decimal Total,
    decimal Difference);

public enum BenefitOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    NotFound = 2,
    InvalidInput = 3,
    NotAuthenticated = 4,
    ReferenceTenant = 5,
    PeriodClosed = 6,
}

public sealed record BenefitResult(BenefitOutcome Outcome, BenefitView? Item = null);

public interface IBenefitService
{
    Task<long?> GetDefaultPeriodIdAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BenefitView>> ListAsync(long? periodId, CancellationToken cancellationToken = default);

    Task<BenefitResult> CreateAsync(
        long periodId,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        CancellationToken cancellationToken = default);

    Task<BenefitResult> UpdateAsync(
        long id,
        string name,
        decimal amount,
        int headcount,
        BenefitFrequency frequency,
        BenefitKind kind,
        decimal budget,
        CancellationToken cancellationToken = default);
}