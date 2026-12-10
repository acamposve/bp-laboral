using Bplaboral.Domain.Departments;

namespace Bplaboral.Application.Departments;

/// <summary>Read model for department administration screens (T2-02).</summary>
public sealed record DepartmentAdminView(long Id, string Name, DepartmentCategory Category, bool IsActive);

/// <summary>Outcome of a department administration mutation (T2-02).</summary>
public enum DepartmentAdminOutcome
{
    Success = 0,
    NotFound = 1,
    DuplicateName = 2,
    InvalidName = 3,
    InUse = 4,
}

/// <summary>Result envelope for mutations.</summary>
public sealed record DepartmentAdminResult(DepartmentAdminOutcome Outcome, DepartmentAdminView? Department = null);

/// <summary>
/// T2-02: tenant-scoped department CRUD. Every operation is scoped to the caller's tenant;
/// deletion is a deactivation and is blocked while user access grants reference the row.
/// </summary>
public interface IDepartmentAdminService
{
    Task<IReadOnlyList<DepartmentAdminView>> ListAsync(CancellationToken cancellationToken = default);

    Task<DepartmentAdminResult> CreateAsync(string name, DepartmentCategory category, CancellationToken cancellationToken = default);

    Task<DepartmentAdminResult> RenameAsync(long departmentId, string name, CancellationToken cancellationToken = default);

    Task<DepartmentAdminResult> DeactivateAsync(long departmentId, CancellationToken cancellationToken = default);
}