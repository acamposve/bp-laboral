using Bplaboral.TestHarness.Synthetic;

namespace Bplaboral.TestHarness.SyntheticTests;

public sealed class SyntheticFixtureGuardTests
{
    [Fact]
    public void RepositoryTestData_ContainsNoRealLookingPii()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "TestData");

        IReadOnlyList<SyntheticFixtureViolation> violations = SyntheticFixtureGuard.ScanDirectory(root);

        Assert.True(
            violations.Count == 0,
            string.Join(Environment.NewLine, violations.Select(violation => $"{violation.File}:{violation.Line} {violation.Rule} {violation.Excerpt}")));
    }

    [Fact]
    public void Guard_AcceptsReservedDomainAndSyntheticMarkers()
    {
        const string text = """
            {"email":"worker@example.invalid","documento":"SYNTH-DOC-9001-001","salary":"SYNTHETIC","token":"SYNTHETIC","contains_secrets":false}
            token: false
            """;

        Assert.Empty(SyntheticFixtureGuard.ScanText("synthetic.json", text));
    }

    [Fact]
    public void Guard_RejectsRealLookingValues()
    {
        const string text = """
            worker@company.example
            documento: 12345678
            salary: 45000
            password: not-a-real-secret
            """;

        IReadOnlyList<SyntheticFixtureViolation> violations = SyntheticFixtureGuard.ScanText("unsafe.json", text);

        Assert.Contains(violations, violation => violation.Rule == "non-synthetic-email");
        Assert.Contains(violations, violation => violation.Rule == "unsafe-document");
        Assert.Contains(violations, violation => violation.Rule == "real-looking-salary");
        Assert.Contains(violations, violation => violation.Rule == "secret-value");
    }

    [Fact]
    public void Guard_RejectsConnectionStringsAndSigningKeysWithoutExposingValues()
    {
        const string text = """
            connection_string: Host=example.invalid
            signing_key: value-that-must-not-be-reported
            api_token: value-that-must-not-be-reported
            client_secret: value-that-must-not-be-reported
            """;

        IReadOnlyList<SyntheticFixtureViolation> violations = SyntheticFixtureGuard.ScanText("unsafe.json", text);

        Assert.Equal(4, violations.Count);
        Assert.All(violations, violation => Assert.Equal("[REDACTED]", violation.Excerpt));
    }
}