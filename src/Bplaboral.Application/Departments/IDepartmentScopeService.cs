namespace Bplaboral.Application.Departments;

public sealed record DepartmentView(long Id, string Name);

public enum DepartmentScopeOutcome
{
    Success = 0,
    NotAuthenticated = 1,
    ReferenceTenant = 2,
    UserNotInTenant = 3,
    DepartmentNotFound = 4,
    AlreadyExists = 5,
    NotFound = 6,
}

public sealed record DepartmentScopeResult(DepartmentScopeOutcome Outcome);

public interface IDepartmentScopeService
{
    Task<IReadOnlyList<DepartmentView>> GetVisibleAsync(CancellationToken cancellationToken = default);

    Task<DepartmentScopeResult> GrantAsync(
        long actorUserId,
        long targetUserId,
        long departmentId,
        CancellationToken cancellationToken = default);

    Task<DepartmentScopeResult> RevokeAsync(
        long actorUserId,
        long targetUserId,
        long departmentId,
        CancellationToken cancellationToken = default);
}