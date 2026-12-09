using Bplaboral.Domain.Companies;

namespace Bplaboral.Application.Companies;

public sealed record ScaleSummary(ScaleCategory Category, int BandCount, int FromPoints, int ToPoints);

public sealed record CompanyProfileView(
    long CompanyId,
    string Name,
    IReadOnlyList<string> Sectors,
    IReadOnlyList<string> ProductServices,
    IReadOnlyList<ScaleSummary> Scales);

public enum CompanyProfileOutcome
{
    Success = 0,
    NotFound = 1,
    ReferenceTenant = 2,
    InvalidName = 3,
    InvalidScale = 4,
    UserNotInTenant = 5,
    NotAuthenticated = 6,
}

public sealed record CompanyProfileResult(CompanyProfileOutcome Outcome, ScaleValidationError? ScaleError = null);

public interface ICompanyProfileService
{
    Task<CompanyProfileView?> GetAsync(CancellationToken cancellationToken = default);

    Task<CompanyProfileResult> UpdateNameAsync(
        long userId,
        string name,
        CancellationToken cancellationToken = default);

    Task<CompanyProfileResult> ReplaceScaleAsync(
        long userId,
        ScaleCategory category,
        IReadOnlyList<SalaryBand> bands,
        CancellationToken cancellationToken = default);
}