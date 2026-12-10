using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Departments;

/// <summary>
/// T2-02: tenant-scoped department administration. Every query carries an explicit
/// <c>TenantId ==</c> predicate (T-2 remediation) in addition to the global query filter, and
/// mutations never touch other tenants. Deletion is a deactivation blocked while access
/// grants reference the department; the legacy silent permission-append on create is not
/// reproduced.
/// </summary>
public sealed class DepartmentAdminService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    TimeProvider timeProvider) : IDepartmentAdminService
{
    public async Task<IReadOnlyList<DepartmentAdminView>> ListAsync(CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        return await context.Departments
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(department => department.TenantId == tenantId)
            .OrderBy(department => department.Category)
            .ThenBy(department => department.Name)
            .Select(department => new DepartmentAdminView(
                department.Id,
                department.Name,
                department.Category,
                department.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<DepartmentAdminResult> CreateAsync(
        string name,
        DepartmentCategory category,
        CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        if (!Enum.IsDefined(category))
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.InvalidName);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > Department.MaxNameLength)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.InvalidName);
        }

        string normalizedName = Department.Normalize(name);
        bool duplicate = await context.Departments
            .IgnoreQueryFilters()
            .AnyAsync(
                department => department.TenantId == tenantId
                    && department.Category == category
                    && department.NormalizedName == normalizedName,
                cancellationToken);
        if (duplicate)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.DuplicateName);
        }

        Department department = Department.Create(tenantId, name, category, timeProvider.GetUtcNow());
        context.Departments.Add(department);
        await context.SaveChangesAsync(cancellationToken);
        return new DepartmentAdminResult(DepartmentAdminOutcome.Success, ToView(department));
    }

    public async Task<DepartmentAdminResult> RenameAsync(
        long departmentId,
        string name,
        CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Department? department = await context.Departments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == departmentId && candidate.TenantId == tenantId,
                cancellationToken);
        if (department is null)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.NotFound);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > Department.MaxNameLength)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.InvalidName);
        }

        string normalizedName = Department.Normalize(name);
        bool duplicate = await context.Departments
            .IgnoreQueryFilters()
            .AnyAsync(
                candidate => candidate.TenantId == tenantId
                    && candidate.Category == department.Category
                    && candidate.NormalizedName == normalizedName
                    && candidate.Id != departmentId,
                cancellationToken);
        if (duplicate)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.DuplicateName);
        }

        department.Rename(name);
        await context.SaveChangesAsync(cancellationToken);
        return new DepartmentAdminResult(DepartmentAdminOutcome.Success, ToView(department));
    }

    public async Task<DepartmentAdminResult> DeactivateAsync(
        long departmentId,
        CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        Department? department = await context.Departments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == departmentId && candidate.TenantId == tenantId,
                cancellationToken);
        if (department is null)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.NotFound);
        }

        // T2-02 delete policy: a department referenced by access grants cannot be removed;
        // jobs/valuations (Slice 2) will extend this guard when those tables exist.
        bool inUse = await context.UserDepartmentAccesses
            .IgnoreQueryFilters()
            .AnyAsync(access => access.DepartmentId == departmentId, cancellationToken);
        if (inUse)
        {
            return new DepartmentAdminResult(DepartmentAdminOutcome.InUse);
        }

        department.Deactivate();
        await context.SaveChangesAsync(cancellationToken);
        return new DepartmentAdminResult(DepartmentAdminOutcome.Success, ToView(department));
    }

    private static DepartmentAdminView ToView(Department department) =>
        new(department.Id, department.Name, department.Category, department.IsActive);
}