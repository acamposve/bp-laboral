using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Application.Catalogs;

public sealed record SharedCatalogItemView(long Id, CatalogType CatalogType, string Name);

public interface ISharedCatalogService
{
    Task<IReadOnlyList<SharedCatalogItemView>> GetAsync(
        CatalogType? catalogType,
        CancellationToken cancellationToken = default);
}