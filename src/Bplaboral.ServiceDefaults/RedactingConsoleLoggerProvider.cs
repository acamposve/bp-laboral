using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Structured JSON console logger with an allow-listed schema (T0-13b). It never serializes
/// arbitrary scope state, request data, SQL parameters, exception messages, or domain objects.
/// </summary>
public sealed class RedactingConsoleLoggerProvider : ILoggerProvider
{
    private readonly TextWriter _writer;
    private readonly LogLevel _minimumLevel;
    private readonly string _serviceName;
    private readonly string _serviceVersion;
    private readonly string _environment;

    public RedactingConsoleLoggerProvider(
        TextWriter? writer = null,
        LogLevel minimumLevel = LogLevel.Information,
        string serviceName = "Bplaboral",
        string serviceVersion = "unknown",
        string environment = "unknown")
    {
        _writer = writer ?? Console.Out;
        _minimumLevel = minimumLevel;
        _serviceName = serviceName;
        _serviceVersion = serviceVersion;
        _environment = environment;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new RedactingConsoleLogger(
            categoryName,
            _writer,
            _minimumLevel,
            _serviceName,
            _serviceVersion,
            _environment);
    }

    public void Dispose()
    {
    }

    private sealed class RedactingConsoleLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly TextWriter _writer;
        private readonly LogLevel _minimumLevel;
        private readonly string _serviceName;
        private readonly string _serviceVersion;
        private readonly string _environment;

        public RedactingConsoleLogger(
            string categoryName,
            TextWriter writer,
            LogLevel minimumLevel,
            string serviceName,
            string serviceVersion,
            string environment)
        {
            _categoryName = categoryName;
            _writer = writer;
            _minimumLevel = minimumLevel;
            _serviceName = serviceName;
            _serviceVersion = serviceVersion;
            _environment = environment;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return state is SafeLogFields fields
                ? SafeLogContext.BeginScope(fields)
                : NullScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel != LogLevel.None && logLevel >= _minimumLevel;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            SafeLogFields? fields = SafeLogContext.Current;
            Activity? activity = Activity.Current;
            var payload = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                ["level"] = logLevel.ToString(),
                ["service"] = Safe(_serviceName),
                ["service_version"] = Safe(_serviceVersion),
                ["environment"] = Safe(_environment),
                ["category"] = Safe(_categoryName),
                ["event_id"] = EventCode(eventId),
                ["message_template"] = MessageTemplate(state),
                ["correlation_id"] = CorrelationContext.Current,
                ["trace_id"] = activity?.TraceId.ToString(),
                ["span_id"] = activity?.SpanId.ToString(),
                ["operation"] = fields is null ? null : Safe(fields.Operation),
                ["outcome"] = fields is null ? null : Safe(fields.Outcome),
                ["duration_ms"] = fields?.DurationMs,
                ["count"] = fields?.Count,
                ["error_code"] = fields is null ? null : Safe(fields.ErrorCode),
                ["dependency"] = fields is null ? null : Safe(fields.Dependency),
                ["exception_type"] = exception?.GetType().Name
            };

            if (exception is not null && string.IsNullOrWhiteSpace(payload["error_code"]?.ToString()))
            {
                payload["error_code"] = "exception";
            }

            // Defense in depth: only the documented schema leaves the process, even if a future
            // change adds a field to the dictionary above without updating the policy.
            foreach (string key in payload.Keys.Where(key => !SafeTelemetrySchema.LogFields.Contains(key)).ToArray())
            {
                payload.Remove(key);
            }

            string json = JsonSerializer.Serialize(payload);
            lock (_writer)
            {
                _writer.WriteLine(json);
            }
        }

        private static string EventCode(EventId eventId)
        {
            string code = string.IsNullOrWhiteSpace(eventId.Name) ? "log" : eventId.Name;
            return Safe(code) ?? "log";
        }

        private static string MessageTemplate<TState>(TState state)
        {
            if (state is IReadOnlyList<KeyValuePair<string, object?>> values)
            {
                foreach ((string key, object? value) in values)
                {
                    if (string.Equals(key, "{OriginalFormat}", StringComparison.Ordinal)
                        && value is string template
                        && !string.IsNullOrWhiteSpace(template))
                    {
                        return Safe(template) ?? "event";
                    }
                }
            }

            return "event";
        }

        private static string? Safe(string? value)
        {
            return string.IsNullOrEmpty(value) ? value : PiiRedaction.SanitizeForLog(value);
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();

            private NullScope()
            {
            }

            public void Dispose()
            {
            }
        }
    }
}