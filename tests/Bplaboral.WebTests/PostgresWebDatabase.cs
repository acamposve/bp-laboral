using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Bplaboral.WebTests;

/// <summary>
/// Ephemeral PostgreSQL database for the web tests that must exercise the real HTTP pipeline
/// against real persistence (F8).
/// </summary>
/// <remarks>
/// <para>
/// Same operator-supplied server convention as the PostgreSQL integration tests
/// (<c>BPLABORAL_TEST_POSTGRES</c>, an admin connection string, plus
/// <c>BPLABORAL_REQUIRE_POSTGRES=1</c> to forbid skipping). Each run creates a uniquely named
/// database, so no test touches an existing schema, and drops it afterwards. No credential is
/// ever written to a file.
/// </para>
/// <para>
/// This is the HTTP-host counterpart of <c>Bplaboral.IntegrationTests.Persistence.PostgresTestDatabase</c>:
/// the integration project keeps its own fixture because the two assemblies do not reference each
/// other, and only the create / migrate / drop part is needed here. PostgreSQL is used directly;
/// SQLite is not an acceptable substitute (<c>constitution.md</c> §7).
/// </para>
/// </remarks>
internal sealed class PostgresWebDatabase : IAsyncDisposable
{
    /// <summary>Environment variable holding the admin connection string.</summary>
    internal const string EnvironmentVariable = "BPLABORAL_TEST_POSTGRES";

    /// <summary>When set to <c>1</c> a missing server fails the test instead of skipping it.</summary>
    internal const string RequireEnvironmentVariable = "BPLABORAL_REQUIRE_POSTGRES";

    private readonly string adminConnectionString;
    private readonly string databaseName;

    private PostgresWebDatabase(string adminConnectionString, string databaseName)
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

    /// <summary>
    /// Skips the test when no server is configured, unless the require flag forbids skipping — in
    /// that case the test fails, so CI can never go green with the database tests skipped.
    /// </summary>
    internal static void EnsureAvailable()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable)))
        {
            return;
        }

        bool required = string.Equals(
            Environment.GetEnvironmentVariable(RequireEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

        if (required)
        {
            throw new InvalidOperationException(
                $"{EnvironmentVariable} is not set while {RequireEnvironmentVariable}=1. " +
                "This environment must provide PostgreSQL; refusing to skip the test.");
        }

        Skip.If(
            true,
            $"{EnvironmentVariable} is not set. Export an admin PostgreSQL connection string to run " +
            "the HTTP persistence tests. See docs/migration/PERSISTENCE_BASELINE.md.");
    }

    /// <summary>Creates a uniquely named database and applies every EF Core migration to it.</summary>
    internal static async Task<PostgresWebDatabase> CreateMigratedAsync(CancellationToken cancellationToken = default)
    {
        string admin = Environment.GetEnvironmentVariable(EnvironmentVariable)
            ?? throw new InvalidOperationException($"{EnvironmentVariable} is not configured.");

        // PostgreSQL identifiers are limited to 63 bytes; 32 hex characters leave room for the prefix.
        string name = $"bplaboral_web_{Guid.NewGuid():N}"[..32];

        await using (var connection = new NpgsqlConnection(admin))
        {
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlCommand create = connection.CreateCommand();
            create.CommandText = $"CREATE DATABASE \"{name}\"";
            await create.ExecuteNonQueryAsync(cancellationToken);
        }

        var database = new PostgresWebDatabase(admin, name);
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync(cancellationToken);
        return database;
    }

    /// <summary>Builds a context pointed at this ephemeral database.</summary>
    internal BplaboralDbContext CreateContext()
    {
        var options = new DatabaseOptions { ConnectionString = ConnectionString };
        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(builder.Options);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var connection = new NpgsqlConnection(this.adminConnectionString);
            await connection.OpenAsync();

            await using (NpgsqlCommand terminate = connection.CreateCommand())
            {
                terminate.CommandText =
                    "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @name AND pid <> pg_backend_pid()";
                terminate.Parameters.AddWithValue("name", this.databaseName);
                await terminate.ExecuteNonQueryAsync();
            }

            await using NpgsqlCommand drop = connection.CreateCommand();
            drop.CommandText = $"DROP DATABASE IF EXISTS \"{this.databaseName}\"";
            await drop.ExecuteNonQueryAsync();
        }
        catch (NpgsqlException)
        {
            // Cleanup must not mask a test failure; the disposable server is discarded anyway.
        }
    }
}