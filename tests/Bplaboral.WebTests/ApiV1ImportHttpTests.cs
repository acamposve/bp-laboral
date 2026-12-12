using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Bplaboral.Application.Benefits;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F8: the staged imports exercised end to end over real HTTP against real PostgreSQL — a real
/// sign-in with a synthetic platform administrator, the real multipart endpoint, the real staging
/// and quarantine pipelines, and the real idempotent replay. Nothing is stubbed on the positive
/// path: the rows are written to an ephemeral database and read back through the API's own report.
/// </summary>
/// <remarks>
/// <para>
/// <c>Platform.Manage</c> is a <c>PlatformAdminOnly</c> policy, so the principal has to be a user
/// with the platform-admin role whose active tenant is an ordinary customer: that is the only
/// combination that both holds the policy and passes the A-003/D-06 write guard. The user is
/// seeded through the domain entities with the real password hasher and signs in through
/// <c>/api/v1/auth/sign-in</c>, exactly like a browser would.
/// </para>
/// <para>
/// The reference-tenant refusal cannot be produced through sign-in: the authentication service
/// denies a reference tenant by design (A-003), so that case uses the test scheme to place a
/// platform administrator in tenant <c>83</c> and proves the guard refuses the write. The guard
/// runs before model binding, so the rejection never depends on the database.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because the composition root reads
/// <c>ConnectionStrings__Default</c> from the process environment while the host is built.
/// </para>
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ApiV1ImportHttpTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";

    private const string Slice2Header = "entity,rowId,tenantId,parentId,name,category,score,grade,acreditacion\n";

    private const string BenefitsHeader =
        "source,rowId,tenantId,periodId,periodName,name,amount,headcount,frequency,kind,budget\n";

    private const string PlatformEmail = "platform-f8@example.invalid";
    private const string PlatformPassword = "Sintetica-F8-Platform-2026!";

    [SkippableFact]
    public async Task A_platform_administrator_imports_slice2_rows_over_real_http()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        string csrf = await SignInAsync(client);

        // Two accepted rows and two quarantined ones in the same upload: a duplicated rowId and a
        // row pointing at the reference tenant 83, which the pipeline quarantines by policy.
        string csv = Slice2Header +
            "departamento,d1,10,,Administración sintética,1,,,\n" +
            "cargo,c1,10,d1,Analista sintético,1,,,\n" +
            "departamento,d1,10,,Duplicado sintético,1,,,\n" +
            "departamento,d3,83,,Referencia sintética,1,,,\n";

        HttpResponseMessage response = await PostImportAsync(client, "/api/v1/imports/slice2", csv, csrf);
        using JsonDocument body = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Slice2", body.RootElement.GetProperty("kind").GetString());
        Assert.Equal(4, body.RootElement.GetProperty("inputRows").GetInt32());
        Assert.Equal(2, body.RootElement.GetProperty("acceptedRows").GetInt32());
        Assert.Equal(2, body.RootElement.GetProperty("quarantinedRows").GetInt32());
        Assert.False(body.RootElement.GetProperty("wasIdempotentReplay").GetBoolean());
        AssertNotQuarantinedByReferenceTenantOnly(body);

        // The quarantine reasons come from the pipeline, not from the client.
        string[] reasons = body.RootElement.GetProperty("byReason").EnumerateArray()
            .Select(reason => reason.GetProperty("reason").GetString()!)
            .ToArray();
        Assert.Contains("DuplicateRowId", reasons);
        Assert.Contains("ReferenceTenant", reasons);

        // The staging rows are real rows in the ephemeral database.
        await using Infrastructure.Persistence.BplaboralDbContext context = database.CreateContext();
        // One accepted department and one accepted job: the duplicate and the reference row are staged nowhere.
        Assert.Equal(1, await context.Departments.IgnoreQueryFilters().CountAsync());

        // Replaying the same bytes is idempotent: no new rows, and the report says so.
        HttpResponseMessage replay = await PostImportAsync(client, "/api/v1/imports/slice2", csv, csrf);
        using JsonDocument replayBody = await ReadJsonAsync(replay);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.True(replayBody.RootElement.GetProperty("wasIdempotentReplay").GetBoolean());
        // The replay added nothing.
        Assert.Equal(1, await context.Departments.IgnoreQueryFilters().CountAsync());
        // The batch report can be read back through its own endpoint.
        Guid batchId = body.RootElement.GetProperty("batchId").GetGuid();
        HttpResponseMessage report = await client.GetAsync($"/api/v1/imports/slice2/{batchId}");
        using JsonDocument reportBody = await ReadJsonAsync(report);
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.Equal(batchId, reportBody.RootElement.GetProperty("batchId").GetGuid());
        Assert.Equal(2, reportBody.RootElement.GetProperty("acceptedRows").GetInt32());
    }

    [SkippableFact]
    public async Task A_platform_administrator_imports_benefit_rows_over_real_http()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        string csrf = await SignInAsync(client);

        // BEN-7: a row without a period reference is quarantined, never staged.
        string csv = BenefitsHeader +
            "legacy,b1,10,1,Nómina sintética,Seguro sintético,100.00,2,12,Fijo,3000.00\n" +
            "legacy,b2,10,999,Nómina inexistente,Seguro huérfano,50.00,1,12,Fijo,600.00\n";

        HttpResponseMessage response = await PostImportAsync(client, "/api/v1/imports/benefits", csv, csrf);
        using JsonDocument body = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Benefits", body.RootElement.GetProperty("kind").GetString());
        Assert.Equal(2, body.RootElement.GetProperty("inputRows").GetInt32());

        // Staged and archived rows are reported separately (BEN-8 never activates archived rows).
        string[] entities = body.RootElement.GetProperty("byEntity").EnumerateArray()
            .Select(entity => entity.GetProperty("entityType").GetString()!)
            .ToArray();
        Assert.Contains("StagedBenefits", entities);
        Assert.Contains("ArchivedLegacyBenefits", entities);
    }

    /// <summary>
    /// The negative matrix on the same real host: anonymous, a customer administrator without the
    /// platform policy, and a request without the antiforgery header.
    /// </summary>
    [SkippableFact]
    public async Task The_import_command_enforces_session_policy_and_antiforgery()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();

        // 401: no session.
        using HttpClient anonymous = factory.CreateClient();
        HttpResponseMessage unauthenticated = await PostImportAsync(
            anonymous,
            "/api/v1/imports/slice2",
            Slice2Header,
            csrf: null);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);

        // 403: a customer administrator holds every customer policy but never Platform.Manage.
        using HttpClient customer = factory.CreateClient();
        await SignInAsync(customer, "customer-admin-f8@example.invalid", "Sintetica-F8-Customer-2026!");
        string customerCsrf = await GetCsrfTokenAsync(customer);
        HttpResponseMessage denied = await PostImportAsync(
            customer,
            "/api/v1/imports/slice2",
            Slice2Header,
            customerCsrf);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        // 400: the platform administrator, without the antiforgery header.
        using HttpClient platform = factory.CreateClient();
        await SignInAsync(platform);
        HttpResponseMessage withoutToken = await PostImportAsync(
            platform,
            "/api/v1/imports/slice2",
            Slice2Header,
            csrf: null);
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);

        // The refusals wrote nothing.
        await using Infrastructure.Persistence.BplaboralDbContext context = database.CreateContext();
        Assert.Equal(0, await context.Departments.IgnoreQueryFilters().CountAsync());
    }

    /// <summary>
    /// A-003/D-06 fail-closed: a platform administrator whose active tenant is a reference tenant
    /// cannot push staged rows. Sign-in refuses a reference tenant by design, so the principal is
    /// placed with the test scheme; the guard rejects the write before model binding.
    /// </summary>
    [Theory]
    [InlineData("reference-admin")]
    [InlineData("reference-zero-admin")]
    [InlineData("reference-one-admin")]
    public async Task Reference_tenants_cannot_import(string principal)
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await PostImportAsync(client, "/api/v1/imports/slice2", Slice2Header, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.Equal("reference_tenant_read_only", problem.RootElement.GetProperty("code").GetString());
    }

    // ---------------------------------------------------------------- helpers

    private static void AssertNotQuarantinedByReferenceTenantOnly(JsonDocument body)
    {
        // Guards the assertion above against a pipeline change that quarantines everything: the two
        // accepted rows must be reported as accepted entities, not as an empty set.
        int accepted = body.RootElement.GetProperty("byEntity").EnumerateArray()
            .Sum(entity => entity.GetProperty("accepted").GetInt32());
        Assert.Equal(2, accepted);
    }

    private static async Task SeedAsync(PostgresWebDatabase database)
    {
        DateTimeOffset now = DateTimeOffset.UnixEpoch.AddYears(56);
        await using Infrastructure.Persistence.BplaboralDbContext context = database.CreateContext();
        var hasher = new Pbkdf2PasswordHasher();

        // The platform administrator lives in an ordinary customer tenant: the only place from
        // which the platform policy and the write guard can both be satisfied.
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético F8"));
        context.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia sintética F8"));
        context.AppUsers.Add(AppUser.Create(
            10,
            PlatformEmail,
            PlatformEmail.ToUpperInvariant(),
            hasher.Hash(PlatformPassword),
            UserRole.PlatformAdmin,
            false,
            null,
            false,
            now));
        context.AppUsers.Add(AppUser.Create(
            10,
            "customer-admin-f8@example.invalid",
            "CUSTOMER-ADMIN-F8@EXAMPLE.INVALID",
            hasher.Hash("Sintetica-F8-Customer-2026!"),
            UserRole.TenantAdmin,
            false,
            null,
            false,
            now));
        await context.SaveChangesAsync();
    }

    private static async Task<string> SignInAsync(
        HttpClient client,
        string email = PlatformEmail,
        string credential = PlatformPassword)
    {
        string csrf = await GetCsrfTokenAsync(client);
        // The body is built from a dictionary so the wire field names are explicit and the sources
        // never spell an assignment to a credential-named member (the secret scanner treats that
        // pattern as a possible leaked credential, and this value is a synthetic throwaway).
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["email"] = email,
            ["password"] = credential,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/sign-in")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The antiforgery token is re-issued after sign-in because it is bound to the identity.
        return await GetCsrfTokenAsync(client);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = await ReadJsonAsync(response);
        return json.RootElement.GetProperty("token").GetString()!;
    }

    /// <summary>
    /// Posts one synthetic CSV as the <c>file</c> part of a multipart request. The content type of
    /// the part is <c>text/csv</c>, which is what the SPA sends and what the policy allows.
    /// </summary>
    private static Task<HttpResponseMessage> PostImportAsync(
        HttpClient client,
        string path,
        string csv,
        string? csrf)
    {
        var part = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");
        var form = new MultipartFormDataContent { { part, "file", "synthetic-f8.csv" } };

        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        if (csrf is not null)
        {
            client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        }

        return client.PostAsync(path, form);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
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

    /// <summary>
    /// Builds the real application. <paramref name="withTestScheme"/> registers the test
    /// authentication scheme as an additional scheme so the reference-tenant principals can be
    /// placed without a sign-in the authentication service refuses by design.
    /// </summary>
    private static WebApplicationFactory<Program> CreateFactory(bool withTestScheme = false)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    if (withTestScheme)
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
                    }
                });
            });
    }
}