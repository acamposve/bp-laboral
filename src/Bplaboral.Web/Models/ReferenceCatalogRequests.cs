using System.ComponentModel.DataAnnotations;

using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Web.Models;

public sealed class CreateReferenceCatalogItemRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public CatalogType CatalogType { get; set; } = CatalogType.Sector;

    public bool IsShared { get; set; }
}

public sealed class RenameReferenceCatalogItemRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
}