namespace Bplaboral.Web.Configuration;

/// <summary>
/// Budget and connection settings for the PostgreSQL readiness probe (T0-05b).
/// </summary>
/// <remarks>
/// The probe must fail fast and must never leave work running behind the response. Npgsql does not
/// abort an in-flight socket connect when its cancellation token fires, so the budget is expressed
/// as the connection's own <c>Timeout</c>: the open call always completes — successfully, with an
/// error, or by its socket timeout — before the probe returns.
/// </remarks>
public sealed class PostgresReadinessOptions
{
    /// <summary>Configuration key overriding the probe budget, in seconds.</summary>
    public const string TimeoutKey = "Health:PostgresProbeTimeoutSeconds";

    /// <summary>Default budget, in seconds. Not raised to hide a slow dependency.</summary>
    public const int DefaultTimeoutSeconds = 5;

    /// <summary>Lower bound accepted from configuration.</summary>
    public const int MinTimeoutSeconds = 1;

    /// <summary>Upper bound accepted from configuration.</summary>
    public const int MaxTimeoutSeconds = 60;

    /// <summary>
    /// Grace added to the health-check registration timeout so the probe's own socket timeout
    /// always decides the outcome, instead of the health-check service cancelling the registration.
    /// </summary>
    public const int RegistrationGraceSeconds = 2;

    /// <summary>Effective probe budget, in seconds.</summary>
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;
}