using System.Reflection;

using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Model-shape and configuration assertions for the persistence baseline plus the Slice 1
/// tenant foundation. These need no database and use only synthetic model metadata.
/// </summary>
/// <remarks>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because the design-time factory test
/// clears a process-wide environment variable; see that collection for the isolation rationale.
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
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
    public void Context_declares_the_valuation_and_tenant_entity_sets()
    {
        PropertyInfo[] dbSets = typeof(BplaboralDbContext)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType.IsGenericType
                && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .ToArray();

        Assert.Equal(53, dbSets.Length);
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.ValuationScoreSnapshots));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Tenants));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CatalogItems));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.AppUsers));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Companies));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CompanySectors));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CompanyProductServices));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CompanyMatrices));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.SalaryScales));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.SalaryScaleBands));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CompanyProfileAudits));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Departments));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.ExportAudits));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.UserDepartmentAccesses));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.UserManagementAudits));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.JobValuations));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.LegacyMonthCodes));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.SalaryBandParameters));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.CompensationPeriodInputs));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Slice2ImportStagingRows));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Slice2ImportQuarantineRecords));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.ImportedValuations));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.Benefits));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.GlossaryEntries));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.InterestLinks));
        Assert.Contains(dbSets, set => set.Name == nameof(BplaboralDbContext.StoredDocuments));
    }

    [Fact]
    public void Model_contains_the_valuation_and_tenant_entities()
    {
        using BplaboralDbContext context = CreateContext();

        string[] entities = context.Model.GetEntityTypes()
            .Select(entity => entity.ClrType.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            [
                nameof(AppUser),
                nameof(BenefitItem),
                nameof(Bplaboral.Domain.Benefits.BenefitLevelAssignment),
                nameof(Bplaboral.Domain.Benefits.BenefitLevelAudit),
                nameof(Bplaboral.Domain.Benefits.BenefitsImportStagingRow),
                nameof(Bplaboral.Domain.Benefits.BenefitsQuarantineRecord),
                nameof(CatalogItem),
                nameof(Company),
                nameof(CompanyMatrix),
                nameof(CompanyProductService),
                nameof(CompanyProfileAudit),
                nameof(CompanySector),
                nameof(CompensationPeriodInput),
                nameof(Department),
                nameof(Bplaboral.Domain.Exports.ExportAudit),
                nameof(Bplaboral.Domain.Content.GlossaryEntry),
                nameof(ImportedValuation),
                nameof(Bplaboral.Domain.Content.InterestLink),
                nameof(Bplaboral.Domain.Departments.JobDescription),
                nameof(Bplaboral.Domain.Departments.JobDescriptionItem),
                nameof(Bplaboral.Domain.Departments.JobRole),
                nameof(JobValuation),
                nameof(Bplaboral.Domain.Benefits.LegacyBenefitArchiveRow),
                nameof(Bplaboral.Domain.Etl.LegacyImportBatch),
                nameof(Bplaboral.Domain.Etl.LegacyImportStagingRow),
                nameof(Bplaboral.Domain.Etl.LegacyImportTarget),
                nameof(Bplaboral.Domain.Payroll.LegacyMonthCode),
                nameof(Bplaboral.Domain.Etl.LegacyQuarantineRecord),
                nameof(Bplaboral.Domain.Benefits.OrganizationalLevel),
                nameof(Bplaboral.Domain.Payroll.PayrollEntry),
                nameof(Bplaboral.Domain.Payroll.PayrollImportStagingRow),
                nameof(Bplaboral.Domain.Payroll.PayrollQuarantineRecord),
                nameof(Bplaboral.Domain.Performance.PerformanceCompetency),
                nameof(Bplaboral.Domain.Performance.PerformanceEvaluation),
                nameof(Bplaboral.Domain.Performance.PerformanceImportStagingRow),
                nameof(Bplaboral.Domain.Performance.PerformanceObjective),
                nameof(Bplaboral.Domain.Performance.PerformanceQuarantineRecord),
                nameof(Bplaboral.Domain.Performance.PerformanceRevision),
                nameof(Bplaboral.Domain.Performance.PerformanceTask),
                nameof(Bplaboral.Domain.Performance.PerformanceTaskRevision),
                nameof(Bplaboral.Domain.Payroll.Period),
                nameof(Bplaboral.Domain.Payroll.PeriodAudit),
                nameof(SalaryBandAudit),
                nameof(SalaryBandParameter),
                nameof(SalaryScale),
                nameof(SalaryScaleBand),
                nameof(Slice2ImportStagingRow),
                nameof(Slice2QuarantineRecord),
                nameof(Bplaboral.Domain.Content.StoredDocument),
                nameof(Tenant),
                nameof(UserDepartmentAccess),
                nameof(UserManagementAudit),
                nameof(ValuationScoreSnapshot),
            ],
            entities);
    }

    [Fact]
    public void Sensitive_data_logging_is_disabled()
    {
        using BplaboralDbContext context = CreateContext();

        CoreOptionsExtension options = context.GetService<IDbContextOptions>()
            .Extensions
            .OfType<CoreOptionsExtension>()
            .Single();

        Assert.False(options.IsSensitiveDataLoggingEnabled);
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
        // The property must name an assembly that actually contains concrete migrations,
        // otherwise the context would silently look for migrations in the wrong place.
        Assembly migrationsAssembly = Assembly.Load(PersistenceConfiguration.MigrationsAssembly);
        Type[] migrations = migrationsAssembly
            .GetTypes()
            .Where(type => !type.IsAbstract && typeof(Migration).IsAssignableFrom(type))
            .ToArray();

        Assert.Equal(typeof(BplaboralDbContext).Assembly, migrationsAssembly);
        Assert.NotEmpty(migrations);
        Assert.Contains(migrations, migration => migration.Name.Contains("InitialInfrastructureBaseline", StringComparison.Ordinal));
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
    // Parses, but names no host or no database: rejected so traffic cannot default to localhost.
    [InlineData("Username=u", false)]
    [InlineData("Host=127.0.0.1;Port=5432;Username=u", false)]
    public void Connection_string_validation_requires_host_and_database_without_leaking_the_value(
        string candidate,
        bool expected)
    {
        Assert.Equal(expected, PersistenceConfiguration.IsUsableConnectionString(candidate));
    }

    [Fact]
    public void Blank_connection_string_means_the_environment_is_not_configured()
    {
        Assert.False(new DatabaseOptions().IsConfigured);
        Assert.False(new DatabaseOptions { ConnectionString = "  " }.IsConfigured);
        Assert.True(new DatabaseOptions { ConnectionString = ParsableConnectionString }.IsConfigured);
    }

    [Fact]
    public void Missing_postgres_fails_instead_of_skipping_when_the_environment_requires_it()
    {
        // CI sets BPLABORAL_REQUIRE_POSTGRES=1 so a missing or broken service fails the run
        // instead of silently skipping the migration tests (T0-07a).
        string? previousServer = Environment.GetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable);
        string? previousRequire = Environment.GetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable);

        try
        {
            Environment.SetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable, null);
            Environment.SetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable, "1");

            InvalidOperationException failure =
                Assert.Throws<InvalidOperationException>(PostgresTestDatabase.EnsureAvailable);

            Assert.Contains(PostgresTestDatabase.EnvironmentVariable, failure.Message, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable, previousServer);
            Environment.SetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable, previousRequire);
        }
    }

    [Fact]
    public void Missing_postgres_skips_when_the_environment_does_not_require_it()
    {
        string? previousServer = Environment.GetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable);
        string? previousRequire = Environment.GetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable);

        try
        {
            Environment.SetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable, null);
            Environment.SetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable, null);

            // The skip signal is what makes xUnit report Skipped instead of Passed.
            Assert.Throws<SkipException>(PostgresTestDatabase.EnsureAvailable);
        }
        finally
        {
            Environment.SetEnvironmentVariable(PostgresTestDatabase.EnvironmentVariable, previousServer);
            Environment.SetEnvironmentVariable(PostgresTestDatabase.RequireEnvironmentVariable, previousRequire);
        }
    }

    [Fact]
    public void Design_time_placeholder_cannot_reach_a_database()
    {
        // Pins the safety properties of the design-time fallback: an unconfigured
        // `dotnet ef database update` must never reach a real server.
        const string variable = "ConnectionStrings__Default";
        string? previous = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, null);

        try
        {
            var factory = new BplaboralDbContextFactory();
            using BplaboralDbContext context = factory.CreateDbContext([]);

            var builder = new NpgsqlConnectionStringBuilder(context.Database.GetConnectionString());

            Assert.Equal("127.0.0.1", builder.Host);
            Assert.Equal(1, builder.Port);
            Assert.True(builder.Timeout <= 1, $"placeholder timeout must stay <= 1s, was {builder.Timeout}");
            Assert.True(string.IsNullOrEmpty(builder.Password), "the placeholder must not carry a password");
            Assert.Equal(SslMode.Require, builder.SslMode);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
        }
    }
}