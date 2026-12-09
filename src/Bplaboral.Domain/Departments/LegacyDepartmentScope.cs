namespace Bplaboral.Domain.Departments;

public sealed record LegacyDepartmentScope(
    IReadOnlyList<long> ValidDepartmentIds,
    IReadOnlyList<string> QuarantinedTokens);

/// <summary>
/// Parses the legacy comma-separated <c>p_departamentos</c> value without building SQL.
/// Values are trimmed, deduplicated and invalid tokens are quarantined for review.
/// </summary>
public static class LegacyDepartmentScopeParser
{
    public static LegacyDepartmentScope Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new LegacyDepartmentScope([], []);
        }

        var valid = new List<long>();
        var quarantined = new List<string>();
        var seen = new HashSet<long>();
        foreach (string token in value.Split(',', StringSplitOptions.TrimEntries))
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                continue;
            }

            if (!long.TryParse(token, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long id)
                || id <= 0)
            {
                quarantined.Add(token);
                continue;
            }

            if (seen.Add(id))
            {
                valid.Add(id);
            }
        }

        return new LegacyDepartmentScope(valid, quarantined);
    }
}