using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Http;

namespace Bplaboral.Web.Models;

/// <summary>Screen model for the glossary page: list plus a create form.</summary>
public sealed class GlossaryScreenModel
{
    public IReadOnlyList<GlossaryEntryView> Entries { get; set; } = [];

    public GlossaryEntryInput NewEntry { get; set; } = new();
}

public sealed class GlossaryEntryInput
{
    [System.ComponentModel.DataAnnotations.Required(
        ErrorMessage = "El término es obligatorio.")]
    [System.ComponentModel.DataAnnotations.StringLength(200,
        MinimumLength = 1,
        ErrorMessage = "El término debe tener entre 1 y 200 caracteres.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "Término")]
    public string Term { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(
        ErrorMessage = "La definición es obligatoria.")]
    [System.ComponentModel.DataAnnotations.StringLength(4000,
        ErrorMessage = "La definición debe tener como máximo 4000 caracteres.")]
    [System.ComponentModel.DataAnnotations.Display(
        Name = "Definición")]
    public string Definition { get; set; } = string.Empty;
}

/// <summary>Screen model for the links of interest page.</summary>
public sealed class LinksScreenModel
{
    public IReadOnlyList<InterestLinkView> Links { get; set; } = [];

    public InterestLinkInput NewLink { get; set; } = new();
}

public sealed class InterestLinkInput
{
    [System.ComponentModel.DataAnnotations.Required(
        ErrorMessage = "El título es obligatorio.")]
    [System.ComponentModel.DataAnnotations.StringLength(200,
        ErrorMessage = "El título debe tener como máximo 200 caracteres.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(
        ErrorMessage = "La URL es obligatoria.")]
    [System.ComponentModel.DataAnnotations.StringLength(2048,
        ErrorMessage = "La URL debe tener como máximo 2048 caracteres.")]
    [System.ComponentModel.DataAnnotations.Display(Name = "URL")]
    public string Url { get; set; } = string.Empty;
}

/// <summary>Screen model for the documents page.</summary>
public sealed class DocumentsScreenModel
{
    public IReadOnlyList<DocumentView> Documents { get; set; } = [];

    [System.ComponentModel.DataAnnotations.Display(Name = "Archivo")]
    public IFormFile? File { get; set; }
}

/// <summary>Screen model for the read-only shared catalogs page.</summary>
public sealed class SharedCatalogScreenModel
{
    public CatalogType? SelectedType { get; set; }

    public IReadOnlyList<SharedCatalogItemView> Items { get; set; } = [];
}