namespace Bplaboral.Domain.Performance;

/// <summary>DES-4 (option B): half-open performance categories; scores above 1000 are rejected.</summary>
public enum PerformanceCategory
{
    Deficient = 1,
    Insufficient = 2,
    Regular = 3,
    Good = 4,
    Excellent = 5,
}

/// <summary>
/// DES-1…DES-6 approved scoring rules, as pure domain logic (no HTTP, EF Core, PostgreSQL
/// or Aspire). Objectives and competencies are scored separately (DES-5 option A); there is
/// no combined total.
/// </summary>
public static class PerformanceScoreCalculator
{
    /// <summary>Legacy rule: objective weights sum to 200.</summary>
    public const int ObjectiveWeightTotal = 200;

    /// <summary>DES-5: competency weights also total 200 (the legacy screen mirrors objectives).</summary>
    public const int CompetencyWeightTotal = 200;

    /// <summary>DES-5: the competency <c>rango</c> uses the same 1–5 scale as task quality.</summary>
    public const int MaxRating = 5;

    public const int MaxCompetencies = 10;

    public const int MaxObjectives = 10;

    /// <summary>DES-3: scores persist as numeric(7,2).</summary>
    public const int ScoreDecimalPlaces = 2;

    /// <summary>DES-4: the maximum score on the 0–1,000 scale; anything above is rejected.</summary>
    public const int MaxScore = 1000;

    /// <summary>
    /// DES-2: a task weight is the objective weight divided by the task count; the division
    /// is exact (decimal) and rounding happens only at persistence, never per task.
    /// </summary>
    public static decimal TaskWeight(int objectiveWeight, int taskCount)
    {
        if (objectiveWeight < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(objectiveWeight));
        }

        if (taskCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(taskCount));
        }

        return objectiveWeight / (decimal)taskCount;
    }

    /// <summary>One task result: task weight × quality (1–5). Unrated tasks never reach here (DES-2).</summary>
    public static decimal TaskResult(decimal taskWeight, int quality)
    {
        if (quality is < 1 or > MaxRating)
        {
            throw new ArgumentOutOfRangeException(nameof(quality));
        }

        return taskWeight * quality;
    }

    /// <summary>
    /// DES-5 option A: <c>puntaje = peso × rango</c> per competency; the competency score is
    /// the sum of the per-competency results (max 200 × 5 = 1,000).
    /// </summary>
    public static decimal CompetencyScore(IReadOnlyList<(int Weight, int Rango)> competencies)
    {
        ValidateCompetencies(competencies);
        decimal total = competencies.Sum(competency => competency.Weight * (decimal)competency.Rango);
        return Round(total);
    }

    /// <summary>DES-5: objectives and competencies are reported separately; no combined total exists.</summary>
    public static decimal ObjectiveScore(IReadOnlyList<(int Weight, IReadOnlyList<int> Qualities)> objectives)
    {
        if (objectives.Count > MaxObjectives)
        {
            throw new ArgumentOutOfRangeException(nameof(objectives));
        }

        int weightTotal = objectives.Sum(objective => objective.Weight);
        if (weightTotal != ObjectiveWeightTotal)
        {
            throw new ArgumentException("Objective weights must sum to 200.", nameof(objectives));
        }

        decimal total = 0m;
        foreach ((int weight, IReadOnlyList<int> qualities) in objectives)
        {
            if (qualities.Count < 1)
            {
                throw new ArgumentException("Every objective needs at least one task.", nameof(objectives));
            }

            decimal taskWeight = TaskWeight(weight, qualities.Count);
            foreach (int quality in qualities)
            {
                total += TaskResult(taskWeight, quality);
            }
        }

        return Round(total);
    }

    /// <summary>DES-4 (option B): half-open ranges; a score above 1,000 is rejected, never clamped.</summary>
    public static PerformanceCategory Categorize(decimal score)
    {
        if (score < 0m || score > MaxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "The score must be within [0, 1000].");
        }

        return score switch
        {
            >= 801m => PerformanceCategory.Excellent,
            >= 601m => PerformanceCategory.Good,
            >= 401m => PerformanceCategory.Regular,
            >= 201m => PerformanceCategory.Insufficient,
            _ => PerformanceCategory.Deficient,
        };
    }

    public static string CategoryLabel(PerformanceCategory category) => category switch
    {
        PerformanceCategory.Excellent => "Excelente",
        PerformanceCategory.Good => "Bueno",
        PerformanceCategory.Regular => "Regular",
        PerformanceCategory.Insufficient => "Insuficiente",
        PerformanceCategory.Deficient => "Deficiente",
        _ => throw new ArgumentOutOfRangeException(nameof(category)),
    };

    /// <summary>DES-3: one rounding step at persistence precision (half-up at 2 dp).</summary>
    public static decimal Round(decimal value) =>
        decimal.Floor((value * 100m) + 0.5m) / 100m;

    private static void ValidateCompetencies(IReadOnlyList<(int Weight, int Rango)> competencies)
    {
        if (competencies.Count < 1 || competencies.Count > MaxCompetencies)
        {
            throw new ArgumentException("Between 1 and 10 competencies are required.", nameof(competencies));
        }

        int weightTotal = competencies.Sum(competency => competency.Weight);
        if (weightTotal != CompetencyWeightTotal)
        {
            throw new ArgumentException("Competency weights must sum to 200.", nameof(competencies));
        }

        foreach ((int _, int rango) in competencies)
        {
            if (rango is < 1 or > MaxRating)
            {
                throw new ArgumentOutOfRangeException(nameof(competencies), "Rango must be within 1–5.");
            }
        }
    }
}