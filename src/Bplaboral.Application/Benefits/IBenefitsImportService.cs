using Bplaboral.Domain.Benefits;

namespace Bplaboral.Application.Benefits;

public enum BenefitsImportOutcome
{
    Success = 0,
    EmptyInput = 1,
    InvalidHeader = 2,
    InvalidEncoding = 3,
}

public sealed record BenefitsQuarantineSummary(BenefitsQuarantineReason Reason, int Count);

public sealed record BenefitsImportReport(
    Guid BatchId,
    string InputSha256,
    int InputRows,
    int StagedRows,
    int ArchivedRows,
    int QuarantinedRows,
    IReadOnlyList<BenefitsQuarantineSummary> QuarantineByReason,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public sealed record BenefitsImportResult(BenefitsImportOutcome Outcome, BenefitsImportReport? Report = null);

/// <summary>
/// BEN-7/BEN-8: deterministic staged import of legacy benefit rows. Orphan rows (no period
/// reference) are quarantined (BEN-7); old-model rows are archived, never activated (BEN-8).
/// The import never writes live benefit rows; merging staged rows is a separate authorized step.
/// </summary>
public interface IBenefitsImportService
{
    Task<BenefitsImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default);

    Task<BenefitsImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default);
}