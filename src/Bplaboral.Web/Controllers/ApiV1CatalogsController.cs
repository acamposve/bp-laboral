using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// F5 read-only projections for the catalog and content sections of the SPA: the four shared
/// reference catalogs, stored documents, interest links and the glossary. Writes stay with their
/// existing use cases and mutations; this controller exposes no write surface.
/// </summary>
[ApiController]
[Route("api/v1/catalogs")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1CatalogsController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1CatalogsController(IServiceProvider services)
    {
        this.services = services;
    }

    /// <summary>
    /// The four shared catalogs are controlled read-only reference data for customers (A-003);
    /// the optional <paramref name="type"/> narrows the list to one of them.
    /// </summary>
    [HttpGet("shared")]
    [Authorize(Policy = AuthorizationPolicies.SharedCatalogRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiSharedCatalogItemView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiSharedCatalogItemView>>> Shared(
        [FromQuery] CatalogType? type,
        CancellationToken cancellationToken)
    {
        ISharedCatalogService? service = this.services.GetService<ISharedCatalogService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<SharedCatalogItemView> rows = await service.GetAsync(type, cancellationToken);
        return this.Ok(rows.Select(row => new ApiSharedCatalogItemView(
            row.Id,
            row.CatalogType.ToString(),
            row.Name)).ToArray());
    }

    [HttpGet("documents")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiDocumentView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiDocumentView>>> Documents(CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<DocumentView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(row => new ApiDocumentView(
            row.Id,
            row.OriginalName,
            row.ContentType,
            row.SizeBytes,
            row.UploadedAtUtc,
            row.IsActive)).ToArray());
    }

    [HttpGet("links")]
    [Authorize(Policy = AuthorizationPolicies.LinksRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiInterestLinkView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiInterestLinkView>>> Links(CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<InterestLinkView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(row => new ApiInterestLinkView(
            row.Id,
            row.Title,
            row.Url,
            row.IsActive,
            row.UpdatedAt)).ToArray());
    }

    [HttpGet("glossary")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiGlossaryEntryView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiGlossaryEntryView>>> Glossary(CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<GlossaryEntryView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(row => new ApiGlossaryEntryView(
            row.Id,
            row.Term,
            row.Definition,
            row.IsActive,
            row.UpdatedAt)).ToArray());
    }

    private ObjectResult ServiceUnavailable() =>
        this.StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "Servicio no disponible",
            Detail = "La persistencia no está configurada.",
        });
}