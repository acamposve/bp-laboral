using Bplaboral.Domain.Identity;

namespace Bplaboral.Application.Users;

public sealed record UserView(
    long Id,
    string Email,
    UserRole Role,
    UserStatus Status,
    bool IsTrial,
    DateTimeOffset? TrialEndsAtUtc);

public enum UserAdministrationOutcome
{
    Success = 0,
    NotFound = 1,
    Forbidden = 2,
    InvalidEmail = 3,
    WeakPassword = 4,
    DuplicateEmail = 5,
    InvalidRole = 6,
    LastAdministrator = 7,
    NotAuthenticated = 8,
    ReferenceTenant = 9,
    UserNotInTenant = 10,
}

public sealed record UserAdministrationResult(UserAdministrationOutcome Outcome, UserView? User = null);

public interface IUserAdministrationService
{
    Task<IReadOnlyList<UserView>> ListAsync(CancellationToken cancellationToken = default);

    Task<UserAdministrationResult> CreateAsync(
        long actorUserId,
        string email,
        UserRole role,
        string password,
        CancellationToken cancellationToken = default);

    Task<UserAdministrationResult> UpdateAsync(
        long actorUserId,
        long targetUserId,
        string email,
        UserRole role,
        UserStatus status,
        string? newPassword,
        CancellationToken cancellationToken = default);

    Task<UserAdministrationResult> DeactivateAsync(
        long actorUserId,
        long targetUserId,
        CancellationToken cancellationToken = default);
}