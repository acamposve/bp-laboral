using Bplaboral.Domain.Exports;

namespace Bplaboral.Application.Exports;

public enum ExportOutcome
{
    Success = 0,
    NotAuthenticated = 1,
    ReferenceTenant = 2,
    PeriodNotFound = 3,
}

/// <summary>How <see cref="CsvExportWriter"/> treats one column.</summary>
public enum ExportColumnKind
{
    /// <summary>Free text: escaped and protected against spreadsheet formula injection.</summary>
    Text = 1,
    /// <summary>Money formatted with exactly two invariant decimals.</summary>
    Money = 2,
    /// <summary>Decimal formatted with exactly four invariant decimals.</summary>
    Decimal = 3,
    /// <summary>Integer formatted invariantly.</summary>
    Integer = 4,
    /// <summary>Boolean rendered as lower-case <c>true</c>/<c>false</c>.</summary>
    Boolean = 5,
}

public sealed record ExportColumn(string Header, ExportColumnKind Kind);

/// <summary>
/// One deterministic export table. Rows contain preformatted invariant strings; the writer owns
/// escaping, formula-injection protection and line endings, never business calculations.
/// </summary>
public sealed record ExportTable(
    string FileName,
    IReadOnlyList<ExportColumn> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record ExportResult(ExportOutcome Outcome, ExportTable? Table = null);

/// <summary>
/// T3-15 / G-06 B: tenant-scoped CSV export with an explicit column allowlist and one audit row
/// per successful request. Results and payroll are job-level projections only (G-01 A), so no
/// worker identity is exported.
/// </summary>
public interface IExportService
{
    Task<ExportResult> ResultsAsync(long periodId, CancellationToken cancellationToken = default);

    Task<ExportResult> PayrollAsync(long periodId, CancellationToken cancellationToken = default);
}