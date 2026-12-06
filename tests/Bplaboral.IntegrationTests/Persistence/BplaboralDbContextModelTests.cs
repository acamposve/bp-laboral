using System.Reflection;

using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Model-shape and configuration assertions for the T0-06a baseline. These need no database:
/// they prove the persistence model contains no business entities and that the provider is
/// configured defensively.
/// </summary>
public sealed class BplaboralDbContextModelTests
{
    private const string ParsableConnectionString =
        "Host=127.0.0.1;Port=5432;Database=bplaboral_model_only;Username=model_only";

    private static BplaboralDbContext CreateContext()
    {
        var options = new DatabaseOptions
        {
            // Parsed, never dialled: building a model or reading the provider name does not connect.
            ConnectionString = ParsableConnectionString,
        };

        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(builder.Options);
    }

    [Fact]
    public void Context_declares_no_business_entity_sets()
    {
        PropertyInfo[] dbSets = typeof(BplaboralDbContext)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType.IsGenericType
                && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .ToArray();

        Assert.Empty(dbSets);
    }

    [Fact]
    public void Model_contains_no_entity_types()
    {
        using BplaboralDbContext context = CreateContext();

        Assert.Empty(context.Model.GetEntityTypes());
    }

    [Fact]
    public void Provider_is_postgresql()
    {
        using BplaboralDbContext context = CreateContext();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }

    [Fact]
    public void Migrations_are_owned_by_the_infrastructure_assembly()
    {
        using BplaboralDbContext context = CreateContext();

        Assert.Equal("Bplaboral.Infrastructure", PersistenceConfiguration.MigrationsAssembly);
        Assert.Equal("Bplaboral.Infrastructure", context.GetType().Assembly.GetName().Name);
    }

    [Fact]
    public void Configuring_postgresql_without_a_connection_string_fails_closed()
    {
        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();

        Assert.Throws<InvalidOperationException>(() => builder.UseBplaboralNpgsql(new DatabaseOptions()));
        Assert.Throws<InvalidOperationException>(
            () => builder.UseBplaboralNpgsql(new DatabaseOptions { ConnectionString = "   " }));
    }

    [Theory]
    [InlineData(ParsableConnectionString, true)]
    [InlineData("Host=127.0.0.1;Database=x;Username=y;Password=", true)]
    [InlineData("this is not a connection string", false)]
    [InlineData("", false)]
    public void Connection_string_parsing_is_validated_without_leaking_the_value(string candidate, bool expected)
    {
        Assert.Equal(expected, PersistenceConfiguration.IsParsableConnectionString(candidate));
    }

    [Fact]
    public void Blank_connection_string_means_the_environment_is_not_configured()
    {
        Assert.False(new DatabaseOptions().IsConfigured);
        Assert.False(new DatabaseOptions { ConnectionString = "  " }.IsConfigured);
        Assert.True(new DatabaseOptions { ConnectionString = ParsableConnectionString }.IsConfigured);
    }
}