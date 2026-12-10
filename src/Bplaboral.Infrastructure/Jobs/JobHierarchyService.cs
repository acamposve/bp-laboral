using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Jobs;

/// <summary>
/// Tenant-scoped reporting-line service. Every query carries an explicit
/// <c>TenantId ==</c> predicate; the composite FK guarantees the parent lives in the same
/// tenant, the aggregate rejects self-reference, and the service walks the ancestor chain
/// to reject cycles.
/// </summary>
public sealed class JobHierarchyService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor) : IJobHierarchyService
{
    private const int MaxChainDepth = 50;

    public async Task<JobHierarchyView?> GetAsync(long jobId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        JobRole? job = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == jobId && candidate.TenantId == tenantId, cancellationToken);
        if (job is null)
        {
            return null;
        }

        string? parentName = null;
        if (job.ParentJobRoleId is long parentId)
        {
            parentName = await context.JobRoles
                .IgnoreQueryFilters()
                .Where(candidate => candidate.Id == parentId && candidate.TenantId == tenantId)
                .Select(candidate => candidate.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        List<JobHierarchyCandidate> eligible = await ListEligibleParentsAsync(tenantId, jobId, cancellationToken);
        return new JobHierarchyView(jobId, job.Name, job.ParentJobRoleId, parentName, eligible);
    }

    public async Task<JobHierarchyResult> AssignAsync(long jobId, long? parentJobId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        JobRole? job = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == jobId && candidate.TenantId == tenantId, cancellationToken);
        if (job is null)
        {
            return new JobHierarchyResult(JobHierarchyOutcome.JobNotFound);
        }

        if (parentJobId is null)
        {
            job.AssignParent(null);
            await context.SaveChangesAsync(cancellationToken);
            return new JobHierarchyResult(JobHierarchyOutcome.Success);
        }

        if (parentJobId == jobId)
        {
            return new JobHierarchyResult(JobHierarchyOutcome.SelfReference);
        }

        JobRole? parent = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == parentJobId && candidate.TenantId == tenantId, cancellationToken);
        if (parent is null)
        {
            return new JobHierarchyResult(JobHierarchyOutcome.ParentNotFound);
        }

        // Cycle detection: the new parent must not be a descendant of the job.
        HashSet<long> ancestors = [];
        long? cursor = parent.ParentJobRoleId;
        int depth = 0;
        while (cursor is long current)
        {
            if (current == jobId || !ancestors.Add(current))
            {
                return new JobHierarchyResult(JobHierarchyOutcome.CycleDetected);
            }

            if (++depth > MaxChainDepth)
            {
                return new JobHierarchyResult(JobHierarchyOutcome.CycleDetected);
            }

            cursor = await context.JobRoles
                .IgnoreQueryFilters()
                .Where(candidate => candidate.Id == current && candidate.TenantId == tenantId)
                .Select(candidate => (long?)candidate.ParentJobRoleId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        job.AssignParent(parentJobId);
        await context.SaveChangesAsync(cancellationToken);
        return new JobHierarchyResult(JobHierarchyOutcome.Success, parent.Name);
    }

    private async Task<List<JobHierarchyCandidate>> ListEligibleParentsAsync(long tenantId, long jobId, CancellationToken cancellationToken)
    {
        // Exclude the job itself and every descendant (they must not become its parent).
        HashSet<long> excluded = [jobId];
        List<long> frontier = [jobId];
        for (int depth = 0; depth < MaxChainDepth && frontier.Count > 0; depth++)
        {
            List<long> children = await context.JobRoles
                .IgnoreQueryFilters()
                .Where(candidate => candidate.TenantId == tenantId
                    && candidate.ParentJobRoleId != null
                    && excluded.Contains(candidate.ParentJobRoleId.Value)
                    && !excluded.Contains(candidate.Id))
                .Select(candidate => candidate.Id)
                .ToListAsync(cancellationToken);
            foreach (long child in children)
            {
                excluded.Add(child);
            }

            frontier = children;
        }

        List<JobHierarchyCandidate> candidates = await context.JobRoles
            .IgnoreQueryFilters()
            .Where(candidate => candidate.TenantId == tenantId && candidate.IsActive && !excluded.Contains(candidate.Id))
            .OrderBy(candidate => candidate.Name)
            .Select(candidate => new JobHierarchyCandidate(
                candidate.Id,
                candidate.Name,
                context.Departments
                    .Where(department => department.Id == candidate.DepartmentId && department.TenantId == candidate.TenantId)
                    .Select(department => department.Name)
                    .FirstOrDefault() ?? string.Empty))
            .ToListAsync(cancellationToken);
        return candidates;
    }
}