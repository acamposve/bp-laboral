using System.Text.Json;

namespace Bplaboral.TestHarness.GoldenMaster;

/// <summary>Options for comparing structured golden-master documents.</summary>
public sealed record GoldenMasterOptions(
    decimal NumericTolerance = 0m,
    IReadOnlySet<string>? ApprovedExceptions = null);

/// <summary>A single structural or value difference, with a JSON-path locator.</summary>
public sealed record GoldenMasterDifference(string Path, string Expected, string Actual);

/// <summary>
/// Compares two JSON documents for golden-master tests. Numbers are compared as decimals
/// (never floating point), null is distinct from zero, and approved exception paths are
/// excluded explicitly rather than by broad rule suppression.
/// </summary>
public static class GoldenMasterComparer
{
    public static IReadOnlyList<GoldenMasterDifference> Compare(
        string expectedJson,
        string actualJson,
        GoldenMasterOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(expectedJson);
        ArgumentNullException.ThrowIfNull(actualJson);

        options ??= new GoldenMasterOptions();
        using JsonDocument expected = JsonDocument.Parse(expectedJson);
        using JsonDocument actual = JsonDocument.Parse(actualJson);

        var differences = new List<GoldenMasterDifference>();
        CompareElement(expected.RootElement, actual.RootElement, "$", options, differences);
        return differences;
    }

    private static void CompareElement(
        JsonElement expected,
        JsonElement actual,
        string path,
        GoldenMasterOptions options,
        List<GoldenMasterDifference> differences)
    {
        if (options.ApprovedExceptions?.Contains(path) == true)
        {
            return;
        }

        if (expected.ValueKind != actual.ValueKind)
        {
            differences.Add(new GoldenMasterDifference(path, Describe(expected), Describe(actual)));
            return;
        }

        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                CompareObject(expected, actual, path, options, differences);
                break;
            case JsonValueKind.Array:
                CompareArray(expected, actual, path, options, differences);
                break;
            case JsonValueKind.Number:
                CompareNumber(expected, actual, path, options, differences);
                break;
            case JsonValueKind.String:
                CompareString(expected.GetString(), actual.GetString(), path, differences);
                break;
            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                break;
            default:
                differences.Add(new GoldenMasterDifference(path, Describe(expected), Describe(actual)));
                break;
        }
    }

    private static void CompareObject(
        JsonElement expected,
        JsonElement actual,
        string path,
        GoldenMasterOptions options,
        List<GoldenMasterDifference> differences)
    {
        var expectedProperties = expected.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
        var actualProperties = actual.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        foreach (string name in expectedProperties.Keys.Union(actualProperties.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            string childPath = $"{path}.{name}";
            bool hasExpected = expectedProperties.TryGetValue(name, out JsonElement expectedValue);
            bool hasActual = actualProperties.TryGetValue(name, out JsonElement actualValue);

            if (!hasExpected || !hasActual)
            {
                differences.Add(new GoldenMasterDifference(
                    childPath,
                    hasExpected ? Describe(expectedValue) : "<missing>",
                    hasActual ? Describe(actualValue) : "<missing>"));
                continue;
            }

            CompareElement(expectedValue, actualValue, childPath, options, differences);
        }
    }

    private static void CompareArray(
        JsonElement expected,
        JsonElement actual,
        string path,
        GoldenMasterOptions options,
        List<GoldenMasterDifference> differences)
    {
        JsonElement.ArrayEnumerator expectedItems = expected.EnumerateArray();
        JsonElement.ArrayEnumerator actualItems = actual.EnumerateArray();
        int index = 0;

        while (expectedItems.MoveNext() && actualItems.MoveNext())
        {
            CompareElement(expectedItems.Current, actualItems.Current, $"{path}[{index}]", options, differences);
            index++;
        }

        while (expectedItems.MoveNext())
        {
            differences.Add(new GoldenMasterDifference($"{path}[{index}]", Describe(expectedItems.Current), "<missing>"));
            index++;
        }

        while (actualItems.MoveNext())
        {
            differences.Add(new GoldenMasterDifference($"{path}[{index}]", "<missing>", Describe(actualItems.Current)));
            index++;
        }
    }

    private static void CompareNumber(
        JsonElement expected,
        JsonElement actual,
        string path,
        GoldenMasterOptions options,
        List<GoldenMasterDifference> differences)
    {
        decimal expectedValue = expected.GetDecimal();
        decimal actualValue = actual.GetDecimal();
        if (Math.Abs(expectedValue - actualValue) > options.NumericTolerance)
        {
            differences.Add(new GoldenMasterDifference(path, expectedValue.ToString(System.Globalization.CultureInfo.InvariantCulture), actualValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
    }

    private static void CompareString(string? expected, string? actual, string path, List<GoldenMasterDifference> differences)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
        {
            differences.Add(new GoldenMasterDifference(path, expected ?? "<null>", actual ?? "<null>"));
        }
    }

    private static string Describe(JsonElement element)
    {
        return element.ValueKind == JsonValueKind.String
            ? element.GetString() ?? "<null>"
            : element.GetRawText();
    }
}