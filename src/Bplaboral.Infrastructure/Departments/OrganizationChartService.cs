using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Departments;

/// <summary>
/// Tenant-scoped read-only organizational chart. Every query carries an explicit
/// <c>TenantId ==</c> predicate; the chart lists departments with their jobs and each job's
/// reporting line. Purely structural: no score/grade derivation and no formula evaluation.
/// </summary>
public sealed class OrganizationChartService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor) : IOrganizationChartService
{
    public async Task<OrganizationChartView> GetAsync(CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;

        List<Department> departments = await context.Departments
            .IgnoreQueryFilters()
            .Where(department => department.TenantId == tenantId)
            .OrderBy(department => department.Name)
            .ToListAsync(cancellationToken);

        var allJobs = await context.JobRoles
            .IgnoreQueryFilters()
            .Where(candidate => candidate.TenantId == tenantId)
            .OrderBy(candidate => candidate.Name)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.DepartmentId,
                candidate.Name,
                candidate.ParentJobRoleId,
                candidate.Score,
                candidate.Grade,
                candidate.IsActive,
                ParentName = context.JobRoles
                    .Where(parent => parent.Id == candidate.ParentJobRoleId && parent.TenantId == candidate.TenantId)
                    .Select(parent => (string?)parent.Name)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        var entries = new List<(Department, IReadOnlyList<OrganizationJobView>)>();
        foreach (Department department in departments)
        {
            List<OrganizationJobView> departmentJobs = [.. allJobs
                .Where(job => job.DepartmentId == department.Id)
                .Select(job => new OrganizationJobView(
                    job.Id,
                    job.Name,
                    job.ParentJobRoleId,
                    job.ParentName,
                    job.Score,
                    job.Grade,
                    job.IsActive))
                .OrderBy(job => job.Name)];
            entries.Add((department, departmentJobs));
        }

        return new OrganizationChartView(entries);
    }
}