using System.Text.RegularExpressions;

using Bplaboral.Web.Routing;

using Microsoft.AspNetCore.Http;

namespace Bplaboral.WebTests;

public sealed class RouteInventoryTests
{
    private const string Approval = "T0-12-ROUTES-001";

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
    public void RouteInventory_IsTheApprovedBaseline()
    {
        string inventory = ReadInventory();
        List<string[]> rows = ParseRows(inventory);

        Assert.Contains("Approved baseline (T0-12-ROUTES-001)", inventory, StringComparison.Ordinal);
        Assert.Contains("Approval | **T0-12-ROUTES-001**", inventory, StringComparison.Ordinal);
        Assert.All(rows, row => Assert.StartsWith($"**Approved — {Approval}", row[7], StringComparison.Ordinal));
        Assert.Equal(18, rows.Count(row => row[7].Contains("policy deferred", StringComparison.Ordinal)));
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
    public void Catalog_MatchesEveryApprovedInventoryRow()
    {
        List<string[]> rows = ParseRows(ReadInventory());

        Assert.Equal(100, LegacyRouteCatalog.Routes.Count);
        Assert.Equal(rows.Select(row => row[0]), LegacyRouteCatalog.Routes.Select(route => route.Id));

        foreach (string[] row in rows)
        {
            LegacyRoute route = Assert.Single(LegacyRouteCatalog.Routes, candidate => candidate.Id == row[0]);
            Assert.Equal(ParseLegacyPath(row[1]), route.LegacyPath);
            Assert.Equal(ParseKind(row[3]), route.Kind);

            if (route.Kind == LegacyRouteKind.Redirect)
            {
                Assert.Equal(ParseTarget(row[3]), route.TargetPath);
                Assert.Equal(int.Parse(row[4][..3], System.Globalization.CultureInfo.InvariantCulture), route.StatusCode);
            }
            else if (route.Kind == LegacyRouteKind.Direct)
            {
                Assert.False(string.IsNullOrWhiteSpace(route.TargetPath));
                Assert.Null(route.StatusCode);
            }
            else
            {
                Assert.Null(route.TargetPath);
                Assert.Null(route.StatusCode);
            }
        }
    }

    [Fact]
    public void UnmappedLegacyPath_IsNotSilentlyAccepted()
    {
        Assert.Null(LegacyRouteCatalog.Find("/definitely-not-in-the-approved-inventory"));
        Assert.Null(LegacyRouteCatalog.Find("//external.example/path"));
    }

    [Fact]
    public void QueryRules_MapCategoryActionsAndIdsAndDropFlashFlags()
    {
        Assert.True(LegacyRouteTargetBuilder.TryBuild(
            Route("R-042"),
            Query(("ca", "1"), ("inserted", "1")),
            out string? administrative,
            out int administrativeStatus));
        Assert.Equal(302, administrativeStatus);
        Assert.Equal("/organizacion/departamentos?categoria=administrativo", administrative);

        Assert.True(LegacyRouteTargetBuilder.TryBuild(
            Route("R-047"),
            Query(("ca", "2"), ("new", "1"), ("ban", "1")),
            out string? workshop,
            out _));
        Assert.Equal("/organizacion/cargos/nuevo?categoria=taller", workshop);

        Assert.True(LegacyRouteTargetBuilder.TryBuild(
            Route("R-049"),
            Query(("id", "42"), ("nombre", "display-only")),
            out string? description,
            out _));
        Assert.Equal("/organizacion/cargos/42/descripcion?categoria=administrativo", description);

        Assert.False(LegacyRouteTargetBuilder.TryBuild(
            Route("R-042"),
            Query(("ca", "3")),
            out _,
            out int invalidStatus));
        Assert.Equal(400, invalidStatus);

        Assert.False(LegacyRouteTargetBuilder.TryBuild(Route("R-051"), Query(), out _, out int missingIdStatus));
        Assert.Equal(400, missingIdStatus);
    }

    [Fact]
    public void QueryRules_NeverPreserveDeleteIdOrArbitraryReturnTargets()
    {
        Assert.True(LegacyRouteTargetBuilder.TryBuild(
            Route("R-057"),
            Query(("deleteid", "7"), ("returnUrl", "https://evil.example")),
            out string? location,
            out _));

        Assert.Equal("/compensacion/nomina", location);
        Assert.DoesNotContain("deleteid", location, StringComparison.Ordinal);
        Assert.DoesNotContain("returnUrl", location, StringComparison.Ordinal);
    }

    [Fact]
    public void Approved301Alias_IsTheOnlyPermanentRedirect()
    {
        Assert.Equal(1, LegacyRouteCatalog.Routes.Count(route => route.StatusCode == 301));
        Assert.Equal("R-097", LegacyRouteCatalog.Routes.Single(route => route.StatusCode == 301).Id);
    }

    private static LegacyRoute Route(string id) =>
        LegacyRouteCatalog.Routes.Single(route => route.Id == id);

    private static IQueryCollection Query(params (string Key, string Value)[] values)
    {
        return new QueryCollection(values.ToDictionary(
            item => item.Key,
            item => new Microsoft.Extensions.Primitives.StringValues(item.Value),
            StringComparer.Ordinal));
    }

    private static LegacyRouteKind ParseKind(string target)
    {
        if (target.StartsWith("Direct →", StringComparison.Ordinal)) return LegacyRouteKind.Direct;
        if (target.StartsWith("Redirect →", StringComparison.Ordinal)) return LegacyRouteKind.Redirect;
        return LegacyRouteKind.NotMigrated;
    }

    private static string ParseLegacyPath(string legacy)
    {
        string raw = Regex.Match(legacy, "`([^`]+)`").Groups[1].Value.Split('?')[0];
        if (raw.StartsWith("../", StringComparison.Ordinal))
        {
            raw = "/" + raw[3..];
        }

        if (raw.StartsWith("/uploads/", StringComparison.Ordinal))
        {
            return "/uploads";
        }

        return raw.Length > 1 ? raw.TrimEnd('/').ToLowerInvariant() : raw;
    }

    private static string? ParseTarget(string target)
    {
        Match match = Regex.Match(target, "→\\s*`([^`]+)`");
        return match.Success ? match.Groups[1].Value : null;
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
            rows.Add(cells[1..^1]);
        }

        return rows;
    }
}