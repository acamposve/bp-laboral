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
/// Document and shared-catalog screens (T1-14). Every screen is guarded by the same policy as its
/// API counterpart, mutations carry antiforgery, and all data is tenant-scoped by the services —
/// the views never receive another tenant's rows. Interest links and the glossary moved to the
/// React catalog screen in F6 and their mutations are <c>/api/v1/catalogs/*</c> commands; document
/// upload stays here until an <c>/api/v1</c> multipart command exists.
/// </summary>
[Route("catalogos")]
public sealed class ContentController : Controller
{
    private readonly IServiceProvider services;

    public ContentController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("documentos")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    public async Task<IActionResult> Documents(CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(new DocumentsScreenModel
        {
            Documents = await service.ListAsync(cancellationToken),
        });
    }

    [HttpPost("documentos")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(UploadPolicy.DefaultMaxFileSizeBytes)]
    public async Task<IActionResult> UploadDocument(
        DocumentsScreenModel model,
        CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (model.File is null || model.File.Length == 0)
        {
            this.ModelState.AddModelError(string.Empty, "Seleccione un archivo para subir.");
            model.Documents = await service.ListAsync(cancellationToken);
            return this.View("Documents", model);
        }

        long actorUserId = this.ResolveActorUserId();
        if (actorUserId <= 0)
        {
            return this.Unauthorized();
        }

        await using Stream content = model.File.OpenReadStream();
        DocumentUploadResult result = await service.UploadAsync(
            content,
            model.File.FileName,
            model.File.ContentType,
            actorUserId,
            cancellationToken);
        if (result.Outcome != DocumentOutcome.Success)
        {
            this.ModelState.AddModelError(string.Empty, DocumentMessageFor(result.Outcome));
            model.Documents = await service.ListAsync(cancellationToken);
            return this.View("Documents", model);
        }

        this.TempData["ScreenMessage"] = "Documento subido correctamente.";
        return this.RedirectToAction(nameof(Documents));
    }

    [HttpGet("documentos/{documentId:long}/contenido")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    public async Task<IActionResult> DownloadDocument(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        DocumentDownloadResult result = await service.OpenAsync(documentId, cancellationToken);
        if (result.Outcome != DocumentOutcome.Success || result.Document is null)
        {
            return this.NotFound();
        }

        return this.File(
            result.Document.Content,
            result.Document.ContentType,
            fileDownloadName: result.Document.OriginalName,
            enableRangeProcessing: false);
    }

    [HttpPost("documentos/{documentId:long}/desactivar")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateDocument(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        DocumentOutcome outcome = await service.DeactivateAsync(documentId, cancellationToken);
        this.TempData["ScreenMessage"] = outcome == DocumentOutcome.Success
            ? "Documento desactivado."
            : "No se pudo desactivar el documento.";
        return this.RedirectToAction(nameof(Documents));
    }

    [HttpGet("compartidos")]
    [Authorize(Policy = AuthorizationPolicies.SharedCatalogRead)]
    public async Task<IActionResult> SharedCatalogs(CatalogType? type, CancellationToken cancellationToken)
    {
        ISharedCatalogService? service = this.services.GetService<ISharedCatalogService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(new SharedCatalogScreenModel
        {
            SelectedType = type,
            Items = await service.GetAsync(type, cancellationToken),
        });
    }

    private long ResolveActorUserId()
    {
        string? identifier = this.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return long.TryParse(identifier, out long userId) ? userId : 0;
    }

    private static string DocumentMessageFor(DocumentOutcome outcome)
    {
        return outcome switch
        {
            DocumentOutcome.InvalidName => "El nombre del archivo no es válido.",
            DocumentOutcome.InvalidContentType => "El tipo de archivo no está permitido.",
            DocumentOutcome.EmptyOrTooLarge => "El archivo está vacío o supera el tamaño máximo (10 MB).",
            _ => "No se pudo subir el documento.",
        };
    }
}