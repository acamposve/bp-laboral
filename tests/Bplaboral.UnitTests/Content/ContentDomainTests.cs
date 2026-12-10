using Bplaboral.Domain.Content;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.UnitTests.Content;

/// <summary>Domain invariants for glossary entries and interest links (synthetic data only).</summary>
public sealed class ContentDomainTests
{
    private static readonly Tenant Customer = Tenant.CreateCustomer(10, "Cliente sintético");

    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Glossary_entry_normalizes_term_and_trims()
    {
        GlossaryEntry entry = GlossaryEntry.Create(Customer, "  Plazo Fijo  ", " Definición de prueba ");
        Assert.Equal("Plazo Fijo", entry.Term);
        Assert.Equal("plazo fijo", entry.NormalizedTerm);
        Assert.Equal("Definición de prueba", entry.Definition);
        Assert.True(entry.IsActive);
    }

    [Fact]
    public void Glossary_entry_rejects_reference_test_tenants()
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia");
        Assert.Throws<InvalidOperationException>(() => GlossaryEntry.Create(reference, "Término", "Definición"));
    }

    [Fact]
    public void Glossary_entry_update_validates_lengths()
    {
        GlossaryEntry entry = GlossaryEntry.Create(Customer, "Término", "Definición");
        Assert.Throws<ArgumentException>(() => entry.Update(new string('a', 201), "Definición", Now));
        Assert.Throws<ArgumentException>(() => entry.Update("Término", new string('a', 4001), Now));
        entry.Update("Nuevo", "Nueva definición", Now);
        Assert.Equal("nuevo", entry.NormalizedTerm);
    }

    [Fact]
    public void Interest_link_accepts_absolute_http_urls()
    {
        Assert.True(InterestLink.TryNormalizeUrl("https://example.com/ruta?q=1", out string normalized));
        Assert.Equal("https://example.com/ruta?q=1", normalized);
        Assert.True(InterestLink.TryNormalizeUrl("  http://example.com  ", out string trimmed));
        Assert.Equal("http://example.com/", trimmed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/archivo")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/relative/path")]
    [InlineData("https://user:pass@example.com")]
    [InlineData("https://example.com/\u0007")]
    public void Unsafe_urls_are_rejected(string? candidate)
    {
        Assert.False(InterestLink.TryNormalizeUrl(candidate, out _));
    }

    [Fact]
    public void Interest_link_create_rejects_bad_input()
    {
        Assert.Throws<ArgumentException>(() => InterestLink.Create(Customer, "Título", "javascript:alert(1)"));
        Assert.Throws<ArgumentException>(() => InterestLink.Create(Customer, " ", "https://example.com"));
        Assert.Throws<InvalidOperationException>(() => InterestLink.Create(Tenant.CreateReferenceTest(0, "Ref"), "Título", "https://example.com"));
    }

    [Fact]
    public void Stored_document_rejects_malformed_stored_name_and_digest()
    {
        Assert.Throws<ArgumentException>(() => StoredDocument.Create(
            Customer, "informe.pdf", "../escape", "application/pdf", 10,
            new string('a', 64), 1, Now));
        Assert.Throws<ArgumentException>(() => StoredDocument.Create(
            Customer, "informe.pdf", new string('a', 64), "application/pdf", 10, "nothex", 1, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => StoredDocument.Create(
            Customer, "informe.pdf", new string('a', 64), "application/pdf", 0,
            new string('a', 64), 1, Now));
    }

    [Fact]
    public void Stored_document_accepts_valid_metadata()
    {
        string storedName = new('a', 64);
        string digest = new('0', 64);
        StoredDocument document = StoredDocument.Create(
            Customer, "informe.pdf", storedName, "application/pdf", 1024, digest, 7, Now);
        Assert.Equal(storedName, document.StoredName);
        Assert.Equal(digest, document.Sha256);
        Assert.Equal("informe.pdf", document.OriginalName);
        Assert.True(document.IsActive);
    }
}