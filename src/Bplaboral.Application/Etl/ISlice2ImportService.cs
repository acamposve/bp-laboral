using Bplaboral.Domain.Etl;

namespace Bplaboral.Application.Etl;

public sealed record Slice2EntityCount(string EntityType, int Accepted, int Quarantined);

public sealed record Slice2QuarantineSummary(Slice2QuarantineReason Reason, int Count);

public sealed record Slice2ImportReport(
    Guid BatchId,
    string InputSha256,
    int InputRows,
    int AcceptedRows,
    int QuarantinedRows,
    IReadOnlyList<Slice2EntityCount> ByEntity,
    IReadOnlyList<Slice2QuarantineSummary> QuarantineReasons,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public enum Slice2ImportOutcome
{
    Success = 0,
    EmptyInput = 1,
    InvalidEncoding = 2,
    InvalidHeader = 3,
}

public sealed record Slice2ImportResult(Slice2ImportOutcome Outcome, Slice2ImportReport? Report = null);

/// <summary>
/// Deterministic staged import of departments, jobs and legacy valuations. The same input
/// checksum is idempotent; invalid/orphan/category rows are quarantined with reasons.
/// </summary>
public interface ISlice2ImportService
{
    Task<Slice2ImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default);

    Task<Slice2ImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default);
}