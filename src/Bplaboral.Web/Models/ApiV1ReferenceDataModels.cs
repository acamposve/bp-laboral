namespace Bplaboral.Web.Models;

/// <summary>
/// R-83: reference-data administration of the shared catalogs. The tenant is never part of the
/// contract — the server always targets the approved reference tenant — so a client cannot address
/// another tenant's catalog through this surface.
/// </summary>
public sealed record ApiReferenceCatalogItemView(
    long Id,
    string CatalogType,
    string Name,
    bool IsShared,
    bool IsActive);

public sealed record ApiReferenceCatalogList(IReadOnlyList<ApiReferenceCatalogItemView> Items);

/// <summary>The catalog types the platform administers (enum names the write endpoints accept).</summary>
public sealed record ApiReferenceCatalogTypes(IReadOnlyList<string> Items);

public sealed record ApiReferenceCatalogCreateRequest(string CatalogType, string Name, bool IsShared);

public sealed record ApiReferenceCatalogRenameRequest(string Name);