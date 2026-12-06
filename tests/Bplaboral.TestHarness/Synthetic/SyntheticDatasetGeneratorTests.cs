using System.Text;
using System.Text.Json;

using Bplaboral.TestHarness.Synthetic;

namespace Bplaboral.TestHarness.SyntheticTests;

public sealed class SyntheticDatasetGeneratorTests
{
    [Fact]
    public void GenerateAll_IsDeterministicAndUsesOnlySafeSyntheticValues()
    {
        IReadOnlyDictionary<string, string> first = SyntheticDatasetGenerator.GenerateAll();
        IReadOnlyDictionary<string, string> second = SyntheticDatasetGenerator.GenerateAll();

        Assert.Equal(first.Keys.Order(StringComparer.Ordinal), second.Keys.Order(StringComparer.Ordinal));
        foreach (string path in first.Keys)
        {
            Assert.Equal(first[path], second[path]);
            Assert.EndsWith("\n", first[path], StringComparison.Ordinal);
            Assert.DoesNotContain("\r", first[path], StringComparison.Ordinal);
            Assert.Empty(SyntheticFixtureGuard.ScanText(path, first[path]));
            if (string.Equals(Path.GetExtension(path), ".json", StringComparison.Ordinal))
            {
                using JsonDocument fixture = JsonDocument.Parse(first[path]);
                Assert.True(fixture.RootElement.GetProperty("synthetic").GetBoolean());
                Assert.False(fixture.RootElement.GetProperty("contains_pii").GetBoolean());
                Assert.False(fixture.RootElement.GetProperty("contains_secrets").GetBoolean());
            }
        }

        Assert.Equal(16, first.Count);
    }

    [Fact]
    public void ScenarioManifests_CoverReservedTenantsCategoriesAndAllPermissionColumns()
    {
        IReadOnlyDictionary<string, string> files = SyntheticDatasetGenerator.GenerateAll();
        using JsonDocument auth = JsonDocument.Parse(files["FIX-AUTH.json"]);
        JsonElement root = auth.RootElement;

        Assert.Equal(SyntheticDatasetGenerator.Seed, root.GetProperty("seed").GetInt32());
        Assert.Equal(SyntheticDatasetGenerator.Clock, root.GetProperty("clock").GetString());
        Assert.False(root.GetProperty("contains_pii").GetBoolean());
        Assert.False(root.GetProperty("contains_secrets").GetBoolean());
        Assert.False(root.GetProperty("owner_approved").GetBoolean());
        Assert.Empty(root.GetProperty("expected").EnumerateObject());
        Assert.Contains(root.GetProperty("tenants").EnumerateArray(), tenant => tenant.GetProperty("tenant_id").GetInt32() == 83);
        Assert.Contains(root.GetProperty("tenants").EnumerateArray(), tenant => tenant.GetProperty("tenant_id").GetInt32() == 0);

        JsonElement flags = root.GetProperty("users")[0].GetProperty("permission_flags");
        Assert.Equal(30, flags.EnumerateObject().Count());
        Assert.Equal(
            SyntheticDatasetGenerator.PermissionColumns.Order(StringComparer.Ordinal),
            flags.EnumerateObject().Select(flag => flag.Name).Order(StringComparer.Ordinal));
        Assert.Equal(JsonValueKind.False, flags.GetProperty("p_setup").ValueKind);
        Assert.Equal(JsonValueKind.String, flags.GetProperty("p_departamentos").ValueKind);

        using JsonDocument administrative = JsonDocument.Parse(files["FIX-CA1-ADMIN.json"]);
        Assert.Equal(14, administrative.RootElement.GetProperty("valuations")[0].GetProperty("factors").EnumerateObject().Count());
        using JsonDocument workshop = JsonDocument.Parse(files["FIX-CA2-WORKSHOP.json"]);
        Assert.Equal(12, workshop.RootElement.GetProperty("valuations")[2].GetProperty("factors").EnumerateObject().Count());

        using JsonDocument edge = JsonDocument.Parse(files["FIX-EDGE-SCORE.json"]);
        JsonElement scores = edge.RootElement.GetProperty("valuations");
        Assert.Contains(scores.EnumerateArray(), row => row.GetProperty("score").GetInt32() == -1);
        Assert.Contains(scores.EnumerateArray(), row => row.GetProperty("score").GetInt32() == 1000);
    }

