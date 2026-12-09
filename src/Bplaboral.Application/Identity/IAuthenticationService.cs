using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Application.Identity;

public enum LoginOutcome
{
    Success = 0,
    InvalidCredentials = 1,
    LockedOut = 2,
    Inactive = 3,
    TrialExpired = 4,
    PasswordResetRequired = 5,
    ReferenceTenantDenied = 6,
}

public sealed record LoginResult(LoginOutcome Outcome, AppUser? User, Tenant? Tenant);

public interface IUserAuthenticationService
{
    Task<LoginResult> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);
}