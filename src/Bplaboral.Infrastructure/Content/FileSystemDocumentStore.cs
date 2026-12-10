using System.Security.Cryptography;

using Bplaboral.Domain.Content;

namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// File-system document store. Files are written under the configured root with a
/// cryptographically random 64-character hexadecimal name; the client never influences the
/// path. The stored name is validated against the expected shape before any path is built, so
/// even a corrupted database row cannot produce traversal.
/// </summary>
public sealed class FileSystemDocumentStore : IDocumentFileStore
{
    private readonly string rootPath;

    public FileSystemDocumentStore(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("A document storage root path is required.", nameof(rootPath));
        }

        this.rootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(this.rootPath);
    }

    public async Task<(string StoredName, string Sha256)> WriteAsync(Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        byte[] random = RandomNumberGenerator.GetBytes(32);
        string storedName = Convert.ToHexString(random).ToLowerInvariant();
        string path = this.ResolvePath(storedName);

        FileStream target = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using HashAlgorithm digest = SHA256.Create();
            await using (CryptoStream hashing = new(target, digest, CryptoStreamMode.Write, leaveOpen: true))
            {
                await content.CopyToAsync(hashing, cancellationToken);
                await hashing.FlushFinalBlockAsync(cancellationToken);
            }

            byte[] hash = digest.Hash ?? throw new InvalidOperationException("The document digest could not be computed.");
            return (storedName, Convert.ToHexString(hash).ToLowerInvariant());
        }
        finally
        {
            await target.DisposeAsync();
        }
    }

    public Task<Stream> OpenReadAsync(string storedName, CancellationToken cancellationToken = default)
    {
        string path = this.ResolvePath(storedName);
        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<Stream>(stream);
    }

    public Task DeleteAsync(string storedName, CancellationToken cancellationToken = default)
    {
        string path = this.ResolvePath(storedName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string storedName)
    {
        if (string.IsNullOrWhiteSpace(storedName) || storedName.Length != StoredDocument.StoredNameLength
            || storedName.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new InvalidOperationException("A stored document name has an unexpected format.");
        }

        string path = Path.Combine(this.rootPath, storedName);
        if (!Path.GetFullPath(path).StartsWith(this.rootPath, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("A stored document path escaped the storage root.");
        }

        return path;
    }
}