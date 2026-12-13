using Bplaboral.Domain.Benefits;

namespace Bplaboral.Application.Benefits;

/// <summary>Outcome of an organizational-level mutation (T4-01).</summary>
public enum BenefitLevelOutcome
{
    Success = 0,
    NotFound = 1,
    InvalidInput = 2,
    DuplicateName = 3,
    DuplicateOrder = 4,
    NotAuthenticated = 5,
    ReferenceTenant = 6,
}

public sealed record BenefitLevelResult(BenefitLevelOutcome Outcome, BenefitLevelView? Level = null);

/// <summary>
/// T4-01: tenant-scoped organizational levels used as the benefit matrix axis. Levels are
/// deactivated, never deleted, so historical assignments keep their label; a level with
/// assignments can be deactivated but not physically removed.
/// </summary>
public interface IBenefitLevelService
{
    Task<IReadOnlyList<BenefitLevelView>> ListAsync(CancellationToken cancellationToken = default);

    Task<BenefitLevelResult> CreateAsync(string name, int order, CancellationToken cancellationToken = default);

    Task<BenefitLevelResult> UpdateAsync(long id, string name, int order, CancellationToken cancellationToken = default);

    Task<BenefitLevelResult> DeactivateAsync(long id, CancellationToken cancellationToken = default);

    Task<BenefitLevelResult> ReactivateAsync(long id, CancellationToken cancellationToken = default);
}