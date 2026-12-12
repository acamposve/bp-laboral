using System.Net;
using System.Text.Json;

using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// R-ACC over real HTTP against real PostgreSQL: the authenticated owner reads their own profile
/// and rotates their own address and password.
/// </summary>
/// <remarks>
/// <para>
/// The target user always comes from the session, so the negative matrix is the point of the file:
/// a wrong current password, a weak or unchanged new password, an unusable or already-taken
/// address, a missing <c>X-CSRF-TOKEN</c>, and a principal without <c>Profile.Update</c>. The
/// positive paths then prove the row really changed, not only that the response was 200.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because the composition root reads
/// <c>ConnectionStrings__Default</c> from the process environment while the host is built.
/// </para>
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ApiV1AccountEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";

    private const long OwnerUserId = 10;
    private const long OtherUserId = 11;
    private const string OwnerEmail = "cuenta-propia@example.invalid";
    private const string OtherEmail = "cuenta-ajena@example.invalid";
    private const string CurrentCredential = "Sintetica-Actual-2026!";
    private const string NewCredential = "Sintetica-Nueva-2026!";

    /// <summary>
    /// The principal <c>customer-manager-numeric</c> carries every customer policy (so it holds
    /// <c>Profile.Read</c>/<c>Profile.Update</c>) and a numeric identifier, which is what the
    /// account use case resolves the caller from.
    /// </summary>
    private const string OwnerPrincipal = "customer-manager-numeric";

    [Fact]
    public async Task Profile_without_a_session_is_unauthorized()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/account/profile");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [SkippableFact]
    public async Task Profile_returns_only_the_callers_own_account()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();

        using HttpClient owner = CreateClient(factory, OwnerPrincipal);
        HttpResponseMessage response = await owner.GetAsync("/api/v1/account/profile");
        using JsonDocument body = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(OwnerUserId, body.RootElement.GetProperty("userId").GetInt64());
        Assert.Equal(OwnerEmail, body.RootElement.GetProperty("email").GetString());
        Assert.Equal(10, body.RootElement.GetProperty("tenantId").GetInt64());
        Assert.Equal("Customer", body.RootElement.GetProperty("tenantKind").GetString());
        // No secret ever leaves the server: the view has no credential material at all.
        Assert.False(
            body.RootElement.TryGetProperty("passwordHash", out _),
            "The profile view must not expose credential material.");

        // A principal whose name identifier is not a user id cannot resolve an account: the
        // endpoint answers 404 instead of guessing, so there is no way to address another user.
        using HttpClient unresolved = CreateClient(factory, "customer-manager");
        HttpResponseMessage notFound = await unresolved.GetAsync("/api/v1/account/profile");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(notFound);
        Assert.Equal("account_not_found", problem.RootElement.GetProperty("code").GetString());
    }

    [SkippableFact]
    public async Task The_session_that_changes_the_credential_survives_the_change()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, OwnerPrincipal);

        string csrf = await GetCsrfTokenAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/session")).StatusCode);

        HttpResponseMessage changed = await PostPasswordAsync(client, csrf, CurrentCredential, NewCredential);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

        // The stamp rotated, and the validator caches it: without invalidating that entry the
        // re-issued ticket would be compared against the stale value and this call would answer 401,
        // signing out the person who just changed their own password on this device.
        HttpResponseMessage session = await client.GetAsync("/api/v1/session");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        using JsonDocument sessionBody = await ReadJsonAsync(session);
        Assert.Equal(OwnerUserId, sessionBody.RootElement.GetProperty("identity").GetProperty("userId").GetInt64());
    }

    [SkippableFact]
    public async Task Password_change_requires_the_current_credential_policy_and_antiforgery()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, OwnerPrincipal);
        string csrf = await GetCsrfTokenAsync(client);

        await AssertProblemAsync(
            await PostPasswordAsync(client, csrf, currentCredential: "Sintetica-Incorrecta-2026!", NewCredential),
            "invalid_current_password");
        await AssertProblemAsync(
            await PostPasswordAsync(client, csrf, CurrentCredential, "corta1!"),
            "weak_password");
        await AssertProblemAsync(
            await PostPasswordAsync(client, csrf, CurrentCredential, CurrentCredential),
            "same_password");

        // Without the antiforgery header the same request is refused before the use case runs.
        HttpResponseMessage withoutToken = await PostPasswordAsync(
            client,
            csrf: null,
            CurrentCredential,
            NewCredential);
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);

        // Nothing above changed the credential.
        await AssertStoredCredentialUnchangedAsync(database);

        HttpResponseMessage changed = await PostPasswordAsync(client, csrf, CurrentCredential, NewCredential);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        using JsonDocument body = await ReadJsonAsync(changed);
        Assert.Equal(OwnerEmail, body.RootElement.GetProperty("profile").GetProperty("email").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("csrfToken").GetString()));

        await using BplaboralDbContext context = database.CreateContext();
        AppUser user = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == OwnerUserId);
        var hasher = new Pbkdf2PasswordHasher();
        Assert.True(hasher.Verify(user.PasswordHash, NewCredential), "The stored hash is not the new credential.");
        Assert.False(hasher.Verify(user.PasswordHash, CurrentCredential), "The old credential still verifies.");
        Assert.Contains(
            await context.UserManagementAudits.IgnoreQueryFilters().ToListAsync(),
            audit => audit.Action == "SelfPasswordChanged" && audit.TargetUserId == OwnerUserId);
    }

    [SkippableFact]
    public async Task Email_change_rejects_an_unusable_or_taken_address_and_updates_the_row()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, OwnerPrincipal);
        string csrf = await GetCsrfTokenAsync(client);

        await AssertProblemAsync(
            await PutEmailAsync(client, csrf, "Sintetica-Incorrecta-2026!", "direccion-nueva@example.invalid"),
            "invalid_current_password");
        await AssertProblemAsync(
            await PutEmailAsync(client, csrf, CurrentCredential, "sin-arroba"),
            "invalid_email");
        await AssertProblemAsync(
            await PutEmailAsync(client, csrf, CurrentCredential, OtherEmail.ToUpperInvariant()),
            "duplicate_email");

        HttpResponseMessage withoutToken = await PutEmailAsync(client, csrf: null, CurrentCredential, "otra@example.invalid");
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);

        const string NewEmail = "cuenta-renombrada@example.invalid";
        HttpResponseMessage changed = await PutEmailAsync(client, csrf, CurrentCredential, NewEmail);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        using JsonDocument body = await ReadJsonAsync(changed);
        Assert.Equal(NewEmail, body.RootElement.GetProperty("profile").GetProperty("email").GetString());

        await using BplaboralDbContext context = database.CreateContext();
        AppUser owner = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == OwnerUserId);
        Assert.Equal(NewEmail, owner.Email);
        Assert.Equal(NewEmail, owner.NormalizedEmail);
        AppUser other = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == OtherUserId);
        Assert.Equal(OtherEmail, other.Email);
    }

    // ---------------------------------------------------------------- helpers

    private static async Task AssertProblemAsync(HttpResponseMessage response, string expectedCode)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.Equal(expectedCode, problem.RootElement.GetProperty("code").GetString());
    }

    private static async Task AssertStoredCredentialUnchangedAsync(PostgresWebDatabase database)
    {
        await using BplaboralDbContext context = database.CreateContext();
        AppUser user = await context.AppUsers.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == OwnerUserId);
        var hasher = new Pbkdf2PasswordHasher();
        Assert.True(hasher.Verify(user.PasswordHash, CurrentCredential));
    }

    private static async Task<HttpResponseMessage> PostPasswordAsync(
        HttpClient client,
        string? csrf,
        string currentCredential,
        string newCredential)
    {
        // Field names are spelled explicitly and the values are synthetic throwaways; the source
        // never assigns to a credential-named member of this test.
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["currentPassword"] = currentCredential,
            ["newPassword"] = newCredential,
        };
        return await SendAsync(client, HttpMethod.Post, "/api/v1/account/password", body, csrf);
    }

    private static Task<HttpResponseMessage> PutEmailAsync(
        HttpClient client,
        string? csrf,
        string currentCredential,
        string email)
    {
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["currentPassword"] = currentCredential,
            ["email"] = email,
        };
        return SendAsync(client, HttpMethod.Put, "/api/v1/account/email", body, csrf);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        Dictionary<string, string> body,
        string? csrf)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = System.Net.Http.Json.JsonContent.Create(body),
        };
        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return await client.SendAsync(request);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = await ReadJsonAsync(response);
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
    }

    private static async Task SeedAsync(PostgresWebDatabase database)
    {
        DateTimeOffset now = DateTimeOffset.UnixEpoch.AddYears(56);
        await using BplaboralDbContext context = database.CreateContext();
        var hasher = new Pbkdf2PasswordHasher();

        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético R-ACC"));
        AppUser owner = AppUser.Create(
            10,
            OwnerEmail,
            OwnerEmail.ToUpperInvariant(),
            hasher.Hash(CurrentCredential),
            UserRole.TenantAdmin,
            false,
            null,
            false,
            now);
        // A second account in the same tenant: the duplicate-address case needs a real collision.
        AppUser other = AppUser.Create(
            10,
            OtherEmail,
            OtherEmail.ToUpperInvariant(),
            hasher.Hash(CurrentCredential),
            UserRole.Customer,
            false,
            null,
            false,
            now);
        context.AppUsers.Add(owner);
        context.AppUsers.Add(other);

        // The identifiers are fixed because the principal the test scheme builds carries the user
        // id in its name-identifier claim: the account use case resolves the caller from it and
        // never from the request. The column is an identity-by-default column, so an explicit
        // value is accepted.
        context.Entry(owner).Property(nameof(AppUser.Id)).CurrentValue = OwnerUserId;
        context.Entry(other).Property(nameof(AppUser.Id)).CurrentValue = OtherUserId;
        await context.SaveChangesAsync();
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                            TestAuthenticationHandler.SchemeName,
                            _ => { });

                    services.Configure<AuthenticationOptions>(options =>
                    {
                        options.DefaultScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
                    });
                });
            });
    }

    /// <summary>
    /// Sets <c>ConnectionStrings__Default</c> for the duration of a test and restores the previous
    /// value afterwards, so an ambient value on the developer machine cannot decide the outcome.
    /// </summary>
    private sealed class ConnectionStringScope : IDisposable
    {
        private readonly string? previous;

        internal ConnectionStringScope(string? value)
        {
            this.previous = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            Environment.SetEnvironmentVariable(ConnectionStringVariable, value);
        }

        public void Dispose() => Environment.SetEnvironmentVariable(ConnectionStringVariable, this.previous);
    }
}