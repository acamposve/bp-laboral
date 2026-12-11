using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Ephemeral database on an operator-supplied PostgreSQL server.
/// </summary>
/// <remarks>
/// The server is supplied through the <c>BPLABORAL_TEST_POSTGRES</c> environment variable (an
/// admin connection string). Each run creates a uniquely named database, so tests never touch an
/// existing schema, and drops it afterwards. No credential is ever written to a file.
/// PostgreSQL is used directly: SQLite is not an acceptable substitute for these tests
/// (<c>constitution.md</c> §7).
/// </remarks>
internal sealed class PostgresTestDatabase : IAsyncDisposable
{
    /// <summary>Environment variable holding the admin connection string.</summary>
    internal const string EnvironmentVariable = "BPLABORAL_TEST_POSTGRES";

    /// <summary>
    /// When set to <c>1</c>, a missing test server fails the test instead of skipping it.
    /// CI sets it so the pipeline can never report green while the PostgreSQL tests were
    /// skipped (T0-07a).
    /// </summary>
    internal const string RequireEnvironmentVariable = "BPLABORAL_REQUIRE_POSTGRES";

    private readonly string adminConnectionString;
    private readonly string databaseName;

    private PostgresTestDatabase(string adminConnectionString, string databaseName)
    {
        this.adminConnectionString = adminConnectionString;
        this.databaseName = databaseName;

        var builder = new NpgsqlConnectionStringBuilder(adminConnectionString)
        {
            Database = databaseName,
        };
        ConnectionString = builder.ConnectionString;
    }

    /// <summary>Connection string of the ephemeral database.</summary>
    internal string ConnectionString { get; }

    /// <summary>True when a test server has been supplied by the environment.</summary>
    internal static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable));

    /// <summary>True when skipping is forbidden and an unavailable server must fail the run.</summary>
    internal static bool IsRequired =>
        string.Equals(Environment.GetEnvironmentVariable(RequireEnvironmentVariable), "1", StringComparison.Ordinal);

    /// <summary>Reason reported when the tests are skipped.</summary>
    internal static string SkipReason =>
        $"{EnvironmentVariable} is not set. Export an admin PostgreSQL connection string, " +
        "e.g. Host=127.0.0.1;Port=5432;Username=test;Database=postgres, to run PostgreSQL tests. " +
        "See docs/migration/PERSISTENCE_BASELINE.md.";

    /// <summary>
    /// Skips the test when no server is configured, unless <see cref="RequireEnvironmentVariable"/>
    /// forbids skipping — in that case the test fails.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// No server is configured and skipping is not allowed in this environment.
    /// </exception>
    internal static void EnsureAvailable()
    {
        if (IsConfigured)
        {
            return;
        }

        if (IsRequired)
        {
            throw new InvalidOperationException(
                $"{EnvironmentVariable} is not set while {RequireEnvironmentVariable}=1. " +
                "This environment must provide PostgreSQL; refusing to skip the test. " +
                "See docs/migration/PERSISTENCE_BASELINE.md.");
        }

        Skip.If(true, SkipReason);
    }

    internal static async Task<PostgresTestDatabase> CreateAsync(CancellationToken cancellationToken = default)
    {
        string admin = Environment.GetEnvironmentVariable(EnvironmentVariable)
            ?? throw new InvalidOperationException($"{EnvironmentVariable} is not configured.");

        // PostgreSQL identifiers are limited to 63 bytes; 32 hex characters leave room for the prefix.
        string name = $"bplaboral_test_{Guid.NewGuid():N}"[..32];

        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync(cancellationToken);
        await using var create = connection.CreateCommand();
        create.CommandText = $"CREATE DATABASE \"{name}\"";
        await create.ExecuteNonQueryAsync(cancellationToken);

        return new PostgresTestDatabase(admin, name);
    }

    /// <summary>Builds a context pointed at this ephemeral database.</summary>
    internal BplaboralDbContext CreateContext()
    {
        var options = new DatabaseOptions { ConnectionString = ConnectionString };
        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(builder.Options);
    }

    /// <summary>Builds a context bound to an explicit tenant context (isolation tests).</summary>
    internal BplaboralDbContext CreateContext(Bplaboral.Application.Tenancy.ITenantContext tenantContext)
    {
        var options = new DatabaseOptions { ConnectionString = ConnectionString };
        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(
            builder.Options,
            new FixedAccessor(tenantContext));
    }

    private sealed class FixedAccessor(Bplaboral.Application.Tenancy.ITenantContext current)
        : Bplaboral.Application.Tenancy.ITenantContextAccessor
    {
        public Bplaboral.Application.Tenancy.ITenantContext Current { get; } = current;
    }

    /// <summary>Base tables present in a schema, ordered by name.</summary>
    internal async Task<IReadOnlyList<string>> GetTableNamesAsync(
        string schema = "public",
        CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = @schema AND table_type = 'BASE TABLE'
            ORDER BY table_name
            """;
        command.Parameters.AddWithValue("schema", schema);

        var names = new List<string>();
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var connection = new NpgsqlConnection(adminConnectionString);
            await connection.OpenAsync();

            await using (var terminate = connection.CreateCommand())
            {
                terminate.CommandText =
                    "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @name AND pid <> pg_backend_pid()";
                terminate.Parameters.AddWithValue("name", databaseName);
                await terminate.ExecuteNonQueryAsync();
            }

            await using var drop = connection.CreateCommand();
            drop.CommandText = $"DROP DATABASE IF EXISTS \"{databaseName}\"";
            await drop.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
            // Cleanup must not mask a test failure; the disposable server is discarded anyway.
        }
    }
}