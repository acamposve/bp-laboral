using System.Text;

using Bplaboral.Application.Exports;

namespace Bplaboral.UnitTests.Exports;

/// <summary>
/// T3-15: deterministic CSV bytes, RFC 4180 escaping and spreadsheet formula-injection
/// protection. Values are synthetic; no PII or production data is involved.
/// </summary>
public sealed class CsvExportWriterTests
{
    [Fact]
    public async Task Header_and_rows_are_quoted_and_use_crlf()
    {
        var table = new ExportTable(
            "synthetic.csv",
            [
                new ExportColumn("nombre", ExportColumnKind.Text),
                new ExportColumn("monto", ExportColumnKind.Money),
                new ExportColumn("ratio", ExportColumnKind.Decimal),
                new ExportColumn("cantidad", ExportColumnKind.Integer),
                new ExportColumn("activo", ExportColumnKind.Boolean),
            ],
            [
                ["Concepto, \"sintético\"", "1234.50", "1.2500", "7", "true"],
            ]);

        string csv = await WriteAsync(table);

        Assert.Equal(
            "\"nombre\",\"monto\",\"ratio\",\"cantidad\",\"activo\"\r\n" +
            "\"Concepto, \"\"sintético\"\"\",\"1234.50\",\"1.2500\",\"7\",\"true\"\r\n",
            csv);
        Assert.DoesNotContain("\uFEFF", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Text_formulas_are_prefixed_but_numeric_negatives_are_not()
    {
        var table = new ExportTable(
            "synthetic.csv",
            [
                new ExportColumn("texto", ExportColumnKind.Text),
                new ExportColumn("monto", ExportColumnKind.Money),
            ],
            [
                ["=SUM(A1:A2)", "-123.45"],
                ["+1", "-0.01"],
                ["-2", "0.00"],
                ["@cmd", "10.00"],
                ["  =1", "20.00"],
            ]);

        string csv = await WriteAsync(table);

        Assert.Contains("\"'=SUM(A1:A2)\",\"-123.45\"", csv, StringComparison.Ordinal);
        Assert.Contains("\"'+1\",\"-0.01\"", csv, StringComparison.Ordinal);
        Assert.Contains("\"'-2\",\"0.00\"", csv, StringComparison.Ordinal);
        Assert.Contains("\"'@cmd\",\"10.00\"", csv, StringComparison.Ordinal);
        Assert.Contains("\"'  =1\",\"20.00\"", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Null_and_newline_cells_are_deterministic()
    {
        var table = new ExportTable(
            "synthetic.csv",
            [new ExportColumn("texto", ExportColumnKind.Text)],
            [
                [null!],
                ["linea1\nlinea2"],
                [""],
            ]);

        string csv = await WriteAsync(table);

        Assert.Equal(
            "\"texto\"\r\n\"\"\r\n\"linea1\nlinea2\"\r\n\"\"\r\n",
            csv);
    }

    [Fact]
    public async Task Row_width_must_match_the_allowlist()
    {
        var table = new ExportTable(
            "synthetic.csv",
            [new ExportColumn("texto", ExportColumnKind.Text)],
            [["a", "b"]]);

        await Assert.ThrowsAsync<ArgumentException>(() => WriteAsync(table));
    }

    private static async Task<string> WriteAsync(ExportTable table)
    {
        using var stream = new MemoryStream();
        await CsvExportWriter.WriteAsync(stream, table);
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}