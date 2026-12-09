using Bplaboral.Application.Companies;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Companies;

/// <summary>
/// Tenant-scoped company profile and salary-scale edits. Scale bands are validated server-side
/// for empty/invalid/overlapping/gapped ranges and each change is appended to the audit trail.
/// </summary>
public sealed class CompanyProfileService : ICompanyProfileService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public CompanyProfileService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<CompanyProfileView?> GetAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, CompanyProfileResult? error) = this.ResolveTenant();
        if (error is not null || tenantId is null)
        {
            return null;
        }

        Company? company = await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId, cancellationToken);
        if (company is null)
        {
            return null;
        }

        string[] sectors = await (
            from link in this.context.CompanySectors.IgnoreQueryFilters()
            join item in this.context.CatalogItems.IgnoreQueryFilters() on link.CatalogItemId equals item.Id
            where link.CompanyId == company.Id
            orderby item.Name
            select item.Name).ToArrayAsync(cancellationToken);
        string[] products = await (
            from link in this.context.CompanyProductServices.IgnoreQueryFilters()
            join item in this.context.CatalogItems.IgnoreQueryFilters() on link.CatalogItemId equals item.Id
            where link.CompanyId == company.Id
            orderby item.Name
            select item.Name).ToArrayAsync(cancellationToken);

        SalaryScale[] scales = await this.context.SalaryScales
            .IgnoreQueryFilters()
            .Where(scale => scale.CompanyId == company.Id)
            .OrderBy(scale => scale.Category)
            .ToArrayAsync(cancellationToken);
        long[] scaleIds = scales.Select(scale => scale.Id).ToArray();
        SalaryScaleBand[] bands = await this.context.SalaryScaleBands
            .IgnoreQueryFilters()
            .Where(band => scaleIds.Contains(band.SalaryScaleId))
            .ToArrayAsync(cancellationToken);

        ScaleSummary[] summaries = scales.Select(scale =>
        {
            SalaryScaleBand[] own = bands.Where(band => band.SalaryScaleId == scale.Id).ToArray();
            return new ScaleSummary(
                scale.Category,
                own.Length,
                own.Length == 0 ? 0 : own.Min(band => band.FromPoints),
                own.Length == 0 ? 0 : own.Max(band => band.ToPoints));
        }).ToArray();

        return new CompanyProfileView(company.Id, company.Name, sectors, products, summaries);
    }

    public async Task<CompanyProfileResult> UpdateNameAsync(
        long userId,
        string name,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, CompanyProfileResult? error) = this.ResolveTenant();
        if (error is not null || tenantId is null)
        {
            return error ?? new CompanyProfileResult(CompanyProfileOutcome.NotAuthenticated);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.InvalidName);
        }

        AppUser? user = await this.LoadActorAsync(userId, tenantId.Value, cancellationToken);
        if (user is null)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.UserNotInTenant);
        }

        Company? company = await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId, cancellationToken);
        if (company is null)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.NotFound);
        }

        string oldName = company.Name;
        string newName = name.Trim();
        if (string.Equals(oldName, newName, StringComparison.Ordinal))
        {
            return new CompanyProfileResult(CompanyProfileOutcome.Success);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        company.UpdateName(newName, now);
        this.context.CompanyProfileAudits.Add(CompanyProfileAudit.Create(
            company.Id,
            user.Id,
            "ProfileNameUpdated",
            oldName,
            newName,
            now));
        await this.context.SaveChangesAsync(cancellationToken);
        return new CompanyProfileResult(CompanyProfileOutcome.Success);
    }

    public async Task<CompanyProfileResult> ReplaceScaleAsync(
        long userId,
        ScaleCategory category,
        IReadOnlyList<SalaryBand> bands,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, CompanyProfileResult? error) = this.ResolveTenant();
        if (error is not null || tenantId is null)
        {
            return error ?? new CompanyProfileResult(CompanyProfileOutcome.NotAuthenticated);
        }

        if (!Enum.IsDefined(category))
        {
            return new CompanyProfileResult(CompanyProfileOutcome.InvalidScale, ScaleValidationError.InvalidRange);
        }

        ScaleValidationError validationError = SalaryScaleValidation.Validate(bands);
        if (validationError != ScaleValidationError.None)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.InvalidScale, validationError);
        }

        AppUser? user = await this.LoadActorAsync(userId, tenantId.Value, cancellationToken);
        if (user is null)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.UserNotInTenant);
        }

        Company? company = await this.context.Companies
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.TenantId == tenantId, cancellationToken);
        if (company is null)
        {
            return new CompanyProfileResult(CompanyProfileOutcome.NotFound);
        }

        var strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                DateTimeOffset now = this.timeProvider.GetUtcNow();
                SalaryScale? scale = await this.context.SalaryScales
                    .IgnoreQueryFilters()
                    .SingleOrDefaultAsync(
                        candidate => candidate.CompanyId == company.Id && candidate.Category == category,
                        cancellationToken);
                if (scale is null)
                {
                    scale = SalaryScale.Create(company.Id, category, now);
                    this.context.SalaryScales.Add(scale);
                    await this.context.SaveChangesAsync(cancellationToken);
                }
                else
                {
                    scale.Touch(now);
                }

                SalaryScaleBand[] existing = await this.context.SalaryScaleBands
                    .IgnoreQueryFilters()
                    .Where(band => band.SalaryScaleId == scale.Id)
                    .ToArrayAsync(cancellationToken);
                string oldSummary = Summarize(existing);
                this.context.SalaryScaleBands.RemoveRange(existing);
                foreach (SalaryBand band in bands.OrderBy(band => band.FromPoints))
                {
                    this.context.SalaryScaleBands.Add(SalaryScaleBand.Create(scale.Id, band));
                }

                this.context.CompanyProfileAudits.Add(CompanyProfileAudit.Create(
                    company.Id,
                    user.Id,
                    $"Scale{category}Updated",
                    oldSummary,
                    Summarize(bands),
                    now));
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new CompanyProfileResult(CompanyProfileOutcome.Success);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new CompanyProfileResult(CompanyProfileOutcome.InvalidScale, ScaleValidationError.InvalidRange);
            }
        });
    }

    private (long? TenantId, CompanyProfileResult? Error) ResolveTenant()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, new CompanyProfileResult(CompanyProfileOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, new CompanyProfileResult(CompanyProfileOutcome.ReferenceTenant));
        }

        return (current.TenantId, null);
    }

    private async Task<AppUser?> LoadActorAsync(long userId, long tenantId, CancellationToken cancellationToken)
    {
        AppUser? user = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        return user is not null && user.TenantId == tenantId && user.Status == UserStatus.Active
            ? user
            : null;
    }

    private static string Summarize(IEnumerable<SalaryScaleBand> bands)
    {
        SalaryScaleBand[] rows = bands.OrderBy(band => band.FromPoints).ToArray();
        return rows.Length == 0
            ? "0 bands"
            : $"{rows.Length} bands {rows[0].FromPoints}-{rows[^1].ToPoints}";
    }

    private static string Summarize(IEnumerable<SalaryBand> bands)
    {
        SalaryBand[] rows = bands.OrderBy(band => band.FromPoints).ToArray();
        return rows.Length == 0
            ? "0 bands"
            : $"{rows.Length} bands {rows[0].FromPoints}-{rows[^1].ToPoints}";
    }
}