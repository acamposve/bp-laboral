namespace Bplaboral.Application.Content;

/// <summary>
/// Pure upload-validation policy (T1-13). It never touches the file system, HTTP, or EF Core:
/// the caller supplies the client-declared name, content type and size, and the policy decides
/// whether the upload may proceed. The original name is display metadata only — it is never
/// used to build a storage path, and anything that could influence path resolution
/// (separators, traversal segments, control characters, drive letters) is rejected.
/// </summary>
public static class UploadPolicy
{
    /// <summary>Default per-file size limit: 10 MiB.</summary>
    public const long DefaultMaxFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>Maximum accepted original file name length.</summary>
    public const int MaxOriginalNameLength = 255;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47];

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    /// <summary>Content types accepted for upload. The list is closed; unknown types are denied.</summary>
    public static readonly IReadOnlySet<string> AllowedContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "text/plain",
        "text/csv",
        "image/png",
        "image/jpeg",
        "application/msword",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    /// <summary>
    /// Validates a client-supplied original file name. Returns the trimmed name when valid.
    /// Rejects empty names, names over 255 characters, control characters, path separators,
    /// traversal segments, drive-qualified and UNC paths.
    /// </summary>
    public static bool TryValidateOriginalName(string? candidate, out string validated)
    {
        validated = string.Empty;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        string trimmed = candidate.Trim();
        if (trimmed.Length is 0 or > MaxOriginalNameLength)
        {
            return false;
        }

        if (trimmed.Any(char.IsControl))
        {
            return false;
        }

        if (trimmed.Contains('/') || trimmed.Contains('\\'))
        {
            return false;
        }

        if (trimmed.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        if (trimmed.Contains(':'))
        {
            return false;
        }

        if (trimmed.StartsWith('~'))
        {
            return false;
        }

        validated = trimmed;
        return true;
    }

    /// <summary>True when the declared content type is on the closed allowlist.</summary>
    public static bool IsAllowedContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        // Strip an optional client-supplied boundary/charset parameter.
        string mediaType = contentType.Split(';', 2)[0].Trim();
        return AllowedContentTypes.Contains(mediaType);
    }

    /// <summary>True when the declared size is within the configured limit.</summary>
    public static bool IsAllowedSize(long sizeBytes, long maxFileSizeBytes)
    {
        return sizeBytes > 0 && sizeBytes <= maxFileSizeBytes;
    }

    /// <summary>
    /// Light content sniffing: verifies the leading bytes of the stream match the declared
    /// type for the formats with well-known magic numbers. Types without a stable magic
    /// number pass this check and rely on the allowlist alone.
    /// </summary>
    public static bool ContentMatchesDeclaredType(string contentType, ReadOnlySpan<byte> leadingBytes)
    {
        string mediaType = contentType.Split(';', 2)[0].Trim().ToLowerInvariant();
        return mediaType switch
        {
            "application/pdf" => leadingBytes.StartsWith("%PDF-"u8),
            "image/png" => leadingBytes.StartsWith(PngSignature),
            "image/jpeg" => leadingBytes.StartsWith(JpegSignature),
            _ => true,
        };
    }
}