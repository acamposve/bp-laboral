using System.Text.RegularExpressions;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Redacts common PII/secret shapes before a value is written to a log sink.
/// It is a defense-in-depth filter, not a substitute for not logging PII.
/// </summary>
public static class PiiRedaction
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex EmailRegex = new(
        @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ConnectionSecretRegex = new(
        @"(?<key>\b(?:password|pwd|user\s*id|uid|accountkey|sharedaccesskey|clientsecret|client_secret)\b)\s*=\s*[^;\s]+",
        RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex BearerRegex = new(
        @"\bBearer\s+[A-Za-z0-9._~+/=-]+",
        RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex SensitiveFieldRegex = new(
        @"(?<key>\b(?:documento|cedula|cédula|dni|national[_-]?id|salary|salario|sueldo|email|correo|nombre|name|token|secret|api[_-]?key|legacy[_-]?bridge[_-]?key)\b)\s*[:=]\s*[^\s,;]+",
        RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ControlCharacterRegex = new(
        @"[\x00-\x1F\x7F]+",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant,
        RegexTimeout);

    /// <summary>Redacts common PII/secret shapes from a log value.</summary>
    public static string Redact(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        string redacted = value;
        redacted = EmailRegex.Replace(redacted, "[REDACTED_EMAIL]");
        redacted = ConnectionSecretRegex.Replace(redacted, "${key}=[REDACTED]");
        redacted = BearerRegex.Replace(redacted, "Bearer [REDACTED]");
        redacted = SensitiveFieldRegex.Replace(redacted, "${key}=[REDACTED]");
        return redacted;
    }

    /// <summary>Redacts and removes control characters that could forge log lines.</summary>
    public static string SanitizeForLog(string? value)
    {
        string redacted = Redact(value);
        return ControlCharacterRegex.Replace(redacted, " ");
    }
}