using Bplaboral.Domain.Departments;

namespace Bplaboral.Application.Jobs;

/// <summary>Read model for the hierarchy editor: a candidate reporting-line parent.</summary>
public sealed record JobHierarchyCandidate(long Id, string Name, string DepartmentName);

/// <summary>Outcome of a reporting-line mutation.</summary>
public enum JobHierarchyOutcome
{
    Success = 0,
    JobNotFound = 1,
    ParentNotFound = 2,
    SelfReference = 3,
    CycleDetected = 4,
}

/// <summary>Result envelope for hierarchy mutations.</summary>
public sealed record JobHierarchyResult(JobHierarchyOutcome Outcome, string? ParentName = null);

/// <summary>Read model for the hierarchy editor page.</summary>
public sealed record JobHierarchyView(
    long JobId,
    string JobName,
    long? ParentJobId,
    string? ParentName,
    IReadOnlyList<JobHierarchyCandidate> EligibleParents);

/// <summary>
/// Reporting line between jobs (cargos) of one tenant. The parent must live in the same
/// tenant (composite FK), must not be the job itself, and must not create a cycle.
/// </summary>
public interface IJobHierarchyService
{
    Task<JobHierarchyView?> GetAsync(long jobId, CancellationToken cancellationToken = default);

    /// <summary>Assigns or clears (null) the reporting line of a job.</summary>
    Task<JobHierarchyResult> AssignAsync(long jobId, long? parentJobId, CancellationToken cancellationToken = default);
}