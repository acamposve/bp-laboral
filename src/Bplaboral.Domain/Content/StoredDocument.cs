using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Domain.Content;

/// <summary>
/// Metadata of an uploaded document. The file content is stored outside the public web root
/// under a cryptographically random name; the client-supplied original name is kept only as
/// display metadata and is never used to build a file-system path.
/// </summary>
public sealed class StoredDocument
{
    private StoredDocument()
    {
    }

    private StoredDocument(
        long tenantId,
        string originalName,
        string storedName,
        string contentType,
        long sizeBytes,
        string sha256,
        long uploadedByUserId,
        DateTimeOffset uploadedAtUtc)
    {
        this.TenantId = tenantId;
        this.OriginalName = originalName;
        this.StoredName = storedName;
        this.ContentType = contentType;
        this.SizeBytes = sizeBytes;
        this.Sha256 = sha256;
        this.UploadedByUserId = uploadedByUserId;
        this.UploadedAtUtc = uploadedAtUtc;
        this.IsActive = true;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    /// <summary>Display-only original file name. Never used for storage paths.</summary>
    public string OriginalName { get; private set; } = string.Empty;

    /// <summary>Random storage file name generated server-side; never client-controlled.</summary>
    public string StoredName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public string Sha256 { get; private set; } = string.Empty;

    public long UploadedByUserId { get; private set; }

    public DateTimeOffset UploadedAtUtc { get; private set; }

    public bool IsActive { get; private set; }

    public const int MaxOriginalNameLength = 255;

    public static StoredDocument Create(
        Tenant owner,
        string originalName,
        string storedName,
        string contentType,
        long sizeBytes,
        string sha256,
        long uploadedByUserId,
        DateTimeOffset uploadedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.Customer)
        {
            throw new InvalidOperationException("Documents must belong to a customer tenant.");
        }

        if (string.IsNullOrWhiteSpace(originalName))
        {
            throw new ArgumentException("An original file name is required.", nameof(originalName));
        }

        if (string.IsNullOrWhiteSpace(storedName) || storedName.Length != StoredNameLength
            || storedName.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("A stored name must be a 64-character hexadecimal value.", nameof(storedName));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("A content type is required.", nameof(contentType));
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "A document must have content.");
        }

        if (string.IsNullOrWhiteSpace(sha256) || sha256.Length != 64
            || sha256.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("A SHA-256 digest is required.", nameof(sha256));
        }

        return new StoredDocument(
            owner.Id,
            originalName,
            storedName,
            contentType,
            sizeBytes,
            sha256.ToLowerInvariant(),
            uploadedByUserId,
            uploadedAtUtc);
    }

    public void Deactivate()
    {
        this.IsActive = false;
    }

    /// <summary>Length of the random hexadecimal stored name (32 bytes as hex).</summary>
    public const int StoredNameLength = 64;
}