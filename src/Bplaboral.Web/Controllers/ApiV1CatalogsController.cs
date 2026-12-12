using System.Globalization;
using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Catalog and content surface of the SPA: the four shared reference catalogs, stored documents,
/// interest links and the glossary. Reads and writes share one projection per resource, so a
/// mutation answers with exactly what the matching <c>GET</c> returns. State-changing actions
/// require <c>X-CSRF-TOKEN</c> and the specific <c>*.Update</c> policy; the tenant is resolved on
/// the server. Document upload stays in the legacy screen: it needs a multipart command that does
/// not exist yet.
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

    // ---------------------------------------------------------------- shared catalogs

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

    // ---------------------------------------------------------------- documents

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

    /// <summary>
    /// T1-13 upload as a JSON-API command. The client name and content type are untrusted
    /// metadata: the closed allowlist, the size limit, the content sniffing and the randomized
    /// stored name are all decided by <c>UploadPolicy</c> and the file store, never here.
    /// </summary>
    [HttpPost("documents")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(UploadPolicy.DefaultMaxFileSizeBytes)]
    [ProducesResponseType(typeof(ApiDocumentView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiDocumentView>> UploadDocument(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null) return this.ServiceUnavailable();
        if (file is null || file.Length == 0)
        {
            return this.DocumentProblem(DocumentOutcome.EmptyOrTooLarge);
        }

        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        await using Stream content = file.OpenReadStream();
        DocumentUploadResult result = await service.UploadAsync(
            content,
            file.FileName,
            file.ContentType,
            actorUserId,
            cancellationToken);
        if (result.Outcome != DocumentOutcome.Success || result.Document is null)
        {
            return this.DocumentProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Document));
    }

    /// <summary>
    /// Streams a stored document. The stored name, the physical path and the SHA-256 digest never
    /// leave the server; the response carries the server-recorded content type and original name.
    /// </summary>
    [HttpGet("documents/{documentId:long}/content")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    public async Task<IActionResult> DownloadDocument(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null) return this.ServiceUnavailable();

        DocumentDownloadResult result = await service.OpenAsync(documentId, cancellationToken);
        if (result.Outcome != DocumentOutcome.Success || result.Document is null)
        {
            return this.DocumentProblem(result.Outcome);
        }

        return this.File(
            result.Document.Content,
            result.Document.ContentType,
            fileDownloadName: result.Document.OriginalName,
            enableRangeProcessing: false);
    }

    /// <summary>
    /// Deactivates a document. The answer is <c>204</c> for the same reason as the link and
    /// glossary deactivations: the document list is active-only.
    /// </summary>
    [HttpPost("documents/{documentId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeactivateDocument(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null) return this.ServiceUnavailable();

        DocumentOutcome outcome = await service.DeactivateAsync(documentId, cancellationToken);
        return outcome == DocumentOutcome.Success ? this.NoContent() : this.DocumentProblem(outcome);
    }

    // ---------------------------------------------------------------- interest links

    [HttpGet("links")]
    [Authorize(Policy = AuthorizationPolicies.LinksRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiInterestLinkView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiInterestLinkView>>> Links(CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<InterestLinkView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(ToView).ToArray());
    }

    [HttpPost("links")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiInterestLinkView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiInterestLinkView>> CreateLink(
        [FromBody] ApiInterestLinkRequest request,
        CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null) return this.ServiceUnavailable();

        InterestLinkResult result = await service.CreateAsync(request.Title, request.Url, cancellationToken);
        if (result.Outcome != InterestLinkOutcome.Success || result.Link is null)
        {
            return this.LinkProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Link));
    }

    [HttpPut("links/{linkId:long}")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiInterestLinkView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiInterestLinkView>> UpdateLink(
        long linkId,
        [FromBody] ApiInterestLinkRequest request,
        CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null) return this.ServiceUnavailable();

        InterestLinkResult result = await service.UpdateAsync(linkId, request.Title, request.Url, cancellationToken);
        if (result.Outcome != InterestLinkOutcome.Success || result.Link is null)
        {
            return this.LinkProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Link));
    }

    /// <summary>
    /// Deactivates a link. The answer is <c>204</c> on purpose: the link list is active-only, so a
    /// deactivated link is no longer a member of the collection the read returns and the matching
    /// <c>GET</c> has nothing to offer for it.
    /// </summary>
    [HttpPost("links/{linkId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeactivateLink(long linkId, CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null) return this.ServiceUnavailable();

        InterestLinkOutcome outcome = await service.DeactivateAsync(linkId, cancellationToken);
        return outcome == InterestLinkOutcome.Success ? this.NoContent() : this.LinkProblem(outcome);
    }

    // ---------------------------------------------------------------- glossary

    [HttpGet("glossary")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiGlossaryEntryView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiGlossaryEntryView>>> Glossary(CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<GlossaryEntryView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(ToView).ToArray());
    }

    [HttpPost("glossary")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiGlossaryEntryView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiGlossaryEntryView>> CreateGlossaryEntry(
        [FromBody] ApiGlossaryEntryRequest request,
        CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null) return this.ServiceUnavailable();

        GlossaryResult result = await service.CreateAsync(request.Term, request.Definition, cancellationToken);
        if (result.Outcome != GlossaryOutcome.Success || result.Entry is null)
        {
            return this.GlossaryProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    [HttpPut("glossary/{entryId:long}")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiGlossaryEntryView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiGlossaryEntryView>> UpdateGlossaryEntry(
        long entryId,
        [FromBody] ApiGlossaryEntryRequest request,
        CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null) return this.ServiceUnavailable();

        GlossaryResult result = await service.UpdateAsync(entryId, request.Term, request.Definition, cancellationToken);
        if (result.Outcome != GlossaryOutcome.Success || result.Entry is null)
        {
            return this.GlossaryProblem(result.Outcome);
        }

        return this.Ok(ToView(result.Entry));
    }

    /// <summary>
    /// Deactivates a glossary entry. The answer is <c>204</c> on purpose: the glossary list is
    /// active-only, so a deactivated term leaves the collection the read returns.
    /// </summary>
    [HttpPost("glossary/{entryId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeactivateGlossaryEntry(long entryId, CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null) return this.ServiceUnavailable();

        GlossaryOutcome outcome = await service.DeactivateAsync(entryId, cancellationToken);
        return outcome == GlossaryOutcome.Success ? this.NoContent() : this.GlossaryProblem(outcome);
    }

    // ---------------------------------------------------------------- projections

    private static ApiInterestLinkView ToView(InterestLinkView link) =>
        new(link.Id, link.Title, link.Url, link.IsActive, link.UpdatedAt);

    private static ApiGlossaryEntryView ToView(GlossaryEntryView entry) =>
        new(entry.Id, entry.Term, entry.Definition, entry.IsActive, entry.UpdatedAt);

    private static ApiDocumentView ToView(DocumentView document) =>
        new(
            document.Id,
            document.OriginalName,
            document.ContentType,
            document.SizeBytes,
            document.UploadedAtUtc,
            document.IsActive);

    // ---------------------------------------------------------------- problems

    private static bool TryGetActorId(ClaimsPrincipal user, out long actorUserId)
    {
        return long.TryParse(
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out actorUserId);
    }

    private ObjectResult ActorProblem() =>
        this.Problem(
            StatusCodes.Status403Forbidden,
            "Actor no válido",
            "La sesión no identifica a un usuario válido para esta operación.",
            "invalid_actor");

    private ObjectResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private ObjectResult LinkProblem(InterestLinkOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                InterestLinkOutcome.NotFound => (StatusCodes.Status404NotFound, "Enlace no encontrado", "El enlace no existe en el tenant activo."),
                InterestLinkOutcome.InvalidTitle => (StatusCodes.Status400BadRequest, "Título no válido", "El título del enlace no es válido."),
                InterestLinkOutcome.InvalidUrl => (StatusCodes.Status400BadRequest, "Dirección no válida", "La dirección debe ser una URL http o https absoluta."),
                InterestLinkOutcome.Duplicate => (StatusCodes.Status409Conflict, "Enlace duplicado", "Ya existe un enlace con ese título o esa dirección."),
                InterestLinkOutcome.NotCustomerTenant => (StatusCodes.Status403Forbidden, "Tenant no válido", "La sección de enlaces no está disponible para este tipo de cuenta."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "link_" + outcome.ToString().ToLowerInvariant());

    private ObjectResult GlossaryProblem(GlossaryOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                GlossaryOutcome.NotFound => (StatusCodes.Status404NotFound, "Término no encontrado", "El término no existe en el tenant activo."),
                GlossaryOutcome.InvalidTerm => (StatusCodes.Status400BadRequest, "Término no válido", "El término no es válido."),
                GlossaryOutcome.InvalidDefinition => (StatusCodes.Status400BadRequest, "Definición no válida", "La definición no es válida."),
                GlossaryOutcome.Duplicate => (StatusCodes.Status409Conflict, "Término duplicado", "Ya existe un término con ese nombre."),
                GlossaryOutcome.NotCustomerTenant => (StatusCodes.Status403Forbidden, "Tenant no válido", "La sección de glosario no está disponible para este tipo de cuenta."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "glossary_" + outcome.ToString().ToLowerInvariant());

    /// <summary>
    /// Document outcomes. The upload policy messages stay server-side; the client receives a
    /// constant explanation it can show with the stable code.
    /// </summary>
    private ObjectResult DocumentProblem(DocumentOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                DocumentOutcome.NotFound => (StatusCodes.Status404NotFound, "Documento no encontrado", "El documento no existe en el tenant activo."),
                DocumentOutcome.NotCustomerTenant => (StatusCodes.Status403Forbidden, "Tenant no válido", "La sección de documentos no está disponible para este tipo de cuenta."),
                DocumentOutcome.InvalidName => (StatusCodes.Status400BadRequest, "Nombre no válido", "El nombre del archivo no es válido."),
                DocumentOutcome.InvalidContentType => (StatusCodes.Status400BadRequest, "Tipo no permitido", "El tipo de archivo no está permitido."),
                DocumentOutcome.EmptyOrTooLarge => (StatusCodes.Status400BadRequest, "Archivo no válido", "El archivo está vacío o supera el tamaño máximo permitido."),
                DocumentOutcome.StorageUnavailable => (StatusCodes.Status503ServiceUnavailable, "Almacenamiento no disponible", "El almacenamiento de documentos no está disponible."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "document_" + outcome.ToString().ToLowerInvariant());

    private ObjectResult ProblemFor((int Status, string Title, string Detail) problem, string code) =>
        this.Problem(problem.Status, problem.Title, problem.Detail, code);

    private ObjectResult Problem(int status, string title, string detail, string code)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
        };
        problem.Extensions["code"] = code;
        return this.StatusCode(status, problem);
    }
}