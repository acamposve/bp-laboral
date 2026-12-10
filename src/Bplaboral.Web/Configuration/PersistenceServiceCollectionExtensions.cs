using Bplaboral.Application.Etl;
using Bplaboral.Application.Tenancy;
using Bplaboral.Infrastructure.Etl;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.ServiceDefaults;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Bplaboral.Web.Configuration;

/// <summary>
/// Composition-root wiring for the PostgreSQL persistence baseline (T0-06a).
/// </summary>
/// <remarks>
/// <para>
/// Registration is <b>conditional by design</b>: when <c>ConnectionStrings:Default</c> is
/// absent or blank, the context is not registered and the application starts normally without
/// touching a database. That keeps local development, web tests, and environments without a
/// database working, while any code path that needs persistence fails loudly at resolution time
/// instead of silently using a fake provider.
/// </para>
/// <para>
/// Configuring the key but making it unusable (malformed) fails the host at startup, so a bad
/// value is never tolerated. Startup validation of the remaining production prerequisites is
/// owned by <c>T0-11b</c> and is intentionally not implemented here.
/// </para>
/// </remarks>
public static class PersistenceServiceCollectionExtensions
{
    private const string MaxRetryCountKey = "Database:MaxRetryCount";
    private const string EnableDetailedErrorsKey = "Database:EnableDetailedErrors";

    /// <summary>
    /// Binds <see cref="DatabaseOptions"/>, validates it, and registers <see cref="BplaboralDbContext"/>
    /// when PostgreSQL is configured.
    /// </summary>
    public static IServiceCollection AddBplaboralPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<DatabaseOptions>()
            .Configure(options =>
            {
                options.ConnectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName);
                options.MaxRetryCount = configuration.GetValue(
                    MaxRetryCountKey,
                    DatabaseOptions.DefaultMaxRetryCount);
                options.EnableDetailedErrors = configuration.GetValue(EnableDetailedErrorsKey, false);
            })
            .Validate(
                options => options.MaxRetryCount >= 0,
                $"{MaxRetryCountKey} must be zero or greater.")
            .Validate(
                options => !options.IsConfigured
                    || PersistenceConfiguration.IsUsableConnectionString(options.ConnectionString!),
                $"ConnectionStrings:{DatabaseOptions.ConnectionStringName} must be a PostgreSQL connection string that names a host and a database.")
            .ValidateOnStart();

        bool isConfigured = !string.IsNullOrWhiteSpace(
            configuration.GetConnectionString(DatabaseOptions.ConnectionStringName));

        if (!isConfigured)
        {
            return services;
        }

        services.TryAddScoped<ITenantContextAccessor, UnresolvedTenantContextAccessor>();
        services.AddScoped<ValuationScoreSnapshotStore>();
        services.AddScoped<ILegacyImportService, LegacyImportService>();
        services.AddDbContext<BplaboralDbContext>((provider, builder) =>
        {
            DatabaseOptions options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            builder.UseBplaboralNpgsql(options);
        });

        int probeSeconds = Math.Clamp(
            configuration.GetValue(PostgresReadinessOptions.TimeoutKey, PostgresReadinessOptions.DefaultTimeoutSeconds),
            PostgresReadinessOptions.MinTimeoutSeconds,
            PostgresReadinessOptions.MaxTimeoutSeconds);

        services.AddOptions<PostgresReadinessOptions>()
            .Configure(options => options.TimeoutSeconds = probeSeconds);

        // Readiness for the dependency this registration introduced (T0-05b). Registered next to
        // the context so the check cannot exist without the context, or the reverse. The
        // registration timeout is only an outer guard: the probe bounds itself at the socket.
        services.AddHealthChecks()
            .AddCheck<PostgresReadinessCheck>(
                "postgres",
                failureStatus: null,
                tags: [HealthCheckDefaults.Readiness],
                timeout: TimeSpan.FromSeconds(probeSeconds + PostgresReadinessOptions.RegistrationGraceSeconds));

        return services;
    }
}