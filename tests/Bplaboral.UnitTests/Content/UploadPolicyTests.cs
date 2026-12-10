using Bplaboral.Application.Content;

namespace Bplaboral.UnitTests.Content;

/// <summary>
/// T1-13 upload policy: path traversal, control characters, size, content type and magic-byte
/// checks. Synthetic inputs only.
/// </summary>
public sealed class UploadPolicyTests
{
    [Theory]
    [InlineData("informe.pdf")]
    [InlineData("documento legal 2026.docx")]
    [InlineData("nombre_largo_ok.csv")]
    public void Valid_names_pass(string name)
    {
        Assert.True(UploadPolicy.TryValidateOriginalName(name, out string validated));
        Assert.Equal(name.Trim(), validated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../escape.pdf")]
    [InlineData("..\\escape.pdf")]
    [InlineData("sub/dir/file.pdf")]
    [InlineData("sub\\dir\\file.pdf")]
    [InlineData("C:\\temp\\file.pdf")]
    [InlineData("C:file.pdf")]
    [InlineData("~/home/file.pdf")]
    [InlineData("file..pdf")]
    [InlineData("file\u0000name.pdf")]
    [InlineData("file\nname.pdf")]
    public void Traversal_and_unsafe_names_are_rejected(string? candidate)
    {
        Assert.False(UploadPolicy.TryValidateOriginalName(candidate, out string validated));
        Assert.Equal(string.Empty, validated);
    }

    [Fact]
    public void Names_over_255_characters_are_rejected()
    {
        string tooLong = new('a', 256);
        Assert.False(UploadPolicy.TryValidateOriginalName(tooLong, out _));
        string exact = new('a', 255);
        Assert.True(UploadPolicy.TryValidateOriginalName(exact, out _));
    }

    [Theory]
    [InlineData("application/pdf", true)]
    [InlineData("APPLICATION/PDF", true)]
    [InlineData("text/plain; charset=utf-8", true)]
    [InlineData("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", true)]
    [InlineData("application/x-msdownload", false)]
    [InlineData("text/html", false)]
    [InlineData("application/x-httpd-php", false)]
    [InlineData("application/x-sh", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Content_type_allowlist_is_closed(string? contentType, bool expected)
    {
        Assert.Equal(expected, UploadPolicy.IsAllowedContentType(contentType));
    }

    [Fact]
    public void Size_limits_are_enforced()
    {
        Assert.False(UploadPolicy.IsAllowedSize(0, UploadPolicy.DefaultMaxFileSizeBytes));
        Assert.False(UploadPolicy.IsAllowedSize(-1, UploadPolicy.DefaultMaxFileSizeBytes));
        Assert.False(UploadPolicy.IsAllowedSize(UploadPolicy.DefaultMaxFileSizeBytes + 1, UploadPolicy.DefaultMaxFileSizeBytes));
        Assert.True(UploadPolicy.IsAllowedSize(1, UploadPolicy.DefaultMaxFileSizeBytes));
        Assert.True(UploadPolicy.IsAllowedSize(UploadPolicy.DefaultMaxFileSizeBytes, UploadPolicy.DefaultMaxFileSizeBytes));
    }

    [Fact]
    public void Magic_bytes_must_match_declared_type()
    {
        Assert.True(UploadPolicy.ContentMatchesDeclaredType("application/pdf", "%PDF-1.7"u8));
        Assert.False(UploadPolicy.ContentMatchesDeclaredType("application/pdf", "<html"u8));
        Assert.True(UploadPolicy.ContentMatchesDeclaredType("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A]));
        Assert.False(UploadPolicy.ContentMatchesDeclaredType("image/png", "GIF8"u8));
        Assert.True(UploadPolicy.ContentMatchesDeclaredType("image/jpeg", [0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.False(UploadPolicy.ContentMatchesDeclaredType("image/jpeg", "MZ"u8));
        // Types without a stable magic number rely on the allowlist alone.
        Assert.True(UploadPolicy.ContentMatchesDeclaredType("text/plain", "hola"u8));
    }
}