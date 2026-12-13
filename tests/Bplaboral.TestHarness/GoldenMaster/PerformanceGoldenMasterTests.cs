using System.Text.Json;

using Bplaboral.Domain.Performance;

namespace Bplaboral.TestHarness.GoldenMaster;

/// <summary>
/// T5-11 synthetic golden-master campaign for the approved DES-1…DES-6 performance rules.
/// The fixture records inputs, expected objective/competency scores, category edges, half-up
/// rounding, null/zero behaviour and boundary rejections. The legacy snapshot is too thin to
/// claim production parity (43 matrix rows, 1 evaluation, 4/4 competency ratings null), so every
/// case is explicitly synthetic; owner sign-off remains pending at T5-12.
/// </summary>
public sealed class PerformanceGoldenMasterTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Fixture_records_the_synthetic_capture_template()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement capture = fixture.RootElement.GetProperty("capture");

        foreach (string required in new[]
        {
            "case_id", "module", "provenance", "period", "role", "unit", "currency", "formula",
            "rounding", "null_policy", "weights", "legacy_evidence", "approval", "exceptions",
            "intermediates",
        })
        {
            Assert.True(
                capture.TryGetProperty(required, out _),
                $"t5-11-performance.json capture metadata is missing '{required}'.");
        }

        Assert.Equal("performance", capture.GetProperty("module").GetString());
        Assert.Equal("synthetic-only", capture.GetProperty("provenance").GetString());
        Assert.Equal("puntos (0–1000)", capture.GetProperty("unit").GetString());
        Assert.Equal("N/A", capture.GetProperty("currency").GetString());
        Assert.Equal(0, capture.GetProperty("exceptions").GetArrayLength());
        Assert.Contains(
            "pending",
            capture.GetProperty("approval").GetString()!,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            "no production parity",
            capture.GetProperty("legacy_evidence").GetString()!,
            StringComparison.OrdinalIgnoreCase);
        Assert.True(capture.GetProperty("intermediates").GetArrayLength() > 0);
    }

    [Fact]
    public void Objective_scores_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("objective_cases");

        AssertMatches(ExpectedCases(cases), CalculateObjectiveCases(cases));
    }

    [Fact]
    public void Competency_scores_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("competency_cases");

        AssertMatches(ExpectedCases(cases), CalculateCompetencyCases(cases));
    }

    [Fact]
    public void Category_edges_match_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("category_cases");

        AssertMatches(ExpectedCases(cases), CalculateCategoryCases(cases));
    }

    [Fact]
    public void Rounding_matches_the_synthetic_golden_master()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("rounding_cases");

        AssertMatches(ExpectedCases(cases), CalculateRoundingCases(cases));
    }

    [Fact]
    public void Objective_rejections_are_enforced()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement rejections = fixture.RootElement.GetProperty("objective_rejections");

        foreach (JsonProperty property in rejections.EnumerateObject())
        {
            var objectives = ReadObjectives(property.Value.GetProperty("input"));

            Exception exception = Assert.ThrowsAny<ArgumentException>(
                () => PerformanceScoreCalculator.ObjectiveScore(objectives));

            Assert.Equal(
                property.Value.GetProperty("expected_exception").GetString(),
                exception.GetType().Name);
        }
    }

    [Fact]
    public void Competency_rejections_are_enforced()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement rejections = fixture.RootElement.GetProperty("competency_rejections");

        foreach (JsonProperty property in rejections.EnumerateObject())
        {
            var competencies = ReadCompetencies(property.Value.GetProperty("input"));

            Exception exception = Assert.ThrowsAny<ArgumentException>(
                () => PerformanceScoreCalculator.CompetencyScore(competencies));

            Assert.Equal(
                property.Value.GetProperty("expected_exception").GetString(),
                exception.GetType().Name);
        }
    }

    [Fact]
    public void Category_rejections_are_enforced()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement rejections = fixture.RootElement.GetProperty("category_rejections");

        foreach (JsonProperty property in rejections.EnumerateObject())
        {
            decimal score = property.Value.GetProperty("input").GetProperty("score").GetDecimal();

            Exception exception = Assert.ThrowsAny<ArgumentException>(
                () => PerformanceScoreCalculator.Categorize(score));

            Assert.Equal(
                property.Value.GetProperty("expected_exception").GetString(),
                exception.GetType().Name);
        }
    }

    [Fact]
    public void Null_scores_and_ratings_are_explicit_before_finalize()
    {
        PerformanceEvaluation evaluation = PerformanceEvaluation.Create(1, 1, 1, FixedNow);
        Assert.Equal(PerformanceEvaluationStatus.Draft, evaluation.Status);
        Assert.Null(evaluation.ObjectiveScore);
        Assert.Null(evaluation.CompetencyScore);
        Assert.Null(evaluation.SalaryBaseSnapshot);
        Assert.Null(evaluation.FinalizedAtUtc);

        PerformanceTask task = PerformanceTask.Create(1, 1, "Tarea sintética");
        Assert.Null(task.Quality);

        PerformanceCompetency competency = PerformanceCompetency.Create(1, 1, "Competencia sintética", 200);
        Assert.Null(competency.Rango);
    }

    [Fact]
    public void Weight_and_rating_entity_boundaries_are_enforced()
    {
        Assert.Equal(0, PerformanceObjective.Create(1, 1, "Objetivo sintético", 0).Weight);
        Assert.Equal(200, PerformanceObjective.Create(1, 1, "Objetivo sintético", 200).Weight);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceObjective.Create(1, 1, "Objetivo sintético", 201));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceObjective.Create(1, 1, "Objetivo sintético", -1));

        Assert.Equal(0, PerformanceCompetency.Create(1, 1, "Competencia sintética", 0).Weight);
        Assert.Equal(200, PerformanceCompetency.Create(1, 1, "Competencia sintética", 200).Weight);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceCompetency.Create(1, 1, "Competencia sintética", 201));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PerformanceCompetency.Create(1, 1, "Competencia sintética", -1));

        PerformanceTask task = PerformanceTask.Create(1, 1, "Tarea sintética");
        task.Rate(1);
        Assert.Equal(1, task.Quality);
        task.Rate(5);
        Assert.Equal(5, task.Quality);
        Assert.Throws<ArgumentOutOfRangeException>(() => task.Rate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => task.Rate(6));

        PerformanceCompetency competency = PerformanceCompetency.Create(1, 1, "Competencia sintética", 200);
        competency.Rate(1);
        Assert.Equal(1, competency.Rango);
        competency.Rate(5);
        Assert.Equal(5, competency.Rango);
        Assert.Throws<ArgumentOutOfRangeException>(() => competency.Rate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => competency.Rate(6));
    }

    [Fact]
    public void Capture_rerun_is_deterministic()
    {
        string first = SerializeCalculatedSections();
        string second = SerializeCalculatedSections();

        Assert.Equal(first, second);
    }

    private static Dictionary<string, object?> CalculateObjectiveCases(JsonElement cases)
    {
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            decimal score = PerformanceScoreCalculator.ObjectiveScore(
                ReadObjectives(property.Value.GetProperty("input")));
            PerformanceCategory category = PerformanceScoreCalculator.Categorize(score);
            actual[property.Name] = new
            {
                objective_score = score,
                category = category.ToString(),
                category_label = PerformanceScoreCalculator.CategoryLabel(category),
            };
        }

        return actual;
    }

    private static Dictionary<string, object?> CalculateCompetencyCases(JsonElement cases)
    {
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            decimal score = PerformanceScoreCalculator.CompetencyScore(
                ReadCompetencies(property.Value.GetProperty("input")));
            actual[property.Name] = new { competency_score = score };
        }

        return actual;
    }

    private static Dictionary<string, object?> CalculateCategoryCases(JsonElement cases)
    {
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            decimal score = property.Value.GetProperty("input").GetProperty("score").GetDecimal();
            PerformanceCategory category = PerformanceScoreCalculator.Categorize(score);
            actual[property.Name] = new
            {
                category = category.ToString(),
                category_label = PerformanceScoreCalculator.CategoryLabel(category),
            };
        }

        return actual;
    }

    private static Dictionary<string, object?> CalculateRoundingCases(JsonElement cases)
    {
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            decimal value = property.Value.GetProperty("input").GetProperty("value").GetDecimal();
            actual[property.Name] = new { rounded = PerformanceScoreCalculator.Round(value) };
        }

        return actual;
    }

    private static IReadOnlyList<(int Weight, IReadOnlyList<int> Qualities)> ReadObjectives(JsonElement input)
    {
        return input.GetProperty("objectives").EnumerateArray()
            .Select(objective => (
                Weight: objective.GetProperty("weight").GetInt32(),
                Qualities: (IReadOnlyList<int>)objective.GetProperty("qualities")
                    .EnumerateArray()
                    .Select(quality => quality.GetInt32())
                    .ToArray()))
            .ToArray();
    }

    private static IReadOnlyList<(int Weight, int Rango)> ReadCompetencies(JsonElement input)
    {
        return input.GetProperty("competencies").EnumerateArray()
            .Select(competency => (
                Weight: competency.GetProperty("weight").GetInt32(),
                Rango: competency.GetProperty("rango").GetInt32()))
            .ToArray();
    }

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

    private static string SerializeCalculatedSections()
    {
        using JsonDocument fixture = ReadFixture();
        JsonElement root = fixture.RootElement;
        return JsonSerializer.Serialize(new
        {
            objective = CalculateObjectiveCases(root.GetProperty("objective_cases")),
            competency = CalculateCompetencyCases(root.GetProperty("competency_cases")),
            category = CalculateCategoryCases(root.GetProperty("category_cases")),
            rounding = CalculateRoundingCases(root.GetProperty("rounding_cases")),
        });
    }

    private static JsonDocument ReadFixture()
    {
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "TestData",
                "GoldenMaster",
                "t5-11-performance.json")));
    }
}