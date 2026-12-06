namespace Bplaboral.Web.Configuration;

/// <summary>
/// Startup configuration required by the fail-closed deployment checks (T0-11b).
/// Values are supplied externally; this type never contains defaults that could be
/// mistaken for production credentials.
/// </summary>
public sealed class RuntimeConfigurationOptions
{
    public string? ConnectionString { get; set; }

    public string? DataProtectionKeyRingPath { get; set; }

    public string? StorageDocumentsRoot { get; set; }

    public string? AuditSink { get; set; }

    public string? TelemetryOtlpEndpoint { get; set; }

    public string? CookieSecurePolicy { get; set; }

    public bool RequireHttps { get; set; }

    public IReadOnlyList<string> EnabledFeatureFlags { get; set; } = [];
}