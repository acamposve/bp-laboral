using Bplaboral.Application.Companies;
using Bplaboral.Application.Identity;
using Bplaboral.Infrastructure.Catalogs;
using Bplaboral.Infrastructure.Companies;
using Bplaboral.Infrastructure.Departments;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Users;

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
        services.AddScoped<ICompanyOnboardingService, CompanyOnboardingService>();
        services.AddScoped<ICompanyProfileService, CompanyProfileService>();
        services.AddScoped<Bplaboral.Application.Departments.IDepartmentScopeService, DepartmentScopeService>();
        services.AddScoped<Bplaboral.Application.Users.IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<Bplaboral.Application.Catalogs.ISharedCatalogService, SharedCatalogService>();
        services.AddScoped<Bplaboral.Application.Catalogs.IReferenceCatalogAdminService, ReferenceCatalogAdminService>();
        return services;
    }
}