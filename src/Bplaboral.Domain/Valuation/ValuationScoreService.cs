namespace Bplaboral.Domain.Valuation;

/// <summary>Stable validation codes for the pure valuation score calculation.</summary>
public enum ValuationErrorCode
{
    MissingFactor,
    NullFactor,
    NegativeFactor,
    UnknownFactor,
    FactorOutOfRange,
    TotalExceedsMaximum,
    InvalidNumber,
    Overflow
}

/// <summary>One validation error; carries only a code and a factor name.</summary>
public sealed record ValuationValidationError(ValuationErrorCode Code, string Factor);

/// <summary>Result of a pure valuation calculation. Score is null when invalid.</summary>
public sealed record ValuationScoreResult(int? Score, IReadOnlyList<ValuationValidationError> Errors)
{
    public bool IsValid => this.Score is not null && this.Errors.Count == 0;
}

/// <summary>
/// Pure, server-authoritative unweighted 14/12 factor sum approved by
/// T2-08-SCORE-PURE-001. It intentionally does not enforce an unapproved maximum,
/// total cap, rounding rule, or persistence policy; those remain D-02/D-04.
/// </summary>
public static class ValuationScoreService
{
    public static ValuationScoreResult CalculateFromStrings(
        ValuationCategory category,
        IReadOnlyDictionary<string, string?> factors)
    {
        ArgumentNullException.ThrowIfNull(factors);
        var parsed = new Dictionary<string, int?>(StringComparer.Ordinal);
        var errors = new List<ValuationValidationError>();

        foreach ((string key, string? value) in factors)
        {
            if (value is null)
            {
                parsed[key] = null;
            }
            else if (int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number))
            {
                parsed[key] = number;
            }
            else
            {
                errors.Add(new ValuationValidationError(ValuationErrorCode.InvalidNumber, key));
            }
        }

        if (errors.Count > 0)
        {
            return new ValuationScoreResult(null, errors);
        }

        return Calculate(category, parsed);
    }

    public static ValuationScoreResult Calculate(
        ValuationCategory category,
        IReadOnlyDictionary<string, int?> factors)
    {
        ArgumentNullException.ThrowIfNull(factors);

        IReadOnlyList<string> required = ValuationFactorCatalog.For(category);
        var errors = new List<ValuationValidationError>();

        foreach (string factor in required)
        {
            if (!factors.TryGetValue(factor, out int? value))
            {
                errors.Add(new ValuationValidationError(ValuationErrorCode.MissingFactor, factor));
            }
            else if (value is null)
            {
                errors.Add(new ValuationValidationError(ValuationErrorCode.NullFactor, factor));
            }
            else if (value < 0)
            {
                errors.Add(new ValuationValidationError(ValuationErrorCode.NegativeFactor, factor));
            }
            else if (value > 1000)
            {
                errors.Add(new ValuationValidationError(ValuationErrorCode.FactorOutOfRange, factor));
            }
        }

        foreach (string factor in factors.Keys.Where(key => !required.Contains(key, StringComparer.Ordinal)))
        {
            errors.Add(new ValuationValidationError(ValuationErrorCode.UnknownFactor, factor));
        }

        if (errors.Count > 0)
        {
            return new ValuationScoreResult(null, errors);
        }

        try
        {
            int score = 0;
            checked
            {
                foreach (string factor in required)
                {
                    score += factors[factor]!.Value;
                }
            }

            if (score > 1000)
            {
                return new ValuationScoreResult(
                    null,
                    [new ValuationValidationError(ValuationErrorCode.TotalExceedsMaximum, "score")]);
            }

            return new ValuationScoreResult(score, []);
        }
        catch (OverflowException)
        {
            return new ValuationScoreResult(
                null,
                [new ValuationValidationError(ValuationErrorCode.Overflow, "score")]);
        }
    }
}