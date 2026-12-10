using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Application.Catalogs;

public sealed record ReferenceCatalogItemView(
    long Id,
    long TenantId,
    CatalogType CatalogType,
    string Name,
    bool IsShared,
    bool IsActive);

public enum ReferenceCatalogOutcome
{
    Success = 0,
    NotAdministrator = 1,
    InvalidTenant = 2,
    InvalidType = 3,
    InvalidName = 4,
    InvalidShared = 5,
    Duplicate = 6,
    NotFound = 7,
}

public sealed record ReferenceCatalogResult(
    ReferenceCatalogOutcome Outcome,
    ReferenceCatalogItemView? Item = null);

public interface IReferenceCatalogAdminService
{
    Task<IReadOnlyList<ReferenceCatalogItemView>> ListAsync(
        long referenceTenantId,
        CatalogType? catalogType,
        CancellationToken cancellationToken = default);

    Task<ReferenceCatalogResult> CreateAsync(
        long referenceTenantId,
        CatalogType catalogType,
        string name,
        bool isShared,
        CancellationToken cancellationToken = default);

    Task<ReferenceCatalogResult> RenameAsync(
        long itemId,
        string name,
        CancellationToken cancellationToken = default);

    Task<ReferenceCatalogResult> DeactivateAsync(
        long itemId,
        CancellationToken cancellationToken = default);

    Task<ReferenceCatalogResult> ActivateAsync(
        long itemId,
        CancellationToken cancellationToken = default);
}