using Bplaboral.Infrastructure.Persistence;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Npgsql;

namespace Bplaboral.Web.Configuration;

/// <summary>
/// Readiness check for the PostgreSQL dependency (T0-05b).
/// </summary>
/// <remarks>
/// <para>
/// Registered only when <c>ConnectionStrings:Default</c> is configured, mirroring the conditional
/// <see cref="BplaboralDbContext"/> registration of T0-06a: an environment with no database has no
/// database dependency to report, and "a database is mandatory in this environment" is a
/// startup-validation concern owned by T0-11b, not a readiness concern.
/// </para>
/// <para>
/// <b>Why not the DbContext.</b> An earlier version resolved the scoped
/// <see cref="BplaboralDbContext"/>, started <c>Database.CanConnectAsync</c> and bounded the wait
/// with <c>WaitAsync</c>. That bounds the <i>caller</i>, not the operation: Npgsql derives its
/// connect timeout from the connection string and does not abort an in-flight socket connect when
/// the token fires, so the scope was disposed while the open was still running, leaving an
/// abandoned operation to complete against a disposed context and, with pooling enabled, a live
/// connector that could return to the pool after the context was gone. Measured: a probe against an
/// unresponsive address ignored a 5 s token and took the provider's 15 s timeout.
/// </para>
/// <para>
/// This version owns the whole operation: one short-lived connection, created with
/// <c>Pooling=false</c> and a <c>Timeout</c> equal to the probe budget, opened and awaited to
/// completion before the method returns. There is no task left behind, nothing to observe later,
/// and no shared pool to inherit a half-open connector. The connection string is never logged or
/// returned: only a constant description leaves the check, and the exception is not attached.
/// </para>
/// </remarks>
public sealed class PostgresReadinessCheck : IHealthCheck
{
    private const string UnavailableDescription = "postgres_unavailable";

    private readonly DatabaseOptions database;
    private readonly PostgresReadinessOptions readiness;

    /// <summary>Creates the check over the configured connection string and probe budget.</summary>
    /// <param name="database">Typed persistence options (T0-06a); supplies the connection string.</param>
    /// <param name="readiness">Probe budget and connection overrides.</param>
    public PostgresReadinessCheck(
        IOptions<DatabaseOptions> database,
        IOptions<PostgresReadinessOptions> readiness)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(readiness);

        this.database = database.Value;
        this.readiness = readiness.Value;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!this.database.IsConfigured)
            {
                // Defensive: the registration is conditional, so reaching this means the
                // composition changed underneath the check.
                return HealthCheckResult.Unhealthy(UnavailableDescription);
            }

            var builder = new NpgsqlConnectionStringBuilder(this.database.ConnectionString);

            // The budget is the socket timeout, so the awaited open is always bounded by it. A
            // shorter configured timeout is kept, but zero — which Npgsql reads as "no timeout" —
            // must not defeat the bound.
            int configuredTimeout = builder.Timeout;
            builder.Timeout = configuredTimeout > 0
                ? Math.Min(configuredTimeout, this.readiness.TimeoutSeconds)
                : this.readiness.TimeoutSeconds;

            // No pool: the probe must not share, inherit, or return connectors.
            builder.Pooling = false;

            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Refused, unreachable, timed out, authentication failure, or invalid connection:
            // not ready. The exception is intentionally not attached: see the type remarks.
            return HealthCheckResult.Unhealthy(UnavailableDescription);
        }
    }
}