using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Catalogs;

/// <summary>
/// Platform-admin-only reference catalog administration. Only tenants 83, 0 and 1 are valid
/// targets; shared rows are allowed only on 83, and customer catalogs are never addressable.
/// </summary>
public sealed class ReferenceCatalogAdminService : IReferenceCatalogAdminService
{
    private static readonly long[] ReferenceTenantIds = [0, 1, 83];
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;

    public ReferenceCatalogAdminService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
    }

    public async Task<IReadOnlyList<ReferenceCatalogItemView>> ListAsync(
        long referenceTenantId,
        CatalogType? catalogType,
        CancellationToken cancellationToken = default)
    {
        if (!this.IsAdmin() || !await this.IsReferenceTenantAsync(referenceTenantId, cancellationToken))
        {
            return [];
        }

        var query = this.context.CatalogItems
            .IgnoreQueryFilters()
            .Where(item => item.TenantId == referenceTenantId);
        if (catalogType is not null)
        {
            query = query.Where(item => item.CatalogType == catalogType);
        }

        CatalogItem[] rows = await query
            .OrderBy(item => item.CatalogType)
            .ThenBy(item => item.Name)
            .ToArrayAsync(cancellationToken);
        return rows.Select(ToView).ToArray();
    }

    public async Task<ReferenceCatalogResult> CreateAsync(
        long referenceTenantId,
        CatalogType catalogType,
        string name,
        bool isShared,
        CancellationToken cancellationToken = default)
    {
        if (!this.IsAdmin())
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.NotAdministrator);
        }

        if (!Enum.IsDefined(catalogType))
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.InvalidType);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.InvalidName);
        }

        Tenant? tenant = await this.LoadReferenceTenantAsync(referenceTenantId, cancellationToken);
        if (tenant is null)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.InvalidTenant);
        }

        if (isShared && tenant.Id != Tenant.SharedCatalogTenantId)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.InvalidShared);
        }

        string normalized = name.Trim().ToLowerInvariant();
        bool duplicate = await this.context.CatalogItems
            .IgnoreQueryFilters()
            .AnyAsync(
                item => item.TenantId == referenceTenantId
                    && item.CatalogType == catalogType
                    && item.NormalizedName == normalized,
                cancellationToken);
        if (duplicate)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.Duplicate);
        }

        CatalogItem item = isShared
            ? CatalogItem.CreateSharedItem(tenant, catalogType, name)
            : CatalogItem.CreateReferenceItem(tenant, catalogType, name);
        this.context.CatalogItems.Add(item);
        try
        {
            await this.context.SaveChangesAsync(cancellationToken);
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.Success, ToView(item));
        }
        catch (DbUpdateException)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.Duplicate);
        }
    }

    public async Task<ReferenceCatalogResult> RenameAsync(
        long itemId,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (!this.IsAdmin())
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.NotAdministrator);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.InvalidName);
        }

        CatalogItem? item = await this.LoadReferenceItemAsync(itemId, cancellationToken);
        if (item is null)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.NotFound);
        }

        string normalized = name.Trim().ToLowerInvariant();
        bool duplicate = await this.context.CatalogItems
            .IgnoreQueryFilters()
            .AnyAsync(
                candidate => candidate.Id != item.Id
                    && candidate.TenantId == item.TenantId
                    && candidate.CatalogType == item.CatalogType
                    && candidate.NormalizedName == normalized,
                cancellationToken);
        if (duplicate)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.Duplicate);
        }

        item.Rename(name);
        await this.context.SaveChangesAsync(cancellationToken);
        return new ReferenceCatalogResult(ReferenceCatalogOutcome.Success, ToView(item));
    }

    public Task<ReferenceCatalogResult> DeactivateAsync(long itemId, CancellationToken cancellationToken = default)
    {
        return this.SetActiveAsync(itemId, active: false, cancellationToken);
    }

    public Task<ReferenceCatalogResult> ActivateAsync(long itemId, CancellationToken cancellationToken = default)
    {
        return this.SetActiveAsync(itemId, active: true, cancellationToken);
    }

    private async Task<ReferenceCatalogResult> SetActiveAsync(
        long itemId,
        bool active,
        CancellationToken cancellationToken)
    {
        if (!this.IsAdmin())
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.NotAdministrator);
        }

        CatalogItem? item = await this.LoadReferenceItemAsync(itemId, cancellationToken);
        if (item is null)
        {
            return new ReferenceCatalogResult(ReferenceCatalogOutcome.NotFound);
        }

        if (active)
        {
            item.Activate();
        }
        else
        {
            item.Deactivate();
        }

        await this.context.SaveChangesAsync(cancellationToken);
        return new ReferenceCatalogResult(ReferenceCatalogOutcome.Success, ToView(item));
    }

    private bool IsAdmin()
    {
        return this.tenantContextAccessor.Current.IsAuthenticated
            && this.tenantContextAccessor.Current.IsPlatformAdmin;
    }

    private async Task<bool> IsReferenceTenantAsync(long tenantId, CancellationToken cancellationToken)
    {
        return await this.LoadReferenceTenantAsync(tenantId, cancellationToken) is not null;
    }

    private async Task<Tenant?> LoadReferenceTenantAsync(long tenantId, CancellationToken cancellationToken)
    {
        if (!ReferenceTenantIds.Contains(tenantId))
        {
            return null;
        }

        Tenant? tenant = await this.context.Tenants
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken);
        return tenant is { Kind: TenantKind.ReferenceTest } ? tenant : null;
    }

    private async Task<CatalogItem?> LoadReferenceItemAsync(long itemId, CancellationToken cancellationToken)
    {
        CatalogItem? item = await this.context.CatalogItems
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == itemId, cancellationToken);
        return item is not null && ReferenceTenantIds.Contains(item.TenantId) ? item : null;
    }

    private static ReferenceCatalogItemView ToView(CatalogItem item)
    {
        return new ReferenceCatalogItemView(
            item.Id,
            item.TenantId,
            item.CatalogType,
            item.Name,
            item.IsShared,
            item.IsActive);
    }
}