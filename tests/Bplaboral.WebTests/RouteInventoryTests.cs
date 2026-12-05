using System.Text.RegularExpressions;

namespace Bplaboral.WebTests;

public sealed class RouteInventoryTests
{
    private const string ProvisionalMarker = "Provisional — Awaiting Owner & Route Test Approval";

    [Fact]
    public void RouteInventory_HasAllExpectedRowsAndStructure()
    {
        string inventory = ReadInventory();
        List<string[]> rows = ParseRows(inventory);

        Assert.Equal(100, rows.Count);
        Assert.Equal(100, rows.Select(row => row[0]).Distinct(StringComparer.Ordinal).Count());
        Assert.All(rows, row => Assert.Equal(8, row.Length));
        Assert.All(rows, row => Assert.All(row, cell => Assert.False(string.IsNullOrWhiteSpace(cell))));
    }

    [Fact]
    public void RouteInventory_IsExplicitlyProvisional()
    {
        string inventory = ReadInventory();
        List<string[]> rows = ParseRows(inventory);

        Assert.Contains("All target routes and redirect codes are Provisional — Awaiting Owner & Route Test Approval", inventory, StringComparison.Ordinal);
        Assert.All(rows, row => Assert.Contains(ProvisionalMarker, row[7], StringComparison.Ordinal));
        Assert.DoesNotContain("| Approved |", inventory, StringComparison.Ordinal);
    }

    [Fact]
    public void RouteInventory_DispositionCountsAreConsistent()
    {
        List<string[]> rows = ParseRows(ReadInventory());

        Assert.Equal(24, rows.Count(row => row[3].StartsWith("Direct →", StringComparison.Ordinal)));
        Assert.Equal(64, rows.Count(row => row[3].StartsWith("Redirect →", StringComparison.Ordinal)));
        Assert.Equal(12, rows.Count(row => string.Equals(row[3], "Not Migrated (TBD)", StringComparison.Ordinal)));
        Assert.Equal(1, rows.Count(row => string.Equals(row[4], "301", StringComparison.Ordinal)));
        Assert.Equal(63, rows.Count(row => row[4].StartsWith("302", StringComparison.Ordinal)));
    }

    [Fact]
    public void RouteInventory_RedirectAndQueryContractsAreProvisionalAndComplete()
    {
        List<string[]> rows = ParseRows(ReadInventory());

        Assert.All(rows, row =>
        {
            Assert.True(
                row[4] is "301" or "302" or "302 after POST"
                || row[4].StartsWith("N/A", StringComparison.Ordinal),
                $"Unexpected redirect type '{row[4]}' for {row[0]}");
            Assert.False(string.IsNullOrWhiteSpace(row[5]), $"Missing query handling for {row[0]}");
            Assert.False(string.IsNullOrWhiteSpace(row[6]), $"Missing auth/tenant notes for {row[0]}");
        });

        Assert.Contains(rows, row => row[5].Contains("ca=1", StringComparison.Ordinal));
        Assert.Contains(rows, row => row[5].Contains("ca=2", StringComparison.Ordinal));
        Assert.Contains(rows, row => row[3].StartsWith("Not Migrated (TBD)", StringComparison.Ordinal));
    }

    private static string ReadInventory()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "ROUTE_INVENTORY.md");
        return File.ReadAllText(path);
    }

    private static List<string[]> ParseRows(string inventory)
    {
        var rows = new List<string[]>();
        foreach (string line in inventory.Split('\n'))
        {
            string trimmed = line.Trim();
            if (!trimmed.StartsWith("| R-", StringComparison.Ordinal))
            {
                continue;
            }

            string[] cells = trimmed.Split('|', StringSplitOptions.TrimEntries);
            // Leading and trailing delimiters produce empty cells.
            string[] row = cells[1..^1];
            rows.Add(row);
        }

        return rows;
    }
}