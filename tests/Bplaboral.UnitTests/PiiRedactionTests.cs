using Bplaboral.ServiceDefaults;

using Microsoft.Extensions.Logging;

namespace Bplaboral.UnitTests;

public sealed class PiiRedactionTests
{
    [Fact]
    public void Redact_RemovesCommonPiiAndSecretValues()
    {
        const string input =
            "email=worker@example.invalid; documento=SYNTH-DOC-9001-001; " +
            "salary=1234.50; Password=not-a-real-secret; Authorization=Bearer abc.def.ghi";

        string redacted = PiiRedaction.Redact(input);

        Assert.DoesNotContain("worker@example.invalid", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("SYNTH-DOC-9001-001", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("1234.50", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("not-a-real-secret", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("abc.def.ghi", redacted, StringComparison.Ordinal);
        Assert.Contains("[REDACTED", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void SanitizeForLog_RemovesControlCharacters()
    {
        string sanitized = PiiRedaction.SanitizeForLog("line1\nline2\rline3\tline4");

        Assert.DoesNotContain('\n', sanitized);
        Assert.DoesNotContain('\r', sanitized);
        Assert.DoesNotContain('\t', sanitized);
    }

    [Fact]
    public void RedactingLogger_RedactsMessageAndException()
    {
        using var writer = new StringWriter();
        using var provider = new RedactingConsoleLoggerProvider(writer, LogLevel.Information);
        ILogger logger = provider.CreateLogger("PiiRedactionTests");

        logger.LogInformation(
            "email={Email}; documento={Documento}; salary={Salary}; connection={Connection}",
            "worker@example.invalid",
            "SYNTH-DOC-9001-001",
            "1234.50",
            "Password=not-a-real-secret;Server=synthetic");

        logger.LogError(
            new InvalidOperationException("Password=not-a-real-secret; email=worker@example.invalid"),
            "Synthetic failure");

        string output = writer.ToString();
        Assert.DoesNotContain("worker@example.invalid", output, StringComparison.Ordinal);
        Assert.DoesNotContain("SYNTH-DOC-9001-001", output, StringComparison.Ordinal);
        Assert.DoesNotContain("1234.50", output, StringComparison.Ordinal);
        Assert.DoesNotContain("not-a-real-secret", output, StringComparison.Ordinal);
        Assert.Contains("[REDACTED", output, StringComparison.Ordinal);
        Assert.Contains("\"level\":\"Information\"", output, StringComparison.Ordinal);
    }
}