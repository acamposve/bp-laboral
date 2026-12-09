using Bplaboral.Application.Companies;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Companies;

/// <summary>
/// Atomic company onboarding: company, admin link, shared sector/product links and the two
/// default matrix rows commit together. Scale assignment is intentionally not performed here.
/// </summary>
public sealed class CompanyOnboardingService : ICompanyOnboardingService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public CompanyOnboardingService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<CompanyOnboardingOptions> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        CatalogOption[] sectors = await this.LoadOptionsAsync(CatalogType.Sector, cancellationToken);
        CatalogOption[] products = await this.LoadOptionsAsync(CatalogType.ProductService, cancellationToken);
        return new CompanyOnboardingOptions(sectors, products);
    }

    public async Task<CompanyOnboardingResult> OnboardAsync(
        long userId,
        string name,
        long sectorId,
        long productServiceId,
        CancellationToken cancellationToken = default)
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.NotAuthenticated, null);
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.ReferenceTenant, null);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.InvalidName, null);
        }

        long tenantId = current.TenantId.Value;
        AppUser? user = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || user.TenantId != tenantId || user.Status != UserStatus.Active)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.UserNotInTenant, null);
        }

        bool exists = await this.context.Companies
            .IgnoreQueryFilters()
            .AnyAsync(company => company.TenantId == tenantId, cancellationToken);
        if (exists)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.AlreadyExists, null);
        }

        CatalogItem? sector = await this.FindSharedCatalogAsync(sectorId, CatalogType.Sector, cancellationToken);
        if (sector is null)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.InvalidSector, null);
        }

        CatalogItem? product = await this.FindSharedCatalogAsync(productServiceId, CatalogType.ProductService, cancellationToken);
        if (product is null)
        {
            return new CompanyOnboardingResult(CompanyOnboardingOutcome.InvalidProductService, null);
        }

        var strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                DateTimeOffset now = this.timeProvider.GetUtcNow();
                Company company = Company.Create(tenantId, user.Id, name, now);
                this.context.Companies.Add(company);
                await this.context.SaveChangesAsync(cancellationToken);

                this.context.CompanySectors.Add(CompanySector.Create(company.Id, sector.Id));
                this.context.CompanyProductServices.Add(CompanyProductService.Create(company.Id, product.Id));
                this.context.CompanyMatrices.Add(CompanyMatrix.CreateDefault(company.Id, CompanyMatrixType.Results, now));
                this.context.CompanyMatrices.Add(CompanyMatrix.CreateDefault(company.Id, CompanyMatrixType.Hierarchy, now));
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new CompanyOnboardingResult(CompanyOnboardingOutcome.Created, company.Id);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new CompanyOnboardingResult(CompanyOnboardingOutcome.AlreadyExists, null);
            }
        });
    }

    private async Task<CatalogOption[]> LoadOptionsAsync(CatalogType type, CancellationToken cancellationToken)
    {
        return await this.context.CatalogItems
            .IgnoreQueryFilters()
            .Where(item => item.CatalogType == type && item.IsShared && item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CatalogOption(item.Id, item.Name))
            .ToArrayAsync(cancellationToken);
    }

    private async Task<CatalogItem?> FindSharedCatalogAsync(
        long catalogItemId,
        CatalogType type,
        CancellationToken cancellationToken)
    {
        return await this.context.CatalogItems
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                item => item.Id == catalogItemId
                    && item.CatalogType == type
                    && item.IsShared
                    && item.IsActive,
                cancellationToken);
    }
}