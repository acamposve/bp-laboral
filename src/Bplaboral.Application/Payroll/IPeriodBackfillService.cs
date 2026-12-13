namespace Bplaboral.Application.Payroll;

/// <summary>
/// T3-13: one synthetic legacy payroll row as seen by the local backfill. Only the row identity
/// and the opaque month code are needed; no worker, salary or document value is carried.
/// </summary>
public sealed record LegacyPayrollPeriodRow(int RowNumber, string LegacyRowId, int? PeriodCode);

/// <summary>Stable reason codes recorded by the backfill report; never localized.</summary>
public static class PeriodBackfillReasons
{
    public const string MissingPeriodCode = "missing_period_code";
    public const string InvalidPeriodCode = "invalid_period_code";
    public const string UnmappedMonthCode = "unmapped_month_code";
    public const string PeriodOverlap = "period_overlap";
    public const string PeriodNameConflict = "period_name_conflict";
}

public enum PeriodBackfillOutcome
{
    Success = 0,
    EmptyInput = 1,
    NotAuthenticated = 2,
    ReferenceTenant = 3,
}

/// <summary>Assigned row count for one resolved legacy code.</summary>
public sealed record PeriodBackfillCodeCount(int PeriodCode, int Rows);

/// <summary>
/// One unresolved code group. <see cref="PeriodCode"/> is null when the row had no code and
/// negative when the code itself was invalid; the reason is a stable machine-readable string.
/// </summary>
public sealed record PeriodBackfillIssue(int? PeriodCode, int Rows, string Reason);

/// <summary>
/// Deterministic aggregate report for one backfill run. It contains counts and opaque codes only;
/// no period ids, timestamps, worker data or other environment-dependent values.
/// </summary>
public sealed record PeriodBackfillReport(
    int InputRows,
    int AssignedRows,
    int UnassignedRows,
    int PeriodsCreated,
    int PeriodsReused,
    IReadOnlyList<PeriodBackfillCodeCount> AssignedRowsByCode,
    IReadOnlyList<PeriodBackfillIssue> UnresolvedCodes);

public sealed record PeriodBackfillResult(PeriodBackfillOutcome Outcome, PeriodBackfillReport? Report = null);

/// <summary>
/// T3-13 / G-08 B: local-only synthetic backfill. It resolves explicit month codes, creates or
/// reuses payroll periods only, and reports every unresolved code. It never writes payroll rows,
/// never reuses a benefit/evaluation period and is not exposed over HTTP.
/// </summary>
public interface IPeriodBackfillService
{
    Task<PeriodBackfillResult> BackfillAsync(
        IReadOnlyList<LegacyPayrollPeriodRow> rows,
        CancellationToken cancellationToken = default);
}