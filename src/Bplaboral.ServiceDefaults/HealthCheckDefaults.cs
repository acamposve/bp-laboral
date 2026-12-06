namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Health-check vocabulary shared by the liveness and readiness endpoints (T0-05b).
/// </summary>
/// <remarks>
/// Two distinct questions are answered by two distinct endpoints:
/// <list type="bullet">
/// <item><description><c>/alive</c> answers "is the process up?" and must never touch a dependency.</description></item>
/// <item><description><c>/health</c> answers "can this process serve traffic?" and must fail when a mandatory dependency is unavailable.</description></item>
/// </list>
/// The tags below let a registration declare which question it belongs to, without making the
/// readiness endpoint depend on a filter: <c>/health</c> runs every registered check, so a new
/// dependency cannot be silently omitted from readiness by forgetting a tag.
/// </remarks>
public static class HealthCheckDefaults
{
    /// <summary>Tag for dependency checks that decide readiness.</summary>
    public const string Readiness = "ready";

    /// <summary>Tag for the process-liveness check.</summary>
    public const string Liveness = "live";

    /// <summary>
    /// Per-check budget. A hung dependency must not hang the probe: the health-check service
    /// cancels a registration that exceeds this budget and reports it as a failure.
    /// </summary>
    public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(5);
}