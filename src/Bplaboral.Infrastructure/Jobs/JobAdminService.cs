using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Jobs;

/// <summary>
/// T2-05: tenant-scoped job administration. Every query carries an explicit
/// <c>TenantId ==</c> predicate in addition to the global query filter; the department is
/// resolved inside the same tenant so a job can never be attached across tenants, and the
/// department's category must match the job's category (legacy allowed 14 mismatches).
/// </summary>
public sealed class JobAdminService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    TimeProvider timeProvider) : IJobAdminService
{
    public async Task<IReadOnlyList<JobAdminView>> ListAsync(CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        return await context.JobRoles
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(job => job.TenantId == tenantId)
            .OrderBy(job => job.DepartmentId)
            .ThenBy(job => job.Name)
            .Select(job => new JobAdminView(
                job.Id,
                job.DepartmentId,
                context.Departments
                    .Where(department => department.Id == job.DepartmentId)
                    .Select(department => department.Name)
                    .FirstOrDefault() ?? string.Empty,
                job.Name,
                job.Category,
                job.Score,
                job.Grade,
                job.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<JobAdminResult> CreateAsync(
        long departmentId,
        string name,
        int? score,
        string? grade,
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
            return new JobAdminResult(JobAdminOutcome.NotFound);
        }

        if (!department.IsActive)
        {
            return new JobAdminResult(JobAdminOutcome.DepartmentInactive);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > JobRole.MaxNameLength)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidName);
        }

        if (score is < 0)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidScore);
        }

        if (grade is not null && grade.Trim().Length > JobRole.MaxGradeLength)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidGrade);
        }

        string normalizedName = JobRole.Normalize(name);
        bool duplicate = await context.JobRoles
            .IgnoreQueryFilters()
            .AnyAsync(
                job => job.TenantId == tenantId
                    && job.DepartmentId == departmentId
                    && job.Category == department.Category
                    && job.NormalizedName == normalizedName,
                cancellationToken);
        if (duplicate)
        {
            return new JobAdminResult(JobAdminOutcome.DuplicateName);
        }

        JobRole job = JobRole.Create(tenantId, departmentId, department.Category, name, score, grade, timeProvider.GetUtcNow());
        context.JobRoles.Add(job);
        await context.SaveChangesAsync(cancellationToken);
        return new JobAdminResult(JobAdminOutcome.Success, ToView(job, department.Name));
    }

    public async Task<JobAdminResult> RenameAsync(long jobId, string name, CancellationToken cancellationToken = default)
    {
        (JobRole? job, Department? department) = await LoadAsync(jobId, cancellationToken);
        if (job is null)
        {
            return new JobAdminResult(JobAdminOutcome.NotFound);
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > JobRole.MaxNameLength)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidName);
        }

        string normalizedName = JobRole.Normalize(name);
        bool duplicate = await context.JobRoles
            .IgnoreQueryFilters()
            .AnyAsync(
                candidate => candidate.TenantId == job.TenantId
                    && candidate.DepartmentId == job.DepartmentId
                    && candidate.Category == job.Category
                    && candidate.NormalizedName == normalizedName
                    && candidate.Id != jobId,
                cancellationToken);
        if (duplicate)
        {
            return new JobAdminResult(JobAdminOutcome.DuplicateName);
        }

        job.Rename(name);
        await context.SaveChangesAsync(cancellationToken);
        return new JobAdminResult(JobAdminOutcome.Success, ToView(job, department!.Name));
    }

    public async Task<JobAdminResult> AssignScoreAsync(long jobId, int? score, CancellationToken cancellationToken = default)
    {
        (JobRole? job, Department? department) = await LoadAsync(jobId, cancellationToken);
        if (job is null)
        {
            return new JobAdminResult(JobAdminOutcome.NotFound);
        }

        if (score is < 0)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidScore);
        }

        job.AssignScore(score);
        await context.SaveChangesAsync(cancellationToken);
        return new JobAdminResult(JobAdminOutcome.Success, ToView(job, department!.Name));
    }

    public async Task<JobAdminResult> AssignGradeAsync(long jobId, string? grade, CancellationToken cancellationToken = default)
    {
        (JobRole? job, Department? department) = await LoadAsync(jobId, cancellationToken);
        if (job is null)
        {
            return new JobAdminResult(JobAdminOutcome.NotFound);
        }

        if (grade is not null && grade.Trim().Length > JobRole.MaxGradeLength)
        {
            return new JobAdminResult(JobAdminOutcome.InvalidGrade);
        }

        job.AssignGrade(grade);
        await context.SaveChangesAsync(cancellationToken);
        return new JobAdminResult(JobAdminOutcome.Success, ToView(job, department!.Name));
    }

    public async Task<JobAdminResult> DeactivateAsync(long jobId, CancellationToken cancellationToken = default)
    {
        (JobRole? job, Department? department) = await LoadAsync(jobId, cancellationToken);
        if (job is null)
        {
            return new JobAdminResult(JobAdminOutcome.NotFound);
        }

        job.Deactivate();
        await context.SaveChangesAsync(cancellationToken);
        return new JobAdminResult(JobAdminOutcome.Success, ToView(job, department!.Name));
    }

    private async Task<(JobRole? Job, Department? Department)> LoadAsync(long jobId, CancellationToken cancellationToken)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        JobRole? job = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == jobId && candidate.TenantId == tenantId, cancellationToken);
        if (job is null)
        {
            return (null, null);
        }

        Department? department = await context.Departments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == job.DepartmentId && candidate.TenantId == tenantId, cancellationToken);
        return (job, department);
    }

    private static JobAdminView ToView(JobRole job, string? departmentName) =>
        new(job.Id, job.DepartmentId, departmentName ?? string.Empty, job.Name, job.Category, job.Score, job.Grade, job.IsActive);
}