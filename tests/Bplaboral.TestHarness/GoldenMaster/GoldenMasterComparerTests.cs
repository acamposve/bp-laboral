using Bplaboral.TestHarness.GoldenMaster;

namespace Bplaboral.TestHarness.GoldenMasterTests;

public sealed class GoldenMasterComparerTests
{
    [Fact]
    public void DecimalSpellingAndNulls_AreEquivalent()
    {
        string expected = ReadFixture("baseline.json");
        string actual = ReadFixture("candidate.json");

        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    [Fact]
    public void ValueAndStructuralDrift_AreReportedWithPaths()
    {
        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(
            ReadFixture("baseline.json"),
            ReadFixture("candidate-drift.json"));

        Assert.Contains(differences, difference => difference.Path == "$.amount");
        Assert.Contains(differences, difference => difference.Path == "$.nullable");
        Assert.Contains(differences, difference => difference.Path == "$.rounding.mode");
    }

    [Fact]
    public void NumericTolerance_AllowsOnlyBoundedDifference()
    {
        const string expected = """{"amount": 1234.50}""";
        const string actual = """{"amount": 1234.51}""";

        Assert.NotEmpty(GoldenMasterComparer.Compare(expected, actual));
        Assert.Empty(GoldenMasterComparer.Compare(
            expected,
            actual,
            new GoldenMasterOptions(NumericTolerance: 0.01m)));
    }

    [Fact]
    public void ApprovedException_ExcludesOnlyTheNamedPath()
    {
        const string expected = """{"amount": 100.00, "rate": 1.25}""";
        const string actual = """{"amount": 100.01, "rate": 1.30}""";
        var options = new GoldenMasterOptions(
            ApprovedExceptions: new HashSet<string>(StringComparer.Ordinal) { "$.amount" });

        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expected, actual, options);

        Assert.Single(differences);
        Assert.Equal("$.rate", differences[0].Path);
    }

    [Fact]
    public void ArrayLengthDrift_IsReported()
    {
        const string expected = """{"items": [{"code": "A"}]}""";
        const string actual = """{"items": [{"code": "A"}, {"code": "B"}]}""";

        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expected, actual);

        Assert.Contains(differences, difference => difference.Path == "$.items[1]" && difference.Expected == "<missing>");
    }

    private static string ReadFixture(string name)
    {
        return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "GoldenMaster", name));
    }
}