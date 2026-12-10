namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// File-system abstraction for document content. Implementations store content under a
/// server-generated random name and never accept a client-controlled path.
/// </summary>
public interface IDocumentFileStore
{
    /// <summary>Persists the stream and returns the random stored name plus the SHA-256 digest.</summary>
    Task<(string StoredName, string Sha256)> WriteAsync(Stream content, CancellationToken cancellationToken = default);

    /// <summary>Opens the stored file for reading. The name must come from the database only.</summary>
    Task<Stream> OpenReadAsync(string storedName, CancellationToken cancellationToken = default);

    /// <summary>Deletes the stored file. Missing files are ignored (idempotent).</summary>
    Task DeleteAsync(string storedName, CancellationToken cancellationToken = default);
}