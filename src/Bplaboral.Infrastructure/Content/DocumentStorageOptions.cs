using Bplaboral.Application.Content;
using Bplaboral.Domain.Content;

namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// Storage configuration for uploaded documents. The root must be an absolute path outside the
/// web root; it is validated at registration so a misconfigured host fails at startup instead
/// of writing files to an unintended location.
/// </summary>
public sealed class DocumentStorageOptions
{
    public const string SectionName = "Storage";

    public const string RootPathKey = "DocumentsRoot";

    public const string MaxFileSizeKey = "MaxFileSizeBytes";

    /// <summary>Absolute directory where uploaded files are stored, outside the web root.</summary>
    public string RootPath { get; set; } = string.Empty;

    /// <summary>Per-file size limit in bytes. Defaults to the policy value.</summary>
    public long MaxFileSizeBytes { get; set; } = UploadPolicy.DefaultMaxFileSizeBytes;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(this.RootPath);
}