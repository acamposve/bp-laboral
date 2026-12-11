using Bplaboral.Domain.Payroll;

namespace Bplaboral.Application.Payroll;

public enum PayrollImportOutcome
{
    Success,
    EmptyInput,
    InvalidHeader,
    InvalidEncoding,
}

public sealed record PayrollQuarantineSummary(PayrollQuarantineReason Reason, int Count);

public sealed record PayrollImportReport(
    Guid BatchId,
    string InputSha256,
    int InputRows,
    int StagedRows,
    int QuarantinedRows,
    IReadOnlyList<PayrollQuarantineSummary> QuarantineByReason,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public sealed record PayrollImportResult(PayrollImportOutcome Outcome, PayrollImportReport? Report);

public interface IPayrollImportService
{
    Task<PayrollImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default);

    Task<PayrollImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default);
}