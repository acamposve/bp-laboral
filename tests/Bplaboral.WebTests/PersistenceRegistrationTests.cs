using System.Net;

using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Web.Configuration;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Bplaboral.WebTests;

/// <summary>
/// Composition-root tests for the PostgreSQL persistence baseline (T0-06a).
/// None of these tests opens a connection: they assert registration, provider choice, and the
/// fail-safe behaviour when PostgreSQL is not enabled.
/// </summary>
/// <remarks>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because one test clears a
/// process-wide environment variable; see that collection for the isolation rationale.
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class PersistenceRegistrationTests
{
    private const string ParsableConnectionString =
        "Host=127.0.0.1;Port=5432;Database=bplaboral_webtests;Username=webtests";

    [Fact]
    public async Task Web_starts_and_answers_alive_without_a_connection_string()
    {
        // Determinism: an ambient ConnectionStrings__Default on the developer machine or CI
        // runner must not decide the outcome of this test. The composition root reads the
        // process environment, so the variable is cleared for the duration and restored after.
        const string ambientVariable = "ConnectionStrings__Default";
        string? previous = Environment.GetEnvironmentVariable(ambientVariable);
        Environment.SetEnvironmentVariable(ambientVariable, null);

        try
        {
            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.GetAsync("/alive");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Null(factory.Services.GetService<BplaboralDbContext>());
            Assert.False(factory.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value.IsConfigured);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ambientVariable, previous);
        }
    }

    [Fact]
    public void Unconfigured_persistence_registers_no_context()
    {
        ServiceProvider provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "   ",
        });

        using (provider)
        {
            Assert.Null(provider.GetService<BplaboralDbContext>());
            Assert.False(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.IsConfigured);
        }
    }

    [Fact]
    public void Configured_persistence_registers_a_postgresql_context()
    {
        ServiceProvider provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ParsableConnectionString,
        });

        using (provider)
        {
            using IServiceScope scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<BplaboralDbContext>();

            Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
            Assert.True(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.IsConfigured);
        }
    }

    [Fact]
    public void Invalid_connection_string_fails_validation_without_echoing_the_value()
    {
        const string invalid = "this-is-not-a-connection-string";
        ServiceProvider provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = invalid,
        });

        using (provider)
        {
            IOptions<DatabaseOptions> options = provider.GetRequiredService<IOptions<DatabaseOptions>>();
            OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => options.Value);

            Assert.DoesNotContain(invalid, exception.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Detailed_errors_and_retry_count_are_configurable_with_safe_defaults()
    {
        ServiceProvider provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ParsableConnectionString,
        });

        using (provider)
        {
            DatabaseOptions options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            Assert.False(options.EnableDetailedErrors);
            Assert.Equal(DatabaseOptions.DefaultMaxRetryCount, options.MaxRetryCount);
        }
    }

    private static ServiceProvider BuildProvider(IDictionary<string, string?> settings)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddBplaboralPersistence(configuration);

        return services.BuildServiceProvider();
    }
}