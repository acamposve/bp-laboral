using System.Security.Cryptography;

using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-05/T1-06 PostgreSQL tests: lockout, status, trial expiry, reference tenants, reset-only
/// legacy credentials and least-privilege trial registration. All data is synthetic.
/// </summary>
public sealed class IdentityPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly string StrongPassword = "Synthetic-Pass-123!";

    [SkippableFact]
    public async Task Valid_customer_trial_login_succeeds_and_updates_last_login()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        AppUser user = await SeedUserAsync(context, tenantId: 10, "login@example.invalid", hasher.Hash(StrongPassword));
        AppUser storedSeed = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == user.Id);
        Assert.Equal("login@example.invalid", storedSeed.NormalizedEmail);
        Assert.NotNull(await context.Tenants.IgnoreQueryFilters().SingleOrDefaultAsync(tenant => tenant.Id == 10));
        Assert.Equal(user.PasswordHash, storedSeed.PasswordHash);
        Assert.True(hasher.Verify(storedSeed.PasswordHash, StrongPassword));
        var service = CreateAuthentication(context, hasher);

        LoginResult result = await service.AuthenticateAsync("login@example.invalid", StrongPassword);

        Assert.Equal(LoginOutcome.Success, result.Outcome);
        Assert.NotNull(result.User);
        Assert.NotNull(result.User!.LastLoginAtUtc);
    }

    [SkippableFact]
    public async Task Wrong_password_locks_after_five_attempts()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        await SeedUserAsync(context, 10, "lock@example.invalid", hasher.Hash(StrongPassword));
        var service = CreateAuthentication(context, hasher);

        for (int attempt = 1; attempt <= 4; attempt++)
        {
            LoginResult result = await service.AuthenticateAsync("lock@example.invalid", "wrong-password");
            Assert.Equal(LoginOutcome.InvalidCredentials, result.Outcome);
        }

        LoginResult fifth = await service.AuthenticateAsync("lock@example.invalid", "wrong-password");
        Assert.Equal(LoginOutcome.LockedOut, fifth.Outcome);

        AppUser stored = await context.AppUsers.IgnoreQueryFilters().SingleAsync(user => user.NormalizedEmail == "lock@example.invalid");
        Assert.Equal(5, stored.FailedLoginCount);
        Assert.NotNull(stored.LockoutEndUtc);
    }

    [SkippableFact]
    public async Task Inactive_and_expired_trial_users_are_rejected()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        await SeedTenantAsync(context, 10, TenantKind.Customer);
        string hash = hasher.Hash(StrongPassword);
        AppUser inactive = AppUser.Create(10, "inactive@example.invalid", "inactive@example.invalid", hash, UserRole.Customer, false, null, false, Now);
        inactive.Deactivate(Now);
        AppUser expired = AppUser.Create(10, "expired@example.invalid", "expired@example.invalid", hash, UserRole.Trial, true, Now.AddDays(-1), false, Now);
        context.AppUsers.AddRange(inactive, expired);
        await context.SaveChangesAsync();
        var service = CreateAuthentication(context, hasher);

        Assert.Equal(LoginOutcome.Inactive, (await service.AuthenticateAsync("inactive@example.invalid", StrongPassword)).Outcome);
        Assert.Equal(LoginOutcome.TrialExpired, (await service.AuthenticateAsync("expired@example.invalid", StrongPassword)).Outcome);
    }

    [SkippableTheory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(83L)]
    public async Task Reference_tenant_user_without_admin_is_rejected(long tenantId)
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        await SeedTenantAsync(context, tenantId, TenantKind.ReferenceTest);
        string email = $"reference-{tenantId}@example.invalid";
        context.AppUsers.Add(AppUser.Create(tenantId, email, email, hasher.Hash(StrongPassword), UserRole.Customer, false, null, false, Now));
        await context.SaveChangesAsync();
        var service = CreateAuthentication(context, hasher);

        LoginResult result = await service.AuthenticateAsync(email, StrongPassword);

        Assert.Equal(LoginOutcome.ReferenceTenantDenied, result.Outcome);
    }

    [SkippableFact]
    public async Task Legacy_credential_requires_reset_and_never_uses_password()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        await SeedTenantAsync(context, 10, TenantKind.Customer);
        context.AppUsers.Add(AppUser.Create(10, "legacy@example.invalid", "legacy@example.invalid", "unusable-no-reversible-secret", UserRole.Customer, false, null, true, Now));
        await context.SaveChangesAsync();
        var service = CreateAuthentication(context, hasher);

        LoginResult result = await service.AuthenticateAsync("legacy@example.invalid", StrongPassword);

        Assert.Equal(LoginOutcome.PasswordResetRequired, result.Outcome);
    }

    [SkippableFact]
    public async Task Login_rehashes_a_weaker_legacy_pbkdf2_hash()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        await SeedTenantAsync(context, 10, TenantKind.Customer);
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(StrongPassword, salt, 1000, HashAlgorithmName.SHA256, 32);
        string oldHash = $"pbkdf2-sha256$1000${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        AppUser user = AppUser.Create(10, "rehash@example.invalid", "rehash@example.invalid", oldHash, UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(user);
        await context.SaveChangesAsync();
        var service = CreateAuthentication(context, hasher);

        LoginResult result = await service.AuthenticateAsync("rehash@example.invalid", StrongPassword);

        Assert.Equal(LoginOutcome.Success, result.Outcome);
        AppUser stored = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == user.Id);
        Assert.StartsWith("pbkdf2-sha256$210000$", stored.PasswordHash, StringComparison.Ordinal);
        Assert.True(hasher.Verify(stored.PasswordHash, StrongPassword));
    }

    [SkippableFact]
    public async Task Trial_registration_creates_a_customer_tenant_and_least_privilege_trial_user()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        var registration = new RegistrationService(context, hasher, new PostgresTenantIdGenerator(context), new FixedTimeProvider(Now));

        RegistrationResult result = await registration.RegisterTrialAsync("trial@example.invalid", StrongPassword);

        Assert.Equal(RegistrationOutcome.Created, result.Outcome);
        AppUser user = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.NormalizedEmail == "trial@example.invalid");
        Tenant tenant = await context.Tenants.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == user.TenantId);
        Assert.Equal(UserRole.Trial, user.Role);
        Assert.True(user.IsTrial);
        Assert.Equal(Now.AddDays(30), user.TrialEndsAtUtc);
        Assert.Equal(TenantKind.Customer, tenant.Kind);
        Assert.DoesNotContain("all", tenant.Name, StringComparison.OrdinalIgnoreCase);
    }

    [SkippableFact]
    public async Task Duplicate_trial_registration_is_rejected_without_a_second_tenant()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        Pbkdf2PasswordHasher hasher = new();
        var registration = new RegistrationService(context, hasher, new PostgresTenantIdGenerator(context), new FixedTimeProvider(Now));

        Assert.Equal(RegistrationOutcome.Created, (await registration.RegisterTrialAsync("duplicate@example.invalid", StrongPassword)).Outcome);
        Assert.Equal(RegistrationOutcome.DuplicateEmail, (await registration.RegisterTrialAsync("duplicate@example.invalid", StrongPassword)).Outcome);
        Assert.Single(await context.AppUsers.IgnoreQueryFilters().Where(user => user.NormalizedEmail == "duplicate@example.invalid").ToArrayAsync());
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static AuthenticationService CreateAuthentication(BplaboralDbContext context, Pbkdf2PasswordHasher hasher)
    {
        return new AuthenticationService(context, hasher, new ResetOnlyLegacyCredentialPolicy(), new FixedTimeProvider(Now));
    }

    private static async Task<AppUser> SeedUserAsync(BplaboralDbContext context, long tenantId, string email, string passwordHash)
    {
        await SeedTenantAsync(context, tenantId, TenantKind.Customer);
        AppUser user = AppUser.CreateTrial(tenantId, email, email.ToLowerInvariant(), passwordHash, Now);
        context.AppUsers.Add(user);
        context.AppUsers.Add(AppUser.Create(tenantId, $"inactive-{email}", $"inactive-{email.ToLowerInvariant()}", passwordHash, UserRole.Customer, false, null, false, Now));
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task SeedTenantAsync(BplaboralDbContext context, long tenantId, TenantKind kind)
    {
        if (await context.Tenants.IgnoreQueryFilters().AnyAsync(tenant => tenant.Id == tenantId))
        {
            return;
        }

        Tenant tenant = kind == TenantKind.Customer
            ? Tenant.CreateCustomer(tenantId, $"Cliente sintético {tenantId}")
            : Tenant.CreateReferenceTest(tenantId, $"Referencia sintética {tenantId}");
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}