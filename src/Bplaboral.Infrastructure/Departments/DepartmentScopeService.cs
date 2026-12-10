using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Departments;

/// <summary>
/// Department scope is the intersection of the authenticated tenant and explicit user grants.
/// No grants means no visible departments; the service never falls back to all departments or
/// to a comma-separated legacy value.
/// </summary>
public sealed class DepartmentScopeService : IDepartmentScopeService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly ICurrentUserAccessor currentUserAccessor;
    private readonly TimeProvider timeProvider;

    public DepartmentScopeService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        ICurrentUserAccessor currentUserAccessor,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.currentUserAccessor = currentUserAccessor;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<DepartmentView>> GetVisibleAsync(CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? userId, DepartmentScopeResult? error) = this.Resolve();
        if (error is not null || tenantId is null || userId is null)
        {
            return [];
        }

        DepartmentView[] rows = await (
            from access in this.context.UserDepartmentAccesses.IgnoreQueryFilters()
            join department in this.context.Departments.IgnoreQueryFilters()
                on new { access.TenantId, access.DepartmentId } equals new { department.TenantId, DepartmentId = department.Id }
            where access.TenantId == tenantId
                && access.UserId == userId
                && department.IsActive
            orderby department.Name
            select new DepartmentView(department.Id, department.Name)).ToArrayAsync(cancellationToken);

        return rows;
    }

    public async Task<DepartmentScopeResult> GrantAsync(
        long actorUserId,
        long targetUserId,
        long departmentId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? currentUserId, DepartmentScopeResult? error) = this.Resolve();
        if (error is not null || tenantId is null || currentUserId is null)
        {
            return error ?? new DepartmentScopeResult(DepartmentScopeOutcome.NotAuthenticated);
        }

        if (actorUserId != currentUserId)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.UserNotInTenant);
        }

        AppUser? actor = await this.LoadActiveUserAsync(actorUserId, tenantId.Value, cancellationToken);
        AppUser? target = await this.LoadActiveUserAsync(targetUserId, tenantId.Value, cancellationToken);
        if (actor is null || target is null)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.UserNotInTenant);
        }

        Department? department = await this.context.Departments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == departmentId && candidate.TenantId == tenantId && candidate.IsActive,
                cancellationToken);
        if (department is null)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.DepartmentNotFound);
        }

        bool exists = await this.context.UserDepartmentAccesses
            .IgnoreQueryFilters()
            .AnyAsync(
                access => access.TenantId == tenantId
                    && access.UserId == targetUserId
                    && access.DepartmentId == departmentId,
                cancellationToken);
        if (exists)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.AlreadyExists);
        }

        this.context.UserDepartmentAccesses.Add(UserDepartmentAccess.Create(
            tenantId.Value,
            targetUserId,
            departmentId,
            this.timeProvider.GetUtcNow()));
        await this.context.SaveChangesAsync(cancellationToken);
        return new DepartmentScopeResult(DepartmentScopeOutcome.Success);
    }

    public async Task<DepartmentScopeResult> RevokeAsync(
        long actorUserId,
        long targetUserId,
        long departmentId,
        CancellationToken cancellationToken = default)
    {
        (long? tenantId, long? currentUserId, DepartmentScopeResult? error) = this.Resolve();
        if (error is not null || tenantId is null || currentUserId is null)
        {
            return error ?? new DepartmentScopeResult(DepartmentScopeOutcome.NotAuthenticated);
        }

        if (actorUserId != currentUserId)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.UserNotInTenant);
        }

        AppUser? actor = await this.LoadActiveUserAsync(actorUserId, tenantId.Value, cancellationToken);
        if (actor is null)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.UserNotInTenant);
        }

        UserDepartmentAccess? access = await this.context.UserDepartmentAccesses
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.TenantId == tenantId
                    && candidate.UserId == targetUserId
                    && candidate.DepartmentId == departmentId,
                cancellationToken);
        if (access is null)
        {
            return new DepartmentScopeResult(DepartmentScopeOutcome.NotFound);
        }

        this.context.UserDepartmentAccesses.Remove(access);
        await this.context.SaveChangesAsync(cancellationToken);
        return new DepartmentScopeResult(DepartmentScopeOutcome.Success);
    }

    private (long? TenantId, long? UserId, DepartmentScopeResult? Error) Resolve()
    {
        ITenantContext current = this.tenantContextAccessor.Current;
        if (!current.IsAuthenticated || current.TenantId is null || this.currentUserAccessor.UserId is null)
        {
            return (null, null, new DepartmentScopeResult(DepartmentScopeOutcome.NotAuthenticated));
        }

        if (current.Kind != TenantKind.Customer || current.TenantId <= 0)
        {
            return (null, null, new DepartmentScopeResult(DepartmentScopeOutcome.ReferenceTenant));
        }

        return (current.TenantId, this.currentUserAccessor.UserId, null);
    }

    private async Task<AppUser?> LoadActiveUserAsync(long userId, long tenantId, CancellationToken cancellationToken)
    {
        AppUser? user = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == userId && candidate.TenantId == tenantId,
                cancellationToken);
        return user is { Status: UserStatus.Active } ? user : null;
    }
}