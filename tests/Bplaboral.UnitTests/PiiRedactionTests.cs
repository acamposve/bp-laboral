using System.Diagnostics;
using System.Text.Json;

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
    public void Logger_EmitsOnlyAllowListedFieldsAndNeverParameterValuesOrExceptionMessage()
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
        string[] lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);

        foreach (string line in lines)
        {
            using JsonDocument document = JsonDocument.Parse(line);
            JsonElement root = document.RootElement;
            Assert.All(root.EnumerateObject(), property => Assert.Contains(property.Name, SafeTelemetrySchema.LogFields));

            Assert.DoesNotContain("worker@example.invalid", line, StringComparison.Ordinal);
            Assert.DoesNotContain("SYNTH-DOC-9001-001", line, StringComparison.Ordinal);
            Assert.DoesNotContain("1234.50", line, StringComparison.Ordinal);
            Assert.DoesNotContain("not-a-real-secret", line, StringComparison.Ordinal);
            Assert.False(root.TryGetProperty("exception_message", out _));
        }

        using JsonDocument first = JsonDocument.Parse(lines[0]);
        Assert.Equal("Information", first.RootElement.GetProperty("level").GetString());
        Assert.Equal("log", first.RootElement.GetProperty("event_id").GetString());
        Assert.Equal("Bplaboral", first.RootElement.GetProperty("service").GetString());
    }

    [Fact]
    public void Logger_EmitsSafeScopeFieldsAndStableEventCode()
    {
        using var writer = new StringWriter();
        using var provider = new RedactingConsoleLoggerProvider(writer, LogLevel.Information);
        ILogger logger = provider.CreateLogger("SafeScopeTests");

        using (SafeLogContext.BeginScope(new SafeLogFields
        {
            Operation = "catalog.read",
            Outcome = "success",
            DurationMs = 12.5,
            Count = 3,
            ErrorCode = "bad\ncode",
            Dependency = "postgres"
        }))
        {
            logger.LogInformation(new EventId(42, "synthetic.operation"), "Synthetic event");
        }

        using JsonDocument document = JsonDocument.Parse(writer.ToString());
        JsonElement root = document.RootElement;
        Assert.Equal("synthetic.operation", root.GetProperty("event_id").GetString());
        Assert.Equal("catalog.read", root.GetProperty("operation").GetString());
        Assert.Equal("success", root.GetProperty("outcome").GetString());
        Assert.Equal(12.5, root.GetProperty("duration_ms").GetDouble());
        Assert.Equal(3, root.GetProperty("count").GetInt32());
        Assert.Equal("bad code", root.GetProperty("error_code").GetString());
        Assert.Equal("postgres", root.GetProperty("dependency").GetString());
        Assert.DoesNotContain("42", root.GetProperty("event_id").GetString()!, StringComparison.Ordinal);
    }

    [Fact]
    public void Logger_IncludesCurrentTraceAndSpanIdentifiers()
    {
        using var writer = new StringWriter();
        using var provider = new RedactingConsoleLoggerProvider(writer, LogLevel.Information);
        ILogger logger = provider.CreateLogger("TraceTests");
        using Activity activity = new("synthetic"); activity.Start();

        logger.LogInformation("Synthetic event");

        using JsonDocument document = JsonDocument.Parse(writer.ToString());
        Assert.Equal(activity.TraceId.ToString(), document.RootElement.GetProperty("trace_id").GetString());
        Assert.Equal(activity.SpanId.ToString(), document.RootElement.GetProperty("span_id").GetString());
    }

    [Fact]
    public void TelemetrySchema_DoesNotAllowIdentityOrPiiFieldsOrMetricLabels()
    {
        Assert.DoesNotContain("email", SafeTelemetrySchema.LogFields);
        Assert.DoesNotContain("documento", SafeTelemetrySchema.LogFields);
        Assert.DoesNotContain("salary", SafeTelemetrySchema.LogFields);
        Assert.DoesNotContain("tenant_name", SafeTelemetrySchema.LogFields);
        Assert.False(SafeTelemetrySchema.IsAllowedMetricLabel("user_id"));
        Assert.False(SafeTelemetrySchema.IsAllowedMetricLabel("tenant_id"));
        Assert.False(SafeTelemetrySchema.IsAllowedMetricLabel("email"));
        Assert.True(SafeTelemetrySchema.IsAllowedMetricLabel("route"));
    }
}