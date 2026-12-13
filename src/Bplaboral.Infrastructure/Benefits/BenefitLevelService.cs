using Bplaboral.Application.Benefits;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Benefits;

/// <summary>
/// T4-01: tenant-scoped organizational levels for the benefit matrix. Names are unique after
/// normalization, the display order is unique, and deactivation replaces deletion so historical
/// assignments keep their label.
/// </summary>
public sealed class BenefitLevelService : IBenefitLevelService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly TimeProvider timeProvider;

    public BenefitLevelService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<BenefitLevelView>> ListAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitLevelResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return [];
        }

        return await this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .Where(level => level.TenantId == tenantId)
            .OrderBy(level => level.Order)
            .ThenBy(level => level.Name)
            .Select(level => new BenefitLevelView(level.Id, level.Name, level.Order, level.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<BenefitLevelResult> CreateAsync(
        string name,
        int order,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitLevelResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitLevelResult(BenefitLevelOutcome.NotAuthenticated);
        }

        try
        {
            string normalized = OrganizationalLevel.Normalize(name);
            if (await this.DuplicateNameAsync(tenantId.Value, normalized, excludeId: null, cancellationToken))
            {
                return new BenefitLevelResult(BenefitLevelOutcome.DuplicateName);
            }

            if (await this.DuplicateOrderAsync(tenantId.Value, order, excludeId: null, cancellationToken))
            {
                return new BenefitLevelResult(BenefitLevelOutcome.DuplicateOrder);
            }

            OrganizationalLevel level = OrganizationalLevel.Create(
                tenantId.Value, name, order, this.timeProvider.GetUtcNow());
            this.context.OrganizationalLevels.Add(level);
            await this.context.SaveChangesAsync(cancellationToken);
            return new BenefitLevelResult(BenefitLevelOutcome.Success, ToView(level));
        }
        catch (ArgumentException)
        {
            return new BenefitLevelResult(BenefitLevelOutcome.InvalidInput);
        }
    }

    public async Task<BenefitLevelResult> UpdateAsync(
        long id,
        string name,
        int order,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitLevelResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitLevelResult(BenefitLevelOutcome.NotAuthenticated);
        }

        OrganizationalLevel? level = await this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.TenantId == tenantId, cancellationToken);
        if (level is null)
        {
            return new BenefitLevelResult(BenefitLevelOutcome.NotFound);
        }

        try
        {
            string normalized = OrganizationalLevel.Normalize(name);
            if (await this.DuplicateNameAsync(tenantId.Value, normalized, id, cancellationToken))
            {
                return new BenefitLevelResult(BenefitLevelOutcome.DuplicateName);
            }

            if (await this.DuplicateOrderAsync(tenantId.Value, order, id, cancellationToken))
            {
                return new BenefitLevelResult(BenefitLevelOutcome.DuplicateOrder);
            }

            level.Update(name, order, this.timeProvider.GetUtcNow());
            await this.context.SaveChangesAsync(cancellationToken);
            return new BenefitLevelResult(BenefitLevelOutcome.Success, ToView(level));
        }
        catch (ArgumentException)
        {
            return new BenefitLevelResult(BenefitLevelOutcome.InvalidInput);
        }
    }

    public async Task<BenefitLevelResult> DeactivateAsync(long id, CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitLevelResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitLevelResult(BenefitLevelOutcome.NotAuthenticated);
        }

        OrganizationalLevel? level = await this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.TenantId == tenantId, cancellationToken);
        if (level is null)
        {
            return new BenefitLevelResult(BenefitLevelOutcome.NotFound);
        }

        level.Deactivate(this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return new BenefitLevelResult(BenefitLevelOutcome.Success, ToView(level));
    }

    public async Task<BenefitLevelResult> ReactivateAsync(long id, CancellationToken cancellationToken = default)
    {
        (long? tenantId, BenefitLevelResult? error) = this.Resolve();
        if (error is not null || tenantId is null)
        {
            return error ?? new BenefitLevelResult(BenefitLevelOutcome.NotAuthenticated);
        }

        OrganizationalLevel? level = await this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.TenantId == tenantId, cancellationToken);
        if (level is null)
        {
            return new BenefitLevelResult(BenefitLevelOutcome.NotFound);
        }

        level.Reactivate(this.timeProvider.GetUtcNow());
        await this.context.SaveChangesAsync(cancellationToken);
        return new BenefitLevelResult(BenefitLevelOutcome.Success, ToView(level));
    }

    private Task<bool> DuplicateNameAsync(
        long tenantId,
        string normalizedName,
        long? excludeId,
        CancellationToken cancellationToken) =>
        this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .AnyAsync(
                level => level.TenantId == tenantId
                    && level.NormalizedName == normalizedName
                    && (excludeId == null || level.Id != excludeId),
                cancellationToken);

    private Task<bool> DuplicateOrderAsync(
        long tenantId,
        int order,
        long? excludeId,
        CancellationToken cancellationToken) =>
        this.context.OrganizationalLevels
            .IgnoreQueryFilters()
            .AnyAsync(
                level => level.TenantId == tenantId
                    && level.Order == order
                    && (excludeId == null || level.Id != excludeId),
                cancellationToken);

    private (long? TenantId, BenefitLevelResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null)
        {
            return (null, new BenefitLevelResult(BenefitLevelOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, new BenefitLevelResult(BenefitLevelOutcome.ReferenceTenant));
        }

        return (current.TenantId, null);
    }

    private static BenefitLevelView ToView(OrganizationalLevel level) =>
        new(level.Id, level.Name, level.Order, level.IsActive);
}