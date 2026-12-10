using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Domain.Content;

/// <summary>
/// A glossary term owned by exactly one customer tenant. Reference/test tenants never own
/// customer-visible glossary rows, so no shared glossary exists.
/// </summary>
public sealed class GlossaryEntry
{
    private GlossaryEntry()
    {
    }

    private GlossaryEntry(
        long tenantId,
        string term,
        string definition,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Term = term;
        this.NormalizedTerm = term.ToLowerInvariant();
        this.Definition = definition;
        this.IsActive = true;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Term { get; private set; } = string.Empty;

    public string NormalizedTerm { get; private set; } = string.Empty;

    public string Definition { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static GlossaryEntry Create(
        Tenant owner,
        string term,
        string definition,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.Customer)
        {
            throw new InvalidOperationException("Glossary entries must belong to a customer tenant.");
        }

        DateTimeOffset moment = createdAt ?? DateTimeOffset.UtcNow;
        return new GlossaryEntry(owner.Id, term.Trim(), definition.Trim(), moment);
    }

    public void Update(string term, string definition, DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length > MaxTermLength)
        {
            throw new ArgumentException("A glossary term is required and must be at most 200 characters.", nameof(term));
        }

        if (string.IsNullOrWhiteSpace(definition) || definition.Trim().Length > MaxDefinitionLength)
        {
            throw new ArgumentException("A glossary definition is required and must be at most 4000 characters.", nameof(definition));
        }

        this.Term = term.Trim();
        this.NormalizedTerm = term.Trim().ToLowerInvariant();
        this.Definition = definition.Trim();
        this.UpdatedAt = updatedAt;
    }

    public void Deactivate(DateTimeOffset updatedAt)
    {
        this.IsActive = false;
        this.UpdatedAt = updatedAt;
    }

    public const int MaxTermLength = 200;

    public const int MaxDefinitionLength = 4000;
}