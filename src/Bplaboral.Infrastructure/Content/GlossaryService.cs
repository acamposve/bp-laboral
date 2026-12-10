using Bplaboral.Application.Content;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// Tenant-scoped glossary administration. Every query flows through the context query filters,
/// so a customer tenant can only ever see and mutate its own rows.
/// </summary>
public sealed class GlossaryService : IGlossaryService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public GlossaryService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<GlossaryEntryView>> ListAsync(CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return [];
        }

        GlossaryEntry[] rows = await this.context.GlossaryEntries
            .IgnoreQueryFilters()
            .Where(entry => entry.TenantId == tenant.TenantId!.Value && entry.IsActive)
            .OrderBy(entry => entry.Term)
            .ToArrayAsync(cancellationToken);
        return rows.Select(ToView).ToArray();
    }

    public async Task<GlossaryResult> CreateAsync(string term, string definition, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new GlossaryResult(GlossaryOutcome.NotCustomerTenant);
        }

        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length > GlossaryEntry.MaxTermLength)
        {
            return new GlossaryResult(GlossaryOutcome.InvalidTerm);
        }

        if (string.IsNullOrWhiteSpace(definition) || definition.Trim().Length > GlossaryEntry.MaxDefinitionLength)
        {
            return new GlossaryResult(GlossaryOutcome.InvalidDefinition);
        }

        string normalized = term.Trim().ToLowerInvariant();
        bool duplicate = await this.context.GlossaryEntries
            .IgnoreQueryFilters()
            .AnyAsync(
            entry => entry.TenantId == tenant.TenantId!.Value && entry.NormalizedTerm == normalized,
            cancellationToken);
        if (duplicate)
        {
            return new GlossaryResult(GlossaryOutcome.Duplicate);
        }

        Tenant owner = Tenant.CreateCustomer(tenant.TenantId!.Value, "owner");
        GlossaryEntry entry = GlossaryEntry.Create(owner, term, definition, this.timeProvider.GetUtcNow());
        this.context.GlossaryEntries.Add(entry);
        try
        {
            await this.context.SaveChangesAsync(cancellationToken);
            return new GlossaryResult(GlossaryOutcome.Success, ToView(entry));
        }
        catch (DbUpdateException)
        {
            return new GlossaryResult(GlossaryOutcome.Duplicate);
        }
    }

    public async Task<GlossaryResult> UpdateAsync(long entryId, string term, string definition, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new GlossaryResult(GlossaryOutcome.NotCustomerTenant);
        }

        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length > GlossaryEntry.MaxTermLength)
        {
            return new GlossaryResult(GlossaryOutcome.InvalidTerm);
        }

        if (string.IsNullOrWhiteSpace(definition) || definition.Trim().Length > GlossaryEntry.MaxDefinitionLength)
        {
            return new GlossaryResult(GlossaryOutcome.InvalidDefinition);
        }

        GlossaryEntry? entry = await this.context.GlossaryEntries
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == entryId && candidate.TenantId == tenant.TenantId!.Value, cancellationToken);
        if (entry is null)
        {
            return new GlossaryResult(GlossaryOutcome.NotFound);
        }

        string normalized = term.Trim().ToLowerInvariant();
        bool duplicate = await this.context.GlossaryEntries
            .IgnoreQueryFilters()
            .AnyAsync(
            candidate => candidate.TenantId == tenant.TenantId!.Value
                && candidate.Id != entryId
                && candidate.NormalizedTerm == normalized,
            cancellationToken);
        if (duplicate)
        {
            return new GlossaryResult(GlossaryOutcome.Duplicate);
        }

        entry.Update(term, definition, this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return new GlossaryResult(GlossaryOutcome.Success, ToView(entry));
    }

    public async Task<GlossaryOutcome> DeactivateAsync(long entryId, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return GlossaryOutcome.NotCustomerTenant;
        }

        GlossaryEntry? entry = await this.context.GlossaryEntries
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == entryId && candidate.TenantId == tenant.TenantId!.Value, cancellationToken);
        if (entry is null)
        {
            return GlossaryOutcome.NotFound;
        }

        entry.Deactivate(this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return GlossaryOutcome.Success;
    }

    private bool IsCustomer(ITenantContext tenant)
    {
        return tenant.IsAuthenticated
            && tenant.Kind == TenantKind.Customer
            && tenant.TenantId is > 0;
    }

    private static GlossaryEntryView ToView(GlossaryEntry entry)
    {
        return new GlossaryEntryView(entry.Id, entry.Term, entry.Definition, entry.IsActive, entry.UpdatedAt);
    }
}