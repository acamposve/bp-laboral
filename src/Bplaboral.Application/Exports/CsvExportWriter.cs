using System.Text;

namespace Bplaboral.Application.Exports;

/// <summary>
/// Deterministic RFC 4180-style CSV writer for the approved exports. Every field is quoted, text
/// fields are protected against spreadsheet formula injection, and line endings are fixed to CRLF
/// so the bytes do not depend on the host. Numeric columns are already formatted by the service
/// with invariant culture and a fixed scale.
/// </summary>
public static class CsvExportWriter
{
    public const string LineEnding = "\r\n";

    private const int FlushEveryRows = 100;

    public static async Task WriteAsync(
        Stream output,
        ExportTable table,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(table);

        var writer = new StreamWriter(
            output,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            bufferSize: 4096,
            leaveOpen: true)
        {
            NewLine = LineEnding,
        };

        await writer.WriteLineAsync(BuildHeader(table.Columns));
        int written = 0;
        foreach (IReadOnlyList<string> row in table.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteLineAsync(BuildRow(table.Columns, row));
            written++;
            if (written % FlushEveryRows == 0)
            {
                await writer.FlushAsync(cancellationToken);
            }
        }

        await writer.FlushAsync(cancellationToken);
    }

    private static string BuildHeader(IReadOnlyList<ExportColumn> columns)
    {
        var builder = new StringBuilder();
        for (int index = 0; index < columns.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            builder.Append(Quote(columns[index].Header));
        }

        return builder.ToString();
    }

    private static string BuildRow(IReadOnlyList<ExportColumn> columns, IReadOnlyList<string> row)
    {
        if (row.Count != columns.Count)
        {
            throw new ArgumentException("Every export row must match the column allowlist.", nameof(row));
        }

        var builder = new StringBuilder();
        for (int index = 0; index < columns.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            string value = row[index] ?? string.Empty;
            string safe = columns[index].Kind == ExportColumnKind.Text ? GuardFormula(value) : value;
            builder.Append(Quote(safe));
        }

        return builder.ToString();
    }

    /// <summary>
    /// OWASP CSV-injection guard: a text cell that could be interpreted as a formula is prefixed
    /// with a single quote. The check skips leading whitespace because spreadsheet programs trim it.
    /// </summary>
    private static string GuardFormula(string value)
    {
        if (value.Length == 0)
        {
            return value;
        }

        int index = 0;
        while (index < value.Length && char.IsWhiteSpace(value[index]))
        {
            index++;
        }

        if (index < value.Length && value[index] is '=' or '+' or '-' or '@')
        {
            return "'" + value;
        }

        return value;
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}