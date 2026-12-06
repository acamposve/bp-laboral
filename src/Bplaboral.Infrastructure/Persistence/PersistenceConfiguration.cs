using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Single place that decides how the context talks to PostgreSQL, so runtime, design-time
/// tooling, and tests cannot drift apart.
/// </summary>
public static class PersistenceConfiguration
{
    /// <summary>
    /// Assembly that holds the migrations. Pinned so migrations stay inside Infrastructure
    /// even when the context is registered from the Web composition root.
    /// </summary>
    public static string MigrationsAssembly =>
        typeof(BplaboralDbContext).Assembly.GetName().Name ?? "Bplaboral.Infrastructure";

    /// <summary>
    /// Verifies the string is a usable PostgreSQL connection string: it must parse, name a host,
    /// and name a database. A string such as <c>Username=u</c> parses but silently defaults to
    /// localhost, which would send traffic to an unintended server, so it is rejected here.
    /// The value is never returned, logged, or stored.
    /// </summary>
    public static bool IsUsableConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            return !string.IsNullOrWhiteSpace(builder.Host)
                && !string.IsNullOrWhiteSpace(builder.Database);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Applies the Npgsql provider with the approved settings: migrations assembly, transient
    /// retry, detailed errors off by default, and sensitive-data logging always off.
    /// </summary>
    public static DbContextOptionsBuilder UseBplaboralNpgsql(
        this DbContextOptionsBuilder builder,
        DatabaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.IsConfigured)
        {
            throw new InvalidOperationException(
                $"A non-blank '{DatabaseOptions.ConnectionStringName}' connection string is required to configure PostgreSQL.");
        }

        builder.UseNpgsql(options.ConnectionString, npgsql =>
        {
            npgsql.MigrationsAssembly(MigrationsAssembly);
            npgsql.EnableRetryOnFailure(options.MaxRetryCount);
        });

        // Observability baseline forbids SQL text, parameter values, and connection details
        // in logs; sensitive-data logging must never be enabled.
        builder.EnableSensitiveDataLogging(false);
        builder.EnableDetailedErrors(options.EnableDetailedErrors);

        return builder;
    }
}