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
/// Slice 1 catalog screens (T1-14). Every screen is guarded by the same policy as its API
/// counterpart, mutations carry antiforgery, and all data is tenant-scoped by the services —
/// the views never receive another tenant's rows.
/// </summary>
[Route("catalogos")]
public sealed class ContentController : Controller
{
    private readonly IServiceProvider services;

    public ContentController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("glosario")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryRead)]
    public async Task<IActionResult> Glossary(CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(new GlossaryScreenModel
        {
            Entries = await service.ListAsync(cancellationToken),
            NewEntry = new GlossaryEntryInput(),
        });
    }

    [HttpPost("glosario")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGlossaryEntry(
        GlossaryScreenModel model,
        CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!this.ModelState.IsValid)
        {
            model.Entries = await service.ListAsync(cancellationToken);
            return this.View("Glossary", model);
        }

        GlossaryResult result = await service.CreateAsync(model.NewEntry.Term, model.NewEntry.Definition, cancellationToken);
        if (result.Outcome != GlossaryOutcome.Success)
        {
            this.ModelState.AddModelError(string.Empty, GlossaryMessageFor(result.Outcome));
            model.Entries = await service.ListAsync(cancellationToken);
            return this.View("Glossary", model);
        }

        this.TempData["ScreenMessage"] = "Término agregado al glosario.";
        return this.RedirectToAction(nameof(Glossary));
    }

    [HttpPost("glosario/{entryId:long}/desactivar")]
    [Authorize(Policy = AuthorizationPolicies.GlossaryUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateGlossaryEntry(long entryId, CancellationToken cancellationToken)
    {
        IGlossaryService? service = this.services.GetService<IGlossaryService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        GlossaryOutcome outcome = await service.DeactivateAsync(entryId, cancellationToken);
        this.TempData["ScreenMessage"] = outcome == GlossaryOutcome.Success
            ? "Término desactivado."
            : "No se pudo desactivar el término.";
        return this.RedirectToAction(nameof(Glossary));
    }

    [HttpGet("enlaces")]
    [Authorize(Policy = AuthorizationPolicies.LinksRead)]
    public async Task<IActionResult> Links(CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(new LinksScreenModel
        {
            Links = await service.ListAsync(cancellationToken),
            NewLink = new InterestLinkInput(),
        });
    }

    [HttpPost("enlaces")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLink(
        LinksScreenModel model,
        CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!this.ModelState.IsValid)
        {
            model.Links = await service.ListAsync(cancellationToken);
            return this.View("Links", model);
        }

        InterestLinkResult result = await service.CreateAsync(model.NewLink.Title, model.NewLink.Url, cancellationToken);
        if (result.Outcome != InterestLinkOutcome.Success)
        {
            this.ModelState.AddModelError(string.Empty, LinkMessageFor(result.Outcome));
            model.Links = await service.ListAsync(cancellationToken);
            return this.View("Links", model);
        }

        this.TempData["ScreenMessage"] = "Enlace agregado.";
        return this.RedirectToAction(nameof(Links));
    }

    [HttpPost("enlaces/{linkId:long}/desactivar")]
    [Authorize(Policy = AuthorizationPolicies.LinksUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateLink(long linkId, CancellationToken cancellationToken)
    {
        IInterestLinkService? service = this.services.GetService<IInterestLinkService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        InterestLinkOutcome outcome = await service.DeactivateAsync(linkId, cancellationToken);
        this.TempData["ScreenMessage"] = outcome == InterestLinkOutcome.Success
            ? "Enlace desactivado."
            : "No se pudo desactivar el enlace.";
        return this.RedirectToAction(nameof(Links));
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

    private static string GlossaryMessageFor(GlossaryOutcome outcome)
    {
        return outcome switch
        {
            GlossaryOutcome.Duplicate => "Ya existe un término con ese nombre.",
            GlossaryOutcome.InvalidTerm => "El término es obligatorio (máximo 200 caracteres).",
            GlossaryOutcome.InvalidDefinition => "La definición es obligatoria (máximo 4000 caracteres).",
            _ => "No se pudo guardar el término.",
        };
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

    private static string LinkMessageFor(InterestLinkOutcome outcome)
    {
        return outcome switch
        {
            InterestLinkOutcome.Duplicate => "Ya existe un enlace con ese título.",
            InterestLinkOutcome.InvalidTitle => "El título es obligatorio (máximo 200 caracteres).",
            InterestLinkOutcome.InvalidUrl => "La URL debe ser absoluta (http o https) y sin credenciales.",
            _ => "No se pudo guardar el enlace.",
        };
    }
}