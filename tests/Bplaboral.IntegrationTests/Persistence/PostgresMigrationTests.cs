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
    public async Task Migrations_apply_to_an_empty_database_and_create_the_history_and_canonical_score_tables()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);

        await context.Database.MigrateAsync();

        string[] applied = (await context.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Equal(36, applied.Length);
        Assert.Contains(applied, name => name.Contains("InitialInfrastructureBaseline", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddValuationScoreSnapshots", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddTenantFoundation", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddIdentityTrial", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddCompanyOnboarding", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddCompanyProfileScales", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddDepartmentScope", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddUserAdministration", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddReferenceCatalogAdmin", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddValuationAndBands", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddAnnualBandParameters", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddValuationScaleVersion", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddCompensationResults", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddSlice2Import", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddBenefits", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddSalaryBandAudit", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddLegacyMonthCodeMapping", StringComparison.Ordinal));
        Assert.Contains(applied, name => name.Contains("AddExportAudit", StringComparison.Ordinal));

        IReadOnlyList<string> tables = await database.GetTableNamesAsync();
        Assert.Equal(["__EFMigrationsHistory", "app_users", "benefit_level_assignments", "benefit_level_audits", "benefits", "benefits_import_quarantine_records", "benefits_import_staging_rows", "benefits_legacy_archive", "catalog_items", "companies", "company_matrices", "company_product_services", "company_profile_audits", "company_salary_scale_bands", "company_salary_scales", "company_sectors", "compensation_period_inputs", "departments", "export_audits", "glossary_entries", "imported_valuations", "interest_links", "job_description_items", "job_descriptions", "job_roles", "job_valuations", "legacy_import_batches", "legacy_import_staging_rows", "legacy_import_targets", "legacy_month_codes", "legacy_quarantine_records", "organizational_levels", "payroll_entries", "payroll_import_quarantine_records", "payroll_import_staging_rows", "performance_competencies", "performance_evaluation_revisions", "performance_evaluations", "performance_import_quarantine_records", "performance_import_staging_rows", "performance_objectives", "performance_task_revisions", "performance_tasks", "period_audits", "periods", "salary_band_audits", "salary_band_parameters", "slice2_import_quarantine", "slice2_import_staging_rows", "stored_documents", "tenants", "user_department_access", "user_management_audits", "valuation_score_snapshots"], tables);
    }

    [SkippableFact]
    public async Task Baseline_migration_rolls_back_and_leaves_only_the_history_table_drained()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();

        IMigrator migrator = context.Database.GetService<IMigrator>();
        await migrator.MigrateAsync("0");

        Assert.Empty(await context.Database.GetAppliedMigrationsAsync());
        // EF keeps its journal table behind, emptied: assert the exact table set instead of a
        // vacuous "every table is the journal" check, which would also pass with no tables.
        Assert.Equal(["__EFMigrationsHistory"], await database.GetTableNamesAsync());
    }

    [SkippableFact]
    public async Task Migrations_can_be_reapplied_after_a_rollback()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();
        await context.Database.GetService<IMigrator>().MigrateAsync("0");
        await context.Database.MigrateAsync();

        Assert.Equal(36, (await context.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal(["__EFMigrationsHistory", "app_users", "benefit_level_assignments", "benefit_level_audits", "benefits", "benefits_import_quarantine_records", "benefits_import_staging_rows", "benefits_legacy_archive", "catalog_items", "companies", "company_matrices", "company_product_services", "company_profile_audits", "company_salary_scale_bands", "company_salary_scales", "company_sectors", "compensation_period_inputs", "departments", "export_audits", "glossary_entries", "imported_valuations", "interest_links", "job_description_items", "job_descriptions", "job_roles", "job_valuations", "legacy_import_batches", "legacy_import_staging_rows", "legacy_import_targets", "legacy_month_codes", "legacy_quarantine_records", "organizational_levels", "payroll_entries", "payroll_import_quarantine_records", "payroll_import_staging_rows", "performance_competencies", "performance_evaluation_revisions", "performance_evaluations", "performance_import_quarantine_records", "performance_import_staging_rows", "performance_objectives", "performance_task_revisions", "performance_tasks", "period_audits", "periods", "salary_band_audits", "salary_band_parameters", "slice2_import_quarantine", "slice2_import_staging_rows", "stored_documents", "tenants", "user_department_access", "user_management_audits", "valuation_score_snapshots"], await database.GetTableNamesAsync());
    }

    [SkippableFact]
    public async Task Idempotent_deployment_script_can_be_applied_twice()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        // The plain script fails on a second run (duplicate history row). Deployment must use
        // the idempotent form; this test pins that behaviour.
        string script = context.Database
            .GetService<IMigrator>()
            .GenerateScript(fromMigration: null, toMigration: null, MigrationsSqlGenerationOptions.Idempotent);

        await context.Database.ExecuteSqlRawAsync(script);
        await context.Database.ExecuteSqlRawAsync(script);

        Assert.Equal(36, (await context.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal(["__EFMigrationsHistory", "app_users", "benefit_level_assignments", "benefit_level_audits", "benefits", "benefits_import_quarantine_records", "benefits_import_staging_rows", "benefits_legacy_archive", "catalog_items", "companies", "company_matrices", "company_product_services", "company_profile_audits", "company_salary_scale_bands", "company_salary_scales", "company_sectors", "compensation_period_inputs", "departments", "export_audits", "glossary_entries", "imported_valuations", "interest_links", "job_description_items", "job_descriptions", "job_roles", "job_valuations", "legacy_import_batches", "legacy_import_staging_rows", "legacy_import_targets", "legacy_month_codes", "legacy_quarantine_records", "organizational_levels", "payroll_entries", "payroll_import_quarantine_records", "payroll_import_staging_rows", "performance_competencies", "performance_evaluation_revisions", "performance_evaluations", "performance_import_quarantine_records", "performance_import_staging_rows", "performance_objectives", "performance_task_revisions", "performance_tasks", "period_audits", "periods", "salary_band_audits", "salary_band_parameters", "slice2_import_quarantine", "slice2_import_staging_rows", "stored_documents", "tenants", "user_department_access", "user_management_audits", "valuation_score_snapshots"], await database.GetTableNamesAsync());
    }

    [SkippableFact]
    public async Task No_legacy_table_is_created_by_the_migrations()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();

        IReadOnlyList<string> tables = await database.GetTableNamesAsync();

        Assert.Equal(53, context.Model.GetEntityTypes().Count());
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(ValuationScoreSnapshot));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(Tenant));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(CatalogItem));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(AppUser));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(Company));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(SalaryScale));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(CompanyProfileAudit));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(Department));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(UserDepartmentAccess));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(UserManagementAudit));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(JobValuation));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(SalaryBandAudit));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(LegacyMonthCode));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(SalaryBandParameter));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(CompensationPeriodInput));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(ImportedValuation));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(Slice2ImportStagingRow));
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.ClrType.Name == nameof(BenefitItem));
        Assert.DoesNotContain(tables, name => LegacyTableNames.Contains(name, StringComparer.OrdinalIgnoreCase));

        // The only objects are EF Core's journal, the canonical score table and the Slice 1 tenant foundation.
        Assert.Equal(["__EFMigrationsHistory", "app_users", "benefit_level_assignments", "benefit_level_audits", "benefits", "benefits_import_quarantine_records", "benefits_import_staging_rows", "benefits_legacy_archive", "catalog_items", "companies", "company_matrices", "company_product_services", "company_profile_audits", "company_salary_scale_bands", "company_salary_scales", "company_sectors", "compensation_period_inputs", "departments", "export_audits", "glossary_entries", "imported_valuations", "interest_links", "job_description_items", "job_descriptions", "job_roles", "job_valuations", "legacy_import_batches", "legacy_import_staging_rows", "legacy_import_targets", "legacy_month_codes", "legacy_quarantine_records", "organizational_levels", "payroll_entries", "payroll_import_quarantine_records", "payroll_import_staging_rows", "performance_competencies", "performance_evaluation_revisions", "performance_evaluations", "performance_import_quarantine_records", "performance_import_staging_rows", "performance_objectives", "performance_task_revisions", "performance_tasks", "period_audits", "periods", "salary_band_audits", "salary_band_parameters", "slice2_import_quarantine", "slice2_import_staging_rows", "stored_documents", "tenants", "user_department_access", "user_management_audits", "valuation_score_snapshots"], tables);
    }

    [SkippableFact]
    public async Task Repeated_migration_is_idempotent()
    {
        PostgresTestDatabase.EnsureAvailable();

        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();

        await context.Database.MigrateAsync();
        await context.Database.MigrateAsync();

        Assert.Equal(36, (await context.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal(["__EFMigrationsHistory", "app_users", "benefit_level_assignments", "benefit_level_audits", "benefits", "benefits_import_quarantine_records", "benefits_import_staging_rows", "benefits_legacy_archive", "catalog_items", "companies", "company_matrices", "company_product_services", "company_profile_audits", "company_salary_scale_bands", "company_salary_scales", "company_sectors", "compensation_period_inputs", "departments", "export_audits", "glossary_entries", "imported_valuations", "interest_links", "job_description_items", "job_descriptions", "job_roles", "job_valuations", "legacy_import_batches", "legacy_import_staging_rows", "legacy_import_targets", "legacy_month_codes", "legacy_quarantine_records", "organizational_levels", "payroll_entries", "payroll_import_quarantine_records", "payroll_import_staging_rows", "performance_competencies", "performance_evaluation_revisions", "performance_evaluations", "performance_import_quarantine_records", "performance_import_staging_rows", "performance_objectives", "performance_task_revisions", "performance_tasks", "period_audits", "periods", "salary_band_audits", "salary_band_parameters", "slice2_import_quarantine", "slice2_import_staging_rows", "stored_documents", "tenants", "user_department_access", "user_management_audits", "valuation_score_snapshots"], await database.GetTableNamesAsync());
    }
}