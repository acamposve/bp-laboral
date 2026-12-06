using Bplaboral.Infrastructure.Persistence;
using Bplaboral.ServiceDefaults;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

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
/// The check opens a real connection through EF Core. No fake provider, stubbed command, or mocked
/// connection is involved, so a refused, unreachable, or unauthorised server fails the check exactly
/// as it would fail the application. The caught exception is not attached and the description is
/// constant: host, port, database name, and credential detail never reach the response body or the
/// log.
/// </para>
/// </remarks>
public sealed class PostgresReadinessCheck : IHealthCheck
{
    private const string UnavailableDescription = "postgres_unavailable";

    private readonly IServiceScopeFactory scopeFactory;

    /// <summary>Creates the check over the host's scope factory.</summary>
    /// <param name="scopeFactory">
    /// Used to resolve the scoped <see cref="BplaboralDbContext"/>; health checks are singletons and
    /// must not capture a scoped service.
    /// </param>
    public PostgresReadinessCheck(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        this.scopeFactory = scopeFactory;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        // The provider's own connect timeout (Npgsql default: 15 s) is longer than a readiness
        // probe may take, and an in-flight socket connect does not reliably observe cancellation.
        // The budget is therefore enforced here; the registration timeout stays as a second line.
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(HealthCheckDefaults.CheckTimeout);

        try
        {
            await using AsyncServiceScope scope = this.scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<BplaboralDbContext>();

            Task<bool> connect = dbContext.Database.CanConnectAsync(budget.Token);
            ObserveOrphanedConnect(connect);

            bool canConnect = await connect.WaitAsync(budget.Token);

            return canConnect
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy(UnavailableDescription);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Unreachable, refused, authentication failure, exhausted budget, or invalid
            // connection: not ready. The exception is intentionally not attached: see the type
            // remarks.
            return HealthCheckResult.Unhealthy(UnavailableDescription);
        }
    }

    /// <summary>
    /// Attaches an observer to the connect task so that a task abandoned after the budget expires
    /// cannot surface later as an unobserved task exception.
    /// </summary>
    private static void ObserveOrphanedConnect(Task<bool> connect)
    {
        _ = connect.ContinueWith(
            static task => _ = task.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}