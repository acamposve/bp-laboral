using Bplaboral.Domain.Payroll;

namespace Bplaboral.Application.Payroll;

/// <summary>Read model for one period row.</summary>
public sealed record PeriodView(long Id, string Name, PeriodKind Kind, PeriodStatus Status, DateOnly StartDate, DateOnly EndDate);

/// <summary>Outcome of a period mutation (PER-1…PER-4).</summary>
public enum PeriodOutcome
{
    Success = 0,
    InvalidRange = 1,
    DuplicateName = 2,
    Overlap = 3,
    NotFound = 4,
    AlreadyClosed = 5,
    AlreadyOpen = 6,
}

/// <summary>Result envelope for period mutations.</summary>
public sealed record PeriodResult(PeriodOutcome Outcome, PeriodView? Period = null);

/// <summary>Result envelope for the period audit trail.</summary>
public sealed record PeriodAuditResult(PeriodOutcome Outcome, IReadOnlyList<PeriodAuditView> Audits);

/// <summary>M-14: one audited period lifecycle event, with the actor when it is known.</summary>
public sealed record PeriodAuditView(
    long Id,
    long PeriodId,
    PeriodAuditAction Action,
    long? ActorUserId,
    PeriodStatus PreviousStatus,
    PeriodStatus NewStatus,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// PER-1…PER-4: tenant-scoped period administration. Overlaps and duplicate names are
/// rejected (PER-4); closing is explicit; reopening is admin-only and audited (PER-2).
/// </summary>
public interface IPeriodService
{
    Task<IReadOnlyList<PeriodResult>> ListAsync(PeriodKind kind, CancellationToken cancellationToken = default);

    Task<PeriodResult> CreateAsync(PeriodKind kind, string name, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);

    Task<PeriodResult> CloseAsync(long periodId, CancellationToken cancellationToken = default);

    /// <summary>PER-2: admin-only, audited reopen.</summary>
    Task<PeriodResult> ReopenAsync(long periodId, CancellationToken cancellationToken = default);

    /// <summary>M-14: the append-only close/reopen trail of one period, oldest first.</summary>
    Task<PeriodAuditResult> ListAuditsAsync(long periodId, CancellationToken cancellationToken = default);
}