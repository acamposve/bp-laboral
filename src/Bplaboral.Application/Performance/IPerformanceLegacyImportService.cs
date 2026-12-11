using Bplaboral.Domain.Performance;

namespace Bplaboral.Application.Performance;

public enum PerformanceImportOutcome
{
    Success = 0,
    EmptyInput = 1,
    InvalidHeader = 2,
    InvalidEncoding = 3,
}

public sealed record PerformanceQuarantineSummary(PerformanceQuarantineReason Reason, int Count);

public sealed record PerformanceImportReport(
    Guid BatchId,
    string InputSha256,
    int InputRows,
    int StagedRows,
    int QuarantinedRows,
    IReadOnlyList<PerformanceQuarantineSummary> QuarantineByReason,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public sealed record PerformanceImportResult(PerformanceImportOutcome Outcome, PerformanceImportReport? Report = null);

/// <summary>
/// DES-9: deterministic staged import of legacy performance rows. Orphan rows (unknown period
/// or payroll entry) and misparented rows (tenant mismatch) are quarantined; valid rows are
/// held in staging. The import never writes live evaluation rows; merging staged rows is a
/// separate authorized step (G-EVID).
/// </summary>
public interface IPerformanceImportService
{
    Task<PerformanceImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default);

    Task<PerformanceImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default);
}