    [Fact]
    public void WriteToDirectory_WritesTheExactUtf8FixtureSet()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"bplaboral-synthetic-{Guid.NewGuid():N}");
        IReadOnlyDictionary<string, string> expected = SyntheticDatasetGenerator.GenerateAll();

        try
        {
            SyntheticDatasetGenerator.WriteToDirectory(directory);

            string[] actualPaths = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(directory, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Order(StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), actualPaths);

            foreach ((string relativePath, string content) in expected)
            {
                byte[] bytes = File.ReadAllBytes(Path.Combine(directory, relativePath.Replace('/', Path.DirectorySeparatorChar)));
                Assert.False(bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble()));
                Assert.Equal(content, Encoding.UTF8.GetString(bytes));
            }
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void EtlAndGoldenOutputs_KeepUnapprovedExpectedValuesEmpty()
    {
        IReadOnlyDictionary<string, string> files = SyntheticDatasetGenerator.GenerateAll();
        using JsonDocument etlManifest = JsonDocument.Parse(files["etl/FIX-ETL-DIRTY/manifest.json"]);
        using JsonDocument etl = JsonDocument.Parse(files["etl/FIX-ETL-DIRTY/expected-report.json"]);
        using JsonDocument golden = JsonDocument.Parse(files["golden/FIX-GOLDEN/GM-CA1-SCORE-001.json"]);

        Assert.Equal(9, etlManifest.RootElement.GetProperty("input_rows").GetInt32());
        Assert.Equal(9, files["etl/FIX-ETL-DIRTY/input.csv"].Split('\n', StringSplitOptions.RemoveEmptyEntries).Length - 1);
        Assert.Equal(JsonValueKind.Null, etlManifest.RootElement.GetProperty("partial_batch").GetProperty("expected_duplicate_policy").ValueKind);
        Assert.Equal(JsonValueKind.Null, etl.RootElement.GetProperty("accepted").ValueKind);
        Assert.Equal(JsonValueKind.Null, etl.RootElement.GetProperty("quarantined").ValueKind);
        Assert.False(etl.RootElement.GetProperty("owner_approved").GetBoolean());
        Assert.Empty(golden.RootElement.GetProperty("expected").EnumerateObject());
        Assert.False(golden.RootElement.GetProperty("owner_approved").GetBoolean());
        Assert.Contains("DepartamentÃ³", files["etl/FIX-ETL-DIRTY/input.csv"], StringComparison.Ordinal);
        Assert.Contains(",9001,SYNTH-REF-008", files["etl/FIX-ETL-DIRTY/input.csv"], StringComparison.Ordinal);
        Assert.Contains("99999,SYNTH-REF-007", files["etl/FIX-ETL-DIRTY/input.csv"], StringComparison.Ordinal);
    }

    [Fact]
    public void BandAndPerformanceScenarios_KeepBoundaryExpectationsUnapproved()
    {
        IReadOnlyDictionary<string, string> files = SyntheticDatasetGenerator.GenerateAll();
        using JsonDocument bands = JsonDocument.Parse(files["FIX-BANDS.json"]);
        using JsonDocument performance = JsonDocument.Parse(files["FIX-PERFORMANCE.json"]);

        JsonElement salaryBands = bands.RootElement.GetProperty("salary_bands");
        Assert.Equal(2, salaryBands.GetArrayLength());
        Assert.All(salaryBands.EnumerateArray(), band => Assert.False(band.GetProperty("owner_approved").GetBoolean()));
        Assert.Equal(3, performance.RootElement.GetProperty("evaluations")[0].GetProperty("tasks").GetArrayLength());
    }
}