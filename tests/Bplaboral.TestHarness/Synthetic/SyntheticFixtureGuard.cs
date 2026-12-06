using System.Text.RegularExpressions;

namespace Bplaboral.TestHarness.Synthetic;

/// <summary>One guard finding. The excerpt is deliberately short and never includes the full value.</summary>
public sealed record SyntheticFixtureViolation(string File, int Line, string Rule, string Excerpt);

/// <summary>
/// Guard for committed synthetic fixtures. Only <c>.invalid</c> email addresses, <c>SYNTH</c>
/// markers and non-numeric salary placeholders are accepted. This is a test-data guard, not a
/// production log redactor.
/// </summary>
public static class SyntheticFixtureGuard
{
    private static readonly string[] ScannedExtensions = [".json", ".csv", ".md", ".txt", ".sql"];
    private static readonly Regex EmailRegex = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.NonBacktracking);
    private static readonly Regex DocumentRegex = new(@"(?i)\b(?:documento|cedula|cédula|dni|national[_-]?id)\b\s*[:=]\s*[""']?(?<value>[0-9]{6,12})", RegexOptions.NonBacktracking);
    private static readonly Regex SalaryRegex = new(@"(?i)\b(?:salary|salario|sueldo)\b\s*[:=]\s*[""']?(?<value>[0-9][0-9.,]*)", RegexOptions.NonBacktracking);
    private static readonly Regex SecretRegex = new(@"(?i)\b(?:password|pwd|secret[_-]?key|(?:client[_-]?)?secret|credential|(?:api|access|refresh|session|auth)[_-]?token|token|bearer|api[_-]?key|connection[_-]?string|signing[_-]?key|encryption[_-]?key|private[_-]?key)\b\s*[:=]\s*[""']?(?<value>[^""'\s,;]+)", RegexOptions.NonBacktracking);

    public static IReadOnlyList<SyntheticFixtureViolation> ScanDirectory(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        if (!Directory.Exists(root))
        {
            return [];
        }

        var violations = new List<SyntheticFixtureViolation>();
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                     .Where(file => ScannedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                     .Order(StringComparer.Ordinal))
        {
            violations.AddRange(ScanText(file, File.ReadAllText(file)));
        }

        return violations;
    }

    public static IReadOnlyList<SyntheticFixtureViolation> ScanText(string file, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var violations = new List<SyntheticFixtureViolation>();
        string[] lines = text.Split('\n');

        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            int lineNumber = index + 1;

            foreach (Match match in EmailRegex.Matches(line))
            {
                if (!match.Value.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add(new SyntheticFixtureViolation(file, lineNumber, "non-synthetic-email", Short(match.Value)));
                }
            }

            AddIfNumeric(DocumentRegex, line, file, lineNumber, "unsafe-document", violations);
            AddIfNumeric(SalaryRegex, line, file, lineNumber, "real-looking-salary", violations);
            AddIfSecret(SecretRegex, line, file, lineNumber, violations);
        }

        return violations;
    }

    private static void AddIfNumeric(Regex regex, string line, string file, int lineNumber, string rule, List<SyntheticFixtureViolation> violations)
    {
        foreach (Match match in regex.Matches(line))
        {
            string value = match.Groups["value"].Value;
            if (value.Contains("SYNTH", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            violations.Add(new SyntheticFixtureViolation(file, lineNumber, rule, Short(value)));
        }
    }

    private static void AddIfSecret(Regex regex, string line, string file, int lineNumber, List<SyntheticFixtureViolation> violations)
    {
        foreach (Match match in regex.Matches(line))
        {
            string value = match.Groups["value"].Value;
            if (value.Contains("SYNTH", StringComparison.OrdinalIgnoreCase)
                || value.Contains("[REDACTED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith('<'))
            {
                continue;
            }

            violations.Add(new SyntheticFixtureViolation(file, lineNumber, "secret-value", "[REDACTED]"));
        }
    }

    private static string Short(string value)
    {
        const int maximum = 24;
        string trimmed = value.Trim();
        return trimmed.Length <= maximum ? trimmed : trimmed[..maximum] + "…";
    }
}