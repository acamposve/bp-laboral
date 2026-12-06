using System.Net;
using System.Net.Sockets;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Bplaboral.WebTests;

/// <summary>
/// Readiness behaviour of <c>/health</c> against its real dependencies, and liveness of
/// <c>/alive</c> in the same conditions (T0-05b).
/// </summary>
/// <remarks>
/// <para>
/// No test here stands a fake in for the database. The unavailable case points the application at a
/// loopback port that nothing is listening on, so EF Core performs a real TCP connect and the real
/// failure path runs. The available case uses the same operator-supplied server convention as the
/// PostgreSQL integration tests (<c>BPLABORAL_TEST_POSTGRES</c>, see
/// <c>docs/migration/PERSISTENCE_BASELINE.md</c>) and skips — never falsely passes — when no server
/// is available.
/// </para>
/// <para>
/// The data-protection failure is produced by pointing the real provider at an unusable key store,
/// not by replacing the check: the protect/unprotect round trip is what fails.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because the composition root reads
/// configuration while the host is being built, so the value has to be in the process environment
/// rather than in the factory's post-build configuration. That is the same constraint and the same
/// isolation rationale as <see cref="PersistenceRegistrationTests"/>.
/// </para>
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ReadinessEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";
    private const string TestPostgresVariable = "BPLABORAL_TEST_POSTGRES";
    private const string RequirePostgresVariable = "BPLABORAL_REQUIRE_POSTGRES";

    [Fact]
    public async Task Readiness_IsNotReadyWhenConfiguredDatabaseIsUnreachable()
    {
        int closedPort = GetClosedPort();

        using var connectionString = new ConnectionStringScope(
            $"Host=127.0.0.1;Port={closedPort};Database=bplaboral_readiness;Username=readiness;Timeout=5");
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage health = await client.GetAsync("/health");
        HttpResponseMessage alive = await client.GetAsync("/alive");
        string body = await health.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
        Assert.Contains("not_ready", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);

        // The failure is reported as a status, never as an explanation.
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
        Assert.DoesNotContain(
            closedPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
            body,
            StringComparison.Ordinal);
        Assert.DoesNotContain("postgres_unavailable", body, StringComparison.Ordinal);
        Assert.DoesNotContain("bplaboral_readiness", body, StringComparison.OrdinalIgnoreCase);
    }

    [SkippableFact]
    public async Task Readiness_IsReadyWhenConfiguredDatabaseIsReachable()
    {
        string? serverConnectionString = Environment.GetEnvironmentVariable(TestPostgresVariable);
        EnsurePostgresOrSkip(serverConnectionString);

        using var connectionString = new ConnectionStringScope(serverConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage health = await client.GetAsync("/health");
        string body = await health.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Contains("ready", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Readiness_IsNotReadyWhenDataProtectionKeyStoreIsUnusable()
    {
        string blockerFile = Path.Combine(Path.GetTempPath(), $"bplaboral-dp-{Guid.NewGuid():N}");
        await File.WriteAllTextAsync(blockerFile, "not a directory");

        try
        {
            // A directory below a *file* cannot be created, so the real key store fails and the
            // real protect/unprotect round trip throws.
            string unusableKeyDirectory = Path.Combine(blockerFile, "keys");

            using var connectionString = new ConnectionStringScope(null);
            using WebApplicationFactory<Program> factory = CreateFactory(services => services
                .AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(unusableKeyDirectory)));
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage health = await client.GetAsync("/health");
            HttpResponseMessage alive = await client.GetAsync("/alive");
            string body = await health.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
            Assert.Contains("not_ready", body, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
            Assert.DoesNotContain("data_protection_unavailable", body, StringComparison.Ordinal);
            Assert.DoesNotContain(blockerFile, body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(blockerFile);
        }
    }

    [Fact]
    public async Task Readiness_ReportsNoDatabaseDependencyWhenPostgresIsNotConfigured()
    {
        using var connectionString = new ConnectionStringScope(null);
        using WebApplicationFactory<Program> factory = CreateFactory();

        HealthReport report = await factory.Services
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync();

        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.DoesNotContain("postgres", report.Entries.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("data-protection", report.Entries.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("self", report.Entries.Keys, StringComparer.OrdinalIgnoreCase);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        Action<IServiceCollection>? configureServices = null)
    {
        return new ReadinessFactory(configureServices);
    }

    private static void EnsurePostgresOrSkip(string? connectionString)
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        // Same convention as the integration tests: CI sets the require flag, so a missing server
        // fails the run instead of quietly skipping (T0-07a).
        bool required = string.Equals(
            Environment.GetEnvironmentVariable(RequirePostgresVariable),
            "1",
            StringComparison.Ordinal);

        if (required)
        {
            throw new InvalidOperationException(
                $"{TestPostgresVariable} is not set while {RequirePostgresVariable}=1. " +
                "This environment must provide PostgreSQL; refusing to skip the readiness test.");
        }

        Skip.If(
            true,
            $"{TestPostgresVariable} is not set. Export an admin PostgreSQL connection string to run " +
            "the reachable-readiness test. See docs/migration/PERSISTENCE_BASELINE.md.");
    }

    private static int GetClosedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>
    /// Sets <c>ConnectionStrings__Default</c> for the duration of a test and restores the previous
    /// value afterwards, so an ambient value on the developer machine cannot decide the outcome and
    /// no other collection observes the temporary value.
    /// </summary>
    private sealed class ConnectionStringScope : IDisposable
    {
        private readonly string? previous;

        internal ConnectionStringScope(string? value)
        {
            this.previous = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            Environment.SetEnvironmentVariable(ConnectionStringVariable, value);
        }

        public void Dispose() => Environment.SetEnvironmentVariable(ConnectionStringVariable, this.previous);
    }

    private sealed class ReadinessFactory : WebApplicationFactory<Program>
    {
        private readonly Action<IServiceCollection>? configureServices;

        internal ReadinessFactory(Action<IServiceCollection>? configureServices)
        {
            this.configureServices = configureServices;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            if (this.configureServices is not null)
            {
                builder.ConfigureTestServices(this.configureServices);
            }
        }
    }
}