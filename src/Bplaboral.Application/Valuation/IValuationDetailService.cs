using Bplaboral.Domain.Valuation;

namespace Bplaboral.Application.Valuation;

public sealed record JobValuationView(
    long Id,
    long JobRoleId,
    ValuationCategory Category,
    int? CanonicalScore,
    int? DirectScore,
    string? Grade,
    GradeDerivationStatus GradeStatus,
    ValuationProvenance Provenance,
    bool Acreditacion,
    string? FactorsJson,
    string? ReasonCode,
    DateTimeOffset CreatedAt,
    uint ScaleVersion,
    bool IsStale,
    bool GradeChanged,
    long? RecalculatedFromId);

public enum ValuationSaveOutcome
{
    Success = 0,
    JobNotFound = 1,
    CompanyMissing = 2,
    ScaleMissing = 3,
    InvalidFactors = 4,
    InvalidScore = 5,
    InvalidActor = 6,
    NotAuthenticated = 7,
    ReferenceTenant = 8,
}

public sealed record ValuationSaveResult(
    ValuationSaveOutcome Outcome,
    JobValuationView? Valuation = null,
    IReadOnlyList<ValuationValidationError>? Errors = null);

public interface IValuationDetailService
{
    Task<JobValuationView?> GetLatestAsync(long jobRoleId, CancellationToken cancellationToken = default);

    Task<ValuationSaveResult> SaveDetailedAsync(
        long jobRoleId,
        IReadOnlyDictionary<string, int?> factors,
        bool acreditacion,
        long actorUserId,
        CancellationToken cancellationToken = default);

    Task<ValuationSaveResult> SaveDirectAsync(
        long jobRoleId,
        int directScore,
        bool acreditacion,
        long actorUserId,
        CancellationToken cancellationToken = default);

    Task<ValuationSaveResult> SaveIncompleteAsync(
        long jobRoleId,
        string reasonCode,
        long actorUserId,
        CancellationToken cancellationToken = default);

    Task<ValuationSaveResult> RecalculateGradeAsync(
        long valuationId,
        long actorUserId,
        CancellationToken cancellationToken = default);
}