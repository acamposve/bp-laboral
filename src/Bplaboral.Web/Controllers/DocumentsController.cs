using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Content;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Tenant-scoped document upload/download. Uploads are validated (name, type, size, magic
/// bytes), stored outside the web root under a server-generated random name, and downloads
/// resolve the path from the database only. The original client name is never part of a path.
/// </summary>
[ApiController]
[Route("api/documents")]
public sealed class DocumentsController : ControllerBase
{
    private readonly IServiceProvider services;

    public DocumentsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.ListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(UploadPolicy.DefaultMaxFileSizeBytes)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadDocumentRequest request,
        CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (request.File is null || request.File.Length == 0)
        {
            return this.BadRequest(DocumentOutcome.EmptyOrTooLarge.ToString());
        }

        long actorUserId = this.ResolveActorUserId();
        if (actorUserId <= 0)
        {
            return this.Unauthorized();
        }

        await using Stream content = request.File.OpenReadStream();
        DocumentUploadResult result = await service.UploadAsync(
            content,
            request.File.FileName,
            request.File.ContentType,
            actorUserId,
            cancellationToken);
        return result.Outcome == DocumentOutcome.Success
            ? this.Created($"/api/documents/{result.Document!.Id}", result.Document)
            : this.MapFailure(result.Outcome);
    }

    private IActionResult MapFailure(DocumentOutcome outcome)
    {
        return outcome switch
        {
            DocumentOutcome.NotFound => this.NotFound(),
            DocumentOutcome.InvalidName
                or DocumentOutcome.InvalidContentType
                or DocumentOutcome.EmptyOrTooLarge
                or DocumentOutcome.NotCustomerTenant => this.BadRequest(outcome.ToString()),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }

    [HttpGet("{documentId:long}/content")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsRead)]
    public async Task<IActionResult> Download(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        DocumentDownloadResult result = await service.OpenAsync(documentId, cancellationToken);
        if (result.Outcome != DocumentOutcome.Success || result.Document is null)
        {
            return result.Outcome switch
            {
                DocumentOutcome.NotFound or DocumentOutcome.NotCustomerTenant => this.NotFound(),
                _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
            };
        }

        // File() sets Content-Disposition via ContentDispositionHeaderValue (RFC 5987), so
        // non-ASCII original names (ñ, á, é) are encoded correctly instead of failing the
        // response. The manual header write is deliberately avoided.
        return this.File(
            result.Document.Content,
            result.Document.ContentType,
            fileDownloadName: SanitizeDispositionName(result.Document.OriginalName),
            enableRangeProcessing: false);
    }

    [HttpDelete("{documentId:long}")]
    [Authorize(Policy = AuthorizationPolicies.DocumentsUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long documentId, CancellationToken cancellationToken)
    {
        IDocumentService? service = this.services.GetService<IDocumentService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        DocumentOutcome outcome = await service.DeactivateAsync(documentId, cancellationToken);
        return outcome == DocumentOutcome.Success
            ? this.Ok()
            : outcome == DocumentOutcome.NotFound ? this.NotFound() : this.BadRequest(outcome.ToString());
    }

    private static string SanitizeDispositionName(string originalName)
    {
        // The original name is display metadata; strip anything that could break the header.
        return originalName.Replace("\"", string.Empty, StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);
    }

    private long ResolveActorUserId()
    {
        string? identifier = this.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return long.TryParse(identifier, out long userId) ? userId : 0;
    }
}

public sealed record UploadDocumentRequest(IFormFile? File);