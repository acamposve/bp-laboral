namespace Bplaboral.ServiceDefaults;

/// <summary>
/// The only fields the application logger is allowed to emit, plus the metric label
/// vocabulary. Unknown fields are never serialized; metric labels are deliberately
/// limited to bounded, non-identifying dimensions.
/// </summary>
public static class SafeTelemetrySchema
{
    public static IReadOnlySet<string> LogFields { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "timestamp",
        "level",
        "service",
        "service_version",
        "environment",
        "category",
        "event_id",
        "message_template",
        "correlation_id",
        "trace_id",
        "span_id",
        "operation",
        "outcome",
        "duration_ms",
        "count",
        "error_code",
        "dependency",
        "exception_type"
    };

    public static IReadOnlySet<string> MetricLabels { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "route",
        "method",
        "status_class",
        "outcome",
        "dependency",
        "operation"
    };

    public static bool IsAllowedMetricLabel(string name)
    {
        return MetricLabels.Contains(name);
    }
}