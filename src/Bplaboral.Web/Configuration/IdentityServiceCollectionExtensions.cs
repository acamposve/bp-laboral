using Bplaboral.Application.Companies;
using Bplaboral.Application.Content;
using Bplaboral.Application.Identity;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Catalogs;
using Bplaboral.Infrastructure.Companies;
using Bplaboral.Infrastructure.Content;
using Bplaboral.Infrastructure.Departments;
using Bplaboral.Infrastructure.Etl;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Jobs;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Users;
using Bplaboral.Infrastructure.Valuation;

namespace Bplaboral.Web.Configuration;

/// <summary>
/// Registers the identity services only when PostgreSQL persistence is configured; pages that
/// render the login/registration forms remain reachable without a database.
/// </summary>
public static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddBplaboralIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Default")))
        {
            return services;
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ILegacyCredentialPolicy, ResetOnlyLegacyCredentialPolicy>();
        services.AddScoped<ITenantIdGenerator, PostgresTenantIdGenerator>();
        services.AddScoped<IUserAuthenticationService, AuthenticationService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IAccountProfileService, AccountProfileService>();
        services.AddScoped<ICompanyOnboardingService, CompanyOnboardingService>();
        services.AddScoped<ICompanyProfileService, CompanyProfileService>();
        services.AddScoped<Bplaboral.Application.Departments.IDepartmentScopeService, DepartmentScopeService>();
        services.AddScoped<Bplaboral.Application.Departments.IDepartmentAdminService, DepartmentAdminService>();
        services.AddScoped<Bplaboral.Application.Jobs.IJobAdminService, JobAdminService>();
        services.AddScoped<Bplaboral.Application.Jobs.IJobDescriptionService, JobDescriptionService>();
        services.AddScoped<Bplaboral.Application.Jobs.IJobHierarchyService, JobHierarchyService>();
        services.AddScoped<Bplaboral.Application.Departments.IOrganizationChartService, OrganizationChartService>();
        services.AddScoped<Bplaboral.Application.Payroll.IPeriodService, PeriodService>();
        services.AddScoped<Bplaboral.Application.Payroll.IPayrollService, PayrollService>();
        services.AddScoped<Bplaboral.Application.Users.IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<Bplaboral.Application.Catalogs.ISharedCatalogService, SharedCatalogService>();
        services.AddScoped<Bplaboral.Application.Catalogs.IReferenceCatalogAdminService, ReferenceCatalogAdminService>();
        services.AddScoped<Bplaboral.Application.Valuation.IValuationDetailService, ValuationDetailService>();
        services.AddScoped<Bplaboral.Application.Valuation.ISalaryBandService, SalaryBandService>();
        services.AddScoped<Bplaboral.Application.Payroll.ICompensationResultService, CompensationResultService>();
        services.AddScoped<Bplaboral.Application.Payroll.IIndicatorService, IndicatorService>();
        services.AddScoped<Bplaboral.Application.Payroll.IQuartileService, QuartileService>();
        services.AddScoped<Bplaboral.Application.Exports.IExportService, Bplaboral.Infrastructure.Exports.ExportService>();
        services.AddScoped<Bplaboral.Application.Etl.ISlice2ImportService, Slice2ImportService>();
        services.AddScoped<Bplaboral.Application.Benefits.IBenefitService, BenefitService>();
        services.AddScoped<Bplaboral.Application.Benefits.IBenefitLevelService, BenefitLevelService>();
        services.AddScoped<Bplaboral.Application.Benefits.IBenefitsImportService, BenefitsImportService>();
        services.AddScoped<Bplaboral.Application.Performance.IPerformanceEvaluationService, Bplaboral.Infrastructure.Performance.PerformanceEvaluationService>();
        services.AddScoped<Bplaboral.Application.Performance.IPerformanceImportService, Bplaboral.Infrastructure.Performance.PerformanceImportService>();
        services.AddScoped<Bplaboral.Application.Payroll.IPayrollImportService, Bplaboral.Infrastructure.Payroll.PayrollImportService>();
        services.AddBplaboralContent(configuration);
        return services;
    }

    /// <summary>
    /// T1-13 content services: glossary, links of interest and hardened document storage.
    /// Document storage is registered only when an absolute <c>Storage:DocumentsRoot</c> is
    /// configured; otherwise the document endpoints fail closed (503) instead of writing files
    /// to an unintended location. A configured but relative root fails the host at startup.
    /// </summary>
    private static IServiceCollection AddBplaboralContent(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IGlossaryService, GlossaryService>();
        services.AddScoped<IInterestLinkService, InterestLinkService>();

        string? rootPath = configuration.GetValue<string>($"{DocumentStorageOptions.SectionName}:{DocumentStorageOptions.RootPathKey}");
        long maxFileSizeBytes = configuration.GetValue(
            $"{DocumentStorageOptions.SectionName}:{DocumentStorageOptions.MaxFileSizeKey}",
            UploadPolicy.DefaultMaxFileSizeBytes);
        if (maxFileSizeBytes is <= 0 or > UploadPolicy.DefaultMaxFileSizeBytes)
        {
            throw new InvalidOperationException(
                $"{DocumentStorageOptions.SectionName}:{DocumentStorageOptions.MaxFileSizeKey} must be between 1 and {UploadPolicy.DefaultMaxFileSizeBytes}.");
        }

        if (string.IsNullOrWhiteSpace(rootPath))
        {
            // No storage root: the document services stay unregistered so the controllers fail
            // closed with 503 instead of writing files to an unintended location.
            return services;
        }

        if (!Path.IsPathRooted(rootPath))
        {
            throw new InvalidOperationException(
                $"{DocumentStorageOptions.SectionName}:{DocumentStorageOptions.RootPathKey} must be an absolute path outside the web root.");
        }

        services.AddOptions<DocumentStorageOptions>()
            .Configure(options =>
            {
                options.RootPath = rootPath;
                options.MaxFileSizeBytes = maxFileSizeBytes;
            })
            .ValidateOnStart();

        services.AddSingleton<IDocumentFileStore>(serviceProvider =>
        {
            DocumentStorageOptions options = serviceProvider.GetRequiredService<
                Microsoft.Extensions.Options.IOptions<DocumentStorageOptions>>().Value;
            return new FileSystemDocumentStore(options.RootPath);
        });
        services.AddScoped<IDocumentService>(serviceProvider =>
        {
            DocumentStorageOptions options = serviceProvider.GetRequiredService<
                Microsoft.Extensions.Options.IOptions<DocumentStorageOptions>>().Value;
            return new DocumentService(
                serviceProvider.GetRequiredService<Bplaboral.Infrastructure.Persistence.BplaboralDbContext>(),
                serviceProvider.GetRequiredService<Bplaboral.Application.Tenancy.ITenantContextAccessor>(),
                serviceProvider.GetRequiredService<IDocumentFileStore>(),
                serviceProvider.GetRequiredService<TimeProvider>(),
                options.MaxFileSizeBytes);
        });
        return services;
    }
}