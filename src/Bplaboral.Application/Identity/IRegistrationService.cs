using Bplaboral.Domain.Identity;

namespace Bplaboral.Application.Identity;

public enum RegistrationOutcome
{
    Created = 0,
    InvalidEmail = 1,
    WeakPassword = 2,
    DuplicateEmail = 3,
}

public sealed record RegistrationResult(RegistrationOutcome Outcome, AppUser? User);

public interface IRegistrationService
{
    Task<RegistrationResult> RegisterTrialAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);
}