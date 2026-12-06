using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// PostgreSQL integration tests for the T0-06a baseline. They run only when a test server is
/// supplied through <see cref="PostgresTestDatabase.EnvironmentVariable"/>; otherwise they are
/// reported as <b>Skipped</b>, never as passed.
/// </summary>
public sealed class PostgresMigrationTests
{
    private static readonly string[] LegacyTableNames =
    [
        "empresas", "usuarios", "permisos", "departamentos", "cargos", "escalas",
        "matriz_nomina", "matriz_jerarquizacion", "matriz_resultados", "matriz_beneficios",
        "beneficios", "matriz_desempeno", "evaluacion_desempeno", "competencias",
    ];

    [SkippableFact]
    public async Task Baseline_migration_applies_to_an_empty_database_and_creates_only_the_history_table()
    {
        Skip.IfNot(PostgresTestDatabase.IsConfigured, PostgresTestDatabase.SkipReason);

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);

        await context.Database.MigrateAsync();

        string[] applied = (await context.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Single(applied);
        Assert.Contains("InitialInfrastructureBaseline", applied[0], StringComparison.Ordinal);

        IReadOnlyList<string> tables = await database.GetTableNamesAsync();
        Assert.Equal(["__EFMigrationsHistory"], tables);
    }

    [SkippableFact]
    public async Task Baseline_migration_rolls_back_without_leaving_business_objects()
    {
        Skip.IfNot(PostgresTestDatabase.IsConfigured, PostgresTestDatabase.SkipReason);

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();

        IMigrator migrator = context.Database.GetService<IMigrator>();
        await migrator.MigrateAsync("0");

        Assert.Empty(await context.Database.GetAppliedMigrationsAsync());
        Assert.All(await database.GetTableNamesAsync(), name => Assert.Equal("__EFMigrationsHistory", name));
    }

    [SkippableFact]
    public async Task No_legacy_or_business_table_is_created_by_the_baseline()
    {
        Skip.IfNot(PostgresTestDatabase.IsConfigured, PostgresTestDatabase.SkipReason);

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();

        IReadOnlyList<string> tables = await database.GetTableNamesAsync();

        Assert.Empty(context.Model.GetEntityTypes());
        Assert.DoesNotContain(tables, name => LegacyTableNames.Contains(name, StringComparer.OrdinalIgnoreCase));

        // The only object the baseline is allowed to create is EF Core's own history table.
        Assert.Equal(["__EFMigrationsHistory"], tables);
    }

    [SkippableFact]
    public async Task Repeated_migration_is_idempotent()
    {
        Skip.IfNot(PostgresTestDatabase.IsConfigured, PostgresTestDatabase.SkipReason);

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();
        await context.Database.MigrateAsync();

        Assert.Single(await context.Database.GetAppliedMigrationsAsync());
        Assert.Equal(["__EFMigrationsHistory"], await database.GetTableNamesAsync());
    }
}