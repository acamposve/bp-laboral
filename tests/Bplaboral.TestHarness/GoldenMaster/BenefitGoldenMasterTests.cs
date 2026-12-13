using System.Text.Json;

using Bplaboral.Domain.Benefits;

namespace Bplaboral.TestHarness.GoldenMaster;

/// <summary>
/// T4-08 synthetic golden-master campaign for the current benefit formula
/// (amount × headcount × frequency; difference = budget − total). The fixture records inputs,
/// expected outputs, rounding and null/zero behaviour; every value is synthetic and no tenant,
/// worker, company or production datum is read. Owner sign-off of the expected outputs remains
/// pending at T4-09.
/// </summary>
public sealed class BenefitGoldenMasterTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Fixture_records_the_synthetic_capture_template()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement capture = fixture.RootElement.GetProperty("capture");

        foreach (string required in new[]
        {
            "case_id", "module", "provenance", "period", "role", "currency", "formula", "rounding",
            "null_policy", "approval", "exceptions", "intermediates",
        })
        {
            Assert.True(
                capture.TryGetProperty(required, out _),
                $"t4-08-benefits.json capture metadata is missing '{required}'.");
        }

        Assert.Equal("synthetic-only", capture.GetProperty("provenance").GetString());
        Assert.Equal("VEF", capture.GetProperty("currency").GetString());
        Assert.Equal(0, capture.GetProperty("exceptions").GetArrayLength());
        Assert.Contains(
            "pending",
            capture.GetProperty("approval").GetString()!,
            StringComparison.OrdinalIgnoreCase);
        Assert.True(capture.GetProperty("intermediates").GetArrayLength() > 0);
        Assert.Contains(
            "No intermediate rounding",
            capture.GetProperty("rounding").GetString()!,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Benefit_totals_and_differences_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("cases");

        AssertMatches(ExpectedCases(cases), CalculateCases(cases));
    }

    [Fact]
    public void Capture_rerun_is_deterministic()
    {
        string first = SerializeCalculatedCases();
        string second = SerializeCalculatedCases();

        Assert.Equal(first, second);
    }

    [Fact]
    public void Every_case_recomputes_from_its_inputs_and_covers_the_closed_sets()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("cases");
        var frequencies = new SortedSet<int>();
        var kinds = new SortedSet<string>(StringComparer.Ordinal);

        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            JsonElement expected = property.Value.GetProperty("expected");
            decimal amount = input.GetProperty("amount").GetDecimal();
            int headcount = input.GetProperty("headcount").GetInt32();
            int frequency = input.GetProperty("frequency").GetInt32();
            decimal budget = input.GetProperty("budget").GetDecimal();

            decimal expectedTotal = amount * headcount * frequency;
            Assert.Equal(expectedTotal, expected.GetProperty("total").GetDecimal());
            Assert.Equal(budget - expectedTotal, expected.GetProperty("difference").GetDecimal());
            Assert.Equal(frequency, expected.GetProperty("frequency_per_year").GetInt32());
            Assert.Equal(
                ((BenefitFrequency)frequency).ToString(),
                expected.GetProperty("frequency").GetString());
            Assert.Equal(
                ((BenefitKind)input.GetProperty("kind").GetInt32()).ToString(),
                expected.GetProperty("kind").GetString());

            frequencies.Add(frequency);
            kinds.Add(expected.GetProperty("kind").GetString()!);
        }

        Assert.Equal(new[] { 1, 2, 3, 4, 6, 12, 24, 365 }, frequencies.ToArray());
        Assert.Equal(new[] { "Fixed", "Occasional" }, kinds.ToArray());
    }

    [Fact]
    public void Invalid_benefit_inputs_are_rejected_with_the_expected_exception()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement rejections = fixture.RootElement.GetProperty("rejections");

        foreach (JsonProperty property in rejections.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            string expectedException = property.Value.GetProperty("expected_exception").GetString()!;

            Exception exception = Assert.ThrowsAny<ArgumentException>(() => Create(input));

            Assert.Equal(expectedException, exception.GetType().Name);
        }
    }

    private static Dictionary<string, object?> CalculateCases(JsonElement cases)
    {
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            BenefitItem item = Create(property.Value.GetProperty("input"));
            actual[property.Name] = new
            {
                total = item.Total,
                difference = item.Difference,
                frequency = item.Frequency.ToString(),
                frequency_per_year = (int)item.Frequency,
                kind = item.Kind.ToString(),
            };
        }

        return actual;
    }

    private static string SerializeCalculatedCases()
    {
        using JsonDocument fixture = ReadFixture();
        return JsonSerializer.Serialize(CalculateCases(fixture.RootElement.GetProperty("cases")));
    }

    private static BenefitItem Create(JsonElement input) =>
        BenefitItem.Create(
            1,
            1,
            input.GetProperty("name").GetString()!,
            input.GetProperty("amount").GetDecimal(),
            input.GetProperty("headcount").GetInt32(),
            (BenefitFrequency)input.GetProperty("frequency").GetInt32(),
            (BenefitKind)input.GetProperty("kind").GetInt32(),
            input.GetProperty("budget").GetDecimal(),
            FixedNow);

    private static Dictionary<string, JsonElement> ExpectedCases(JsonElement section)
    {
        var expected = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (JsonProperty property in section.EnumerateObject())
        {
            expected[property.Name] = property.Value.GetProperty("expected");
        }

        return expected;
    }

    private static void AssertMatches(
        Dictionary<string, JsonElement> expected,
        Dictionary<string, object?> actual)
    {
        string expectedJson = JsonSerializer.Serialize(expected);
        string actualJson = JsonSerializer.Serialize(actual);
        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expectedJson, actualJson);
        Assert.True(
            differences.Count == 0,
            string.Join(
                Environment.NewLine,
                differences.Select(difference =>
                    $"{difference.Path}: expected {difference.Expected}, actual {difference.Actual}")));
    }

    private static JsonDocument ReadFixture()
    {
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "TestData",
                "GoldenMaster",
                "t4-08-benefits.json")));
    }
}