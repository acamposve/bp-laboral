namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Typed configuration for the PostgreSQL persistence baseline (T0-06a).
/// </summary>
/// <remarks>
/// The connection string is not a property of a committed settings file: it is read from
/// the <c>ConnectionStrings:Default</c> configuration key, which must be supplied by
/// user-secrets, an environment variable (<c>ConnectionStrings__Default</c>), or the Aspire
/// AppHost. No value is ever committed, logged, or echoed in an error message.
/// </remarks>
public sealed class DatabaseOptions
{
    /// <summary>
    /// Configuration key holding the PostgreSQL connection string.
    /// Documented in <c>docs/migration/ENVIRONMENT_MATRIX.md</c> §3.
    /// </summary>
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Maximum number of retry attempts for transient PostgreSQL failures.
    /// </summary>
    public const int DefaultMaxRetryCount = 3;

    /// <summary>
    /// PostgreSQL connection string. Never logged.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Enables EF Core detailed errors. Kept off: detailed errors can leak SQL and values
    /// into logs, which the observability baseline forbids.
    /// </summary>
    public bool EnableDetailedErrors { get; set; }

    /// <summary>
    /// Maximum retry count for transient connection failures.
    /// </summary>
    public int MaxRetryCount { get; set; } = DefaultMaxRetryCount;

    /// <summary>
    /// True when a non-blank connection string is available, which is the only condition
    /// under which the context is registered. An unconfigured environment is a supported
    /// state (fail-safe), not an error: nothing touches PostgreSQL until it is configured.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}