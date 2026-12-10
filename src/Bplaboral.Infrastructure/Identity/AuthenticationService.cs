using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Identity;

/// <summary>
/// Server-side login: status, trial expiry, lockout, reference-tenant policy, modern hash and
/// immediate rehash. Failure messages are intentionally collapsed by the web layer.
/// </summary>
public sealed class AuthenticationService : IUserAuthenticationService
{
    private readonly BplaboralDbContext context;
    private readonly IPasswordHasher passwordHasher;
    private readonly ILegacyCredentialPolicy legacyCredentialPolicy;
    private readonly TimeProvider timeProvider;

    // M-1: synthetic PBKDF2 hash of a random throwaway password, generated once at startup
    // cost. It is not a credential: it exists only to equalize the timing of unknown-email
    // login responses with wrong-password ones. Format matches Pbkdf2PasswordHasher output.
    private const string DummyHash = "PBKDF2$210000$Q2FmZXBhcnN5bnRoZXRpY3NhbHQxMjM0NQ==$Zm9vYmFyYmF6cXV1eHN5bnRoZXRpY2tleW1hdGVyaWFsZm9yZGVtb25seQ==";

    public AuthenticationService(
        BplaboralDbContext context,
        IPasswordHasher passwordHasher,
        ILegacyCredentialPolicy legacyCredentialPolicy,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.passwordHasher = passwordHasher;
        this.legacyCredentialPolicy = legacyCredentialPolicy;
        this.timeProvider = timeProvider;
    }

    public async Task<LoginResult> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return new LoginResult(LoginOutcome.InvalidCredentials, null, null);
        }

        string normalizedEmail = Normalize(email);
        AppUser? user = await this.context.AppUsers
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null)
        {
            // M-1: burn a hash verification so unknown-email responses take the same time as
            // wrong-password responses, preventing user-enumeration via response timing.
            this.passwordHasher.Verify(DummyHash, password);
            return new LoginResult(LoginOutcome.InvalidCredentials, null, null);
        }

        Tenant? tenant = await this.context.Tenants
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == user.TenantId, cancellationToken);
        if (tenant is null)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials, null, null);
        }

        if (tenant.Kind == TenantKind.ReferenceTest && user.Role != UserRole.PlatformAdmin)
        {
            return new LoginResult(LoginOutcome.ReferenceTenantDenied, user, tenant);
        }

        if (this.legacyCredentialPolicy.RequiresPasswordReset(user))
        {
            return new LoginResult(LoginOutcome.PasswordResetRequired, user, tenant);
        }

        DateTimeOffset now = this.timeProvider.GetUtcNow();
        SignInBlockReason blockReason = user.GetSignInBlockReason(now);
        if (blockReason != SignInBlockReason.None)
        {
            return blockReason switch
            {
                SignInBlockReason.LockedOut => new LoginResult(LoginOutcome.LockedOut, user, tenant),
                SignInBlockReason.TrialExpired => new LoginResult(LoginOutcome.TrialExpired, user, tenant),
                SignInBlockReason.Inactive => new LoginResult(LoginOutcome.Inactive, user, tenant),
                _ => new LoginResult(LoginOutcome.InvalidCredentials, null, null),
            };
        }

        if (!this.passwordHasher.Verify(user.PasswordHash, password))
        {
            bool locked = user.RecordFailedLogin(now);
            await this.context.SaveChangesAsync(cancellationToken);
            return new LoginResult(
                locked ? LoginOutcome.LockedOut : LoginOutcome.InvalidCredentials,
                user,
                tenant);
        }

        if (this.passwordHasher.NeedsRehash(user.PasswordHash))
        {
            user.ReplacePasswordHash(this.passwordHasher.Hash(password), now);
        }

        user.RecordSuccessfulLogin(now);
        await this.context.SaveChangesAsync(cancellationToken);
        return new LoginResult(LoginOutcome.Success, user, tenant);
    }

    private static string Normalize(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}