using Bplaboral.Application.Content;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// Tenant-scoped links of interest. URLs are normalized and validated by the domain; the
/// service adds tenant isolation and duplicate-title rejection.
/// </summary>
public sealed class InterestLinkService : IInterestLinkService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public InterestLinkService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<InterestLinkView>> ListAsync(CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return [];
        }

        InterestLink[] rows = await this.context.InterestLinks
            .IgnoreQueryFilters()
            .Where(link => link.TenantId == tenant.TenantId!.Value && link.IsActive)
            .OrderBy(link => link.Title)
            .ToArrayAsync(cancellationToken);
        return rows.Select(ToView).ToArray();
    }

    public async Task<InterestLinkResult> CreateAsync(string title, string url, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new InterestLinkResult(InterestLinkOutcome.NotCustomerTenant);
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > InterestLink.MaxTitleLength)
        {
            return new InterestLinkResult(InterestLinkOutcome.InvalidTitle);
        }

        if (!InterestLink.TryNormalizeUrl(url, out string normalizedUrl))
        {
            return new InterestLinkResult(InterestLinkOutcome.InvalidUrl);
        }

        string normalized = title.Trim().ToLowerInvariant();
        bool duplicate = await this.context.InterestLinks
            .IgnoreQueryFilters()
            .AnyAsync(
            link => link.TenantId == tenant.TenantId!.Value && link.NormalizedTitle == normalized,
            cancellationToken);
        if (duplicate)
        {
            return new InterestLinkResult(InterestLinkOutcome.Duplicate);
        }

        Tenant owner = Tenant.CreateCustomer(tenant.TenantId!.Value, "owner");
        InterestLink link = InterestLink.Create(owner, title, normalizedUrl, this.timeProvider.GetUtcNow());
        this.context.InterestLinks.Add(link);
        try
        {
            await this.context.SaveChangesAsync(cancellationToken);
            return new InterestLinkResult(InterestLinkOutcome.Success, ToView(link));
        }
        catch (DbUpdateException)
        {
            return new InterestLinkResult(InterestLinkOutcome.Duplicate);
        }
    }

    public async Task<InterestLinkResult> UpdateAsync(long linkId, string title, string url, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new InterestLinkResult(InterestLinkOutcome.NotCustomerTenant);
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > InterestLink.MaxTitleLength)
        {
            return new InterestLinkResult(InterestLinkOutcome.InvalidTitle);
        }

        if (!InterestLink.TryNormalizeUrl(url, out string normalizedUrl))
        {
            return new InterestLinkResult(InterestLinkOutcome.InvalidUrl);
        }

        InterestLink? link = await this.context.InterestLinks
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == linkId && candidate.TenantId == tenant.TenantId!.Value, cancellationToken);
        if (link is null)
        {
            return new InterestLinkResult(InterestLinkOutcome.NotFound);
        }

        string normalized = title.Trim().ToLowerInvariant();
        bool duplicate = await this.context.InterestLinks
            .IgnoreQueryFilters()
            .AnyAsync(
            candidate => candidate.TenantId == tenant.TenantId!.Value
                && candidate.Id != linkId
                && candidate.NormalizedTitle == normalized,
            cancellationToken);
        if (duplicate)
        {
            return new InterestLinkResult(InterestLinkOutcome.Duplicate);
        }

        link.Update(title, normalizedUrl, this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return new InterestLinkResult(InterestLinkOutcome.Success, ToView(link));
    }

    public async Task<InterestLinkOutcome> DeactivateAsync(long linkId, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return InterestLinkOutcome.NotCustomerTenant;
        }

        InterestLink? link = await this.context.InterestLinks
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == linkId && candidate.TenantId == tenant.TenantId!.Value, cancellationToken);
        if (link is null)
        {
            return InterestLinkOutcome.NotFound;
        }

        link.Deactivate(this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return InterestLinkOutcome.Success;
    }

    private bool IsCustomer(ITenantContext tenant)
    {
        return tenant.IsAuthenticated
            && tenant.Kind == TenantKind.Customer
            && tenant.TenantId is > 0;
    }

    private static InterestLinkView ToView(InterestLink link)
    {
        return new InterestLinkView(link.Id, link.Title, link.Url, link.IsActive, link.UpdatedAt);
    }
}