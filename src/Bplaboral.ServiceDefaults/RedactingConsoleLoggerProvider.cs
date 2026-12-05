using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Minimal structured console logger that redacts message and exception text
/// before writing a JSON line. It deliberately excludes request/response bodies,
/// headers, cookies, SQL parameters, and scope values.
/// </summary>
public sealed class RedactingConsoleLoggerProvider : ILoggerProvider
{
    private readonly TextWriter _writer;
    private readonly LogLevel _minimumLevel;

    public RedactingConsoleLoggerProvider(TextWriter? writer = null, LogLevel minimumLevel = LogLevel.Information)
    {
        _writer = writer ?? Console.Out;
        _minimumLevel = minimumLevel;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new RedactingConsoleLogger(categoryName, _writer, _minimumLevel);
    }

    public void Dispose()
    {
    }

    private sealed class RedactingConsoleLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly TextWriter _writer;
        private readonly LogLevel _minimumLevel;

        public RedactingConsoleLogger(string categoryName, TextWriter writer, LogLevel minimumLevel)
        {
            _categoryName = categoryName;
            _writer = writer;
            _minimumLevel = minimumLevel;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return NullScope.Instance;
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

            var payload = new Dictionary<string, object?>
            {
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                ["level"] = logLevel.ToString(),
                ["category"] = _categoryName,
                ["event_id"] = eventId.Id,
                ["message"] = PiiRedaction.SanitizeForLog(formatter(state, exception))
            };

            if (exception is not null)
            {
                payload["exception_type"] = exception.GetType().Name;
                payload["exception_message"] = PiiRedaction.Redact(exception.Message);
            }

            string? correlationId = CorrelationContext.Current;
            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                payload["correlation_id"] = correlationId;
            }

            string json = JsonSerializer.Serialize(payload);
            lock (_writer)
            {
                _writer.WriteLine(json);
            }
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