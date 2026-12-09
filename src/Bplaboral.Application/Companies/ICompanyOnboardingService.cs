namespace Bplaboral.Application.Companies;

public sealed record CatalogOption(long Id, string Name);

public sealed record CompanyOnboardingOptions(
    IReadOnlyList<CatalogOption> Sectors,
    IReadOnlyList<CatalogOption> ProductServices);

public enum CompanyOnboardingOutcome
{
    Created = 0,
    ReferenceTenant = 1,
    UserNotInTenant = 2,
    AlreadyExists = 3,
    InvalidName = 4,
    InvalidSector = 5,
    InvalidProductService = 6,
    NotAuthenticated = 7,
}

public sealed record CompanyOnboardingResult(CompanyOnboardingOutcome Outcome, long? CompanyId);

public interface ICompanyOnboardingService
{
    Task<CompanyOnboardingOptions> GetOptionsAsync(CancellationToken cancellationToken = default);

    Task<CompanyOnboardingResult> OnboardAsync(
        long userId,
        string name,
        long sectorId,
        long productServiceId,
        CancellationToken cancellationToken = default);
}