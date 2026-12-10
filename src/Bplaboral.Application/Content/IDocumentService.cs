namespace Bplaboral.Application.Content;

public sealed record DocumentView(
    long Id,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset UploadedAtUtc,
    bool IsActive);

public enum DocumentOutcome
{
    Success = 0,
    NotCustomerTenant = 1,
    InvalidName = 2,
    InvalidContentType = 3,
    EmptyOrTooLarge = 4,
    NotFound = 5,
    StorageUnavailable = 6,
}

public sealed record DocumentUploadResult(
    DocumentOutcome Outcome,
    DocumentView? Document = null);

public sealed record DocumentDownloadResult(
    DocumentOutcome Outcome,
    StoredDocumentView? Document = null);

/// <summary>Metadata plus an open read stream for a download.</summary>
public sealed record StoredDocumentView(
    long Id,
    string OriginalName,
    string StoredName,
    string ContentType,
    long SizeBytes,
    Stream Content);

public interface IDocumentService
{
    Task<IReadOnlyList<DocumentView>> ListAsync(CancellationToken cancellationToken = default);

    Task<DocumentUploadResult> UploadAsync(
        Stream content,
        string originalName,
        string contentType,
        long actorUserId,
        CancellationToken cancellationToken = default);

    Task<DocumentUploadResult> ReplaceAsync(
        long documentId,
        Stream content,
        string originalName,
        string contentType,
        long actorUserId,
        CancellationToken cancellationToken = default);

    Task<DocumentDownloadResult> OpenAsync(long documentId, CancellationToken cancellationToken = default);

    Task<DocumentOutcome> DeactivateAsync(long documentId, CancellationToken cancellationToken = default);
}