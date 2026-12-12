using System.ComponentModel.DataAnnotations;

using Bplaboral.Application.Benefits;
using Bplaboral.Application.Etl;

namespace Bplaboral.Web.Models;

/// <summary>
/// F7 contracts for the company onboarding flow and the staged/multipart operations. Request
/// models carry only input validation that can be decided without a database or a stream; every
/// business rule (tenant scope, staging, quarantine, idempotent replay, reference-tenant
/// rejection, upload policy) stays in <c>Bplaboral.Application</c> and <c>Bplaboral.Domain</c>.
/// No request model accepts a tenant identifier.
/// </summary>
public sealed class ApiOnboardCompanyRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long SectorId { get; set; }

    [Range(1, long.MaxValue)]
    public long ProductServiceId { get; set; }
}

/// <summary>The closed sector/product options the onboarding form may choose from (T1-03).</summary>
public sealed record ApiOnboardingOptionView(long Id, string Name);

public sealed record ApiOnboardingOptionsView(
    IReadOnlyList<ApiOnboardingOptionView> Sectors,
    IReadOnlyList<ApiOnboardingOptionView> ProductServices);

/// <summary>
/// One staged import report. <c>WasIdempotentReplay</c> tells the caller the same input checksum
/// was already processed, so a retry is safe and produced no new rows; <c>ByReason</c> is the
/// quarantine breakdown, so the screen never infers or recalculates a count.
/// </summary>
public sealed record ApiImportReportView(
    string Kind,
    Guid BatchId,
    string InputSha256,
    int InputRows,
    int AcceptedRows,
    int QuarantinedRows,
    IReadOnlyList<ApiImportEntityCountView> ByEntity,
    IReadOnlyList<ApiImportQuarantineReasonView> ByReason,
    bool WasIdempotentReplay,
    DateTimeOffset CompletedAtUtc);

public sealed record ApiImportEntityCountView(string EntityType, int Accepted, int Quarantined);

public sealed record ApiImportQuarantineReasonView(string Reason, int Count);

/// <summary>Maps the two staged-import reports onto one contract shape.</summary>
public static class ApiImportReports
{
    public const string Slice2Kind = "Slice2";
    public const string BenefitsKind = "Benefits";

    public static ApiImportReportView Slice2(Slice2ImportReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return new ApiImportReportView(
            Slice2Kind,
            report.BatchId,
            report.InputSha256,
            report.InputRows,
            report.AcceptedRows,
            report.QuarantinedRows,
            report.ByEntity.Select(count => new ApiImportEntityCountView(
                count.EntityType,
                count.Accepted,
                count.Quarantined)).ToArray(),
            report.QuarantineReasons.Select(reason => new ApiImportQuarantineReasonView(
                reason.Reason.ToString(),
                reason.Count)).ToArray(),
            report.WasIdempotentReplay,
            report.CompletedAtUtc);
    }

    /// <summary>
    /// BEN-8: archived rows are the old benefit model and are never activated, so they are an
    /// entity of their own in the report instead of being folded into the accepted count.
    /// </summary>
    public static ApiImportReportView Benefits(BenefitsImportReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return new ApiImportReportView(
            BenefitsKind,
            report.BatchId,
            report.InputSha256,
            report.InputRows,
            report.StagedRows,
            report.QuarantinedRows,
            [
                new ApiImportEntityCountView("StagedBenefits", report.StagedRows, 0),
                new ApiImportEntityCountView("ArchivedLegacyBenefits", report.ArchivedRows, 0),
            ],
            report.QuarantineByReason.Select(summary => new ApiImportQuarantineReasonView(
                summary.Reason.ToString(),
                summary.Count)).ToArray(),
            report.WasIdempotentReplay,
            report.CompletedAtUtc);
    }
}