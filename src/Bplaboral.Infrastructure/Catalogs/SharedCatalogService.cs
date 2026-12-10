using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Catalogs;

/// <summary>
/// Read-only shared catalog path. Only rows owned by reference tenant 83 with IsShared=true and
/// IsActive=true are exposed; internal rows of 83/0/1 and customer rows are never visible.
/// </summary>
public sealed class SharedCatalogService : ISharedCatalogService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;

    public SharedCatalogService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
    }

    public async Task<IReadOnlyList<SharedCatalogItemView>> GetAsync(
        CatalogType? catalogType,
        CancellationToken cancellationToken = default)
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated)
        {
            return [];
        }

        if (!current.IsPlatformAdmin && current.Kind != TenantKind.Customer)
        {
            return [];
        }

        var query = this.context.CatalogItems
            .IgnoreQueryFilters()
            .Where(item => item.TenantId == Tenant.SharedCatalogTenantId
                && item.IsShared
                && item.IsActive);

        if (catalogType is not null)
        {
            query = query.Where(item => item.CatalogType == catalogType);
        }

        return await query
            .OrderBy(item => item.CatalogType)
            .ThenBy(item => item.Name)
            .Select(item => new SharedCatalogItemView(item.Id, item.CatalogType, item.Name))
            .ToArrayAsync(cancellationToken);
    }
}