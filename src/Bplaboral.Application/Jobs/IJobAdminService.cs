using Bplaboral.Domain.Departments;

namespace Bplaboral.Application.Jobs;

/// <summary>Read model for job administration screens (T2-05).</summary>
public sealed record JobAdminView(
    long Id,
    long DepartmentId,
    string DepartmentName,
    string Name,
    DepartmentCategory Category,
    int? Score,
    string? Grade,
    bool IsActive);

/// <summary>Outcome of a job administration mutation (T2-05).</summary>
public enum JobAdminOutcome
{
    Success = 0,
    NotFound = 1,
    DuplicateName = 2,
    InvalidName = 3,
    InvalidScore = 4,
    InvalidGrade = 5,
    DepartmentMismatch = 6,
    DepartmentInactive = 7,
}

/// <summary>Result envelope for job mutations.</summary>
public sealed record JobAdminResult(JobAdminOutcome Outcome, JobAdminView? Job = null);

/// <summary>
/// T2-05: tenant-scoped job (cargo) administration. Every operation is scoped to the caller's
/// tenant; the department's category must match the job's category; score/grade are optional
/// but validated when present. Grade derivation stays behind D-02 — grades are stored as
/// provided, never computed here.
/// </summary>
public interface IJobAdminService
{
    Task<IReadOnlyList<JobAdminView>> ListAsync(CancellationToken cancellationToken = default);

    Task<JobAdminResult> CreateAsync(
        long departmentId,
        string name,
        int? score,
        string? grade,
        CancellationToken cancellationToken = default);

    Task<JobAdminResult> RenameAsync(long jobId, string name, CancellationToken cancellationToken = default);

    Task<JobAdminResult> AssignScoreAsync(long jobId, int? score, CancellationToken cancellationToken = default);

    Task<JobAdminResult> AssignGradeAsync(long jobId, string? grade, CancellationToken cancellationToken = default);

    Task<JobAdminResult> DeactivateAsync(long jobId, CancellationToken cancellationToken = default);
}