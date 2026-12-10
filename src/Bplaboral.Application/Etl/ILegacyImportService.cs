namespace Bplaboral.Application.Etl;

/// <summary>Why a row was quarantined, mirrored from the domain enum for reporting.</summary>
public enum LegacyQuarantineReasonCode
{
    MissingRowId = 1,
    DuplicateRowId = 2,
    UnknownTenant = 3,
    ReferenceTenant = 4,
    ZeroDate = 5,
    MalformedNumber = 6,
    UnknownCategory = 7,
    OrphanReference = 8,
    InvalidEncoding = 9,
}

/// <summary>Count of quarantined rows grouped by reason. No row content, only keys and reasons.</summary>
public sealed record QuarantineReasonSummary(LegacyQuarantineReasonCode Reason, int Count);

/// <summary>
/// Result of one import run. Contains only counts, checksums and row keys — never row
/// payloads, passwords, emails or any other content that could carry PII or secrets.
/// </summary>
public sealed record LegacyImportReport(
    Guid BatchId,
    string SourceTable,
    string InputSha256,
    int InputRows,
    int AcceptedRows,
    int QuarantinedRows,
    IReadOnlyList<QuarantineReasonSummary> QuarantineReasons,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public enum LegacyImportOutcome
{
    Success = 0,
    InvalidSourceTable = 1,
    EmptyInput = 2,
    InvalidEncoding = 3,
}

public sealed record LegacyImportResult(LegacyImportOutcome Outcome, LegacyImportReport? Report = null);

/// <summary>
/// Staged legacy import pipeline (T1-15): parse → validate → stage → merge, with explicit
/// quarantine of every rejected row. Re-importing the same source file (same checksum) is
/// idempotent and returns the original report.
/// </summary>
public interface ILegacyImportService
{
    /// <summary>
    /// Imports one legacy CSV file for the given source table. Every rejected row is
    /// quarantined with a machine-readable reason; nothing is dropped silently.
    /// </summary>
    Task<LegacyImportResult> ImportAsync(
        Stream csvContent,
        string sourceTable,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the stored report of a previous batch, or null when unknown.</summary>
    Task<LegacyImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default);
}