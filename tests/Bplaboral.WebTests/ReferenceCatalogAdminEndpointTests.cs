using System.Net;
using System.Text.Json;

using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// R-83 reference-data administration over real HTTP against real PostgreSQL: the shared catalogs
/// of tenant <c>83</c> are listed, created, renamed, activated and deactivated through
/// <c>/api/v1/reference-data</c>, and every refusal keeps the Spanish <c>ProblemDetails</c> code
/// contract. The write-guard matrix lives in <see cref="ReferenceTenantWriteGuardTests"/>.
/// </summary>
/// <remarks>
/// <para>
/// The tenant is a server constant, so the positive paths use the reference administrator
/// (tenant <c>83</c> plus the platform-administrator role) and the assertions read the row back
/// from the ephemeral database, including its <c>TenantId</c>: a client cannot address another
/// tenant's catalog because the request model has no tenant field.
/// </para>
/// <para>
/// Assigned to <see cref="EnvironmentMutationCollection"/> because the composition root reads
/// <c>ConnectionStrings__Default</c> from the process environment while the host is built.
/// </para>
/// </remarks>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ReferenceCatalogAdminEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";
    private const string Path = "/api/v1/reference-data";

    [Fact]
    public async Task List_requires_authentication()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(Path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_list_reference_catalogs()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await client.GetAsync(Path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// The policy already passed (the caller is the reference administrator), so the 503 is the
    /// documented fail-closed answer of a host without persistence — never an empty 200 list.
    /// </summary>
    [Fact]
    public async Task List_fails_closed_without_persistence()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await client.GetAsync(Path);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.Equal("service_unavailable", problem.RootElement.GetProperty("code").GetString());
    }

    [SkippableFact]
    public async Task Create_list_rename_and_toggle_the_shared_catalog()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage created = await SendAsync(
            client,
            HttpMethod.Post,
            Path,
            new { catalogType = "Sector", name = "Sector sintético R-83", isShared = true },
            csrf);
        using JsonDocument createdBody = await ReadJsonAsync(created);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        long itemId = createdBody.RootElement.GetProperty("id").GetInt64();
        Assert.Equal("Sector", createdBody.RootElement.GetProperty("catalogType").GetString());
        Assert.True(createdBody.RootElement.GetProperty("isShared").GetBoolean());
        Assert.True(createdBody.RootElement.GetProperty("isActive").GetBoolean());
        Assert.Equal($"{Path}/{itemId}", created.Headers.Location?.ToString());

        // The row belongs to the fixed reference tenant, not to the caller's idea of one.
        await using (BplaboralDbContext context = database.CreateContext())
        {
            CatalogItem stored = await context.CatalogItems
                .IgnoreQueryFilters()
                .SingleAsync(item => item.Id == itemId);
            Assert.Equal(83, stored.TenantId);
            Assert.Equal(CatalogType.Sector, stored.CatalogType);
        }

        HttpResponseMessage listed = await client.GetAsync($"{Path}?type=Sector");
        using JsonDocument listBody = await ReadJsonAsync(listed);
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Contains(
            listBody.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt64() == itemId);

        HttpResponseMessage renamed = await SendAsync(
            client,
            HttpMethod.Patch,
            $"{Path}/{itemId}",
            new { name = "Sector sintético renombrado" },
            csrf);
        using JsonDocument renamedBody = await ReadJsonAsync(renamed);
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(
            "Sector sintético renombrado",
            renamedBody.RootElement.GetProperty("name").GetString());

        HttpResponseMessage deactivated = await SendAsync(
            client,
            HttpMethod.Post,
            $"{Path}/{itemId}/deactivate",
            new { },
            csrf);
        using JsonDocument deactivatedBody = await ReadJsonAsync(deactivated);
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False(deactivatedBody.RootElement.GetProperty("isActive").GetBoolean());

        HttpResponseMessage activated = await SendAsync(
            client,
            HttpMethod.Post,
            $"{Path}/{itemId}/activate",
            new { },
            csrf);
        using JsonDocument activatedBody = await ReadJsonAsync(activated);
        Assert.Equal(HttpStatusCode.OK, activated.StatusCode);
        Assert.True(activatedBody.RootElement.GetProperty("isActive").GetBoolean());
    }

    [SkippableFact]
    public async Task Every_invalid_command_answers_its_documented_problem_code()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");
        string csrf = await GetCsrfTokenAsync(client);

        // An unknown catalog type never reaches the use case: the server owns the enum.
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Post, Path, new { catalogType = "Inventado", name = "Sintético", isShared = true }, csrf),
            HttpStatusCode.BadRequest,
            "reference_catalog_invalid_type");
        await AssertProblemAsync(
            await client.GetAsync($"{Path}?type=Inventado"),
            HttpStatusCode.BadRequest,
            "reference_catalog_invalid_type");

        // Empty and over-long names are rejected by the use case.
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Post, Path, new { catalogType = "Sector", name = "   ", isShared = true }, csrf),
            HttpStatusCode.BadRequest,
            "reference_catalog_invalid_name");
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Patch, $"{Path}/1", new { name = "   " }, csrf),
            HttpStatusCode.BadRequest,
            "reference_catalog_invalid_name");

        // A second row with the same type and name is a conflict, compared case-insensitively.
        HttpResponseMessage first = await SendAsync(
            client,
            HttpMethod.Post,
            Path,
            new { catalogType = "Competency", name = "Competencia sintética", isShared = true },
            csrf);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Post, Path, new { catalogType = "Competency", name = "competencia sintética", isShared = true }, csrf),
            HttpStatusCode.Conflict,
            "reference_catalog_duplicate");

        // Unknown identifiers answer 404 for rename and both toggles.
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Patch, $"{Path}/987654", new { name = "Inexistente" }, csrf),
            HttpStatusCode.NotFound,
            "reference_catalog_not_found");
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Post, $"{Path}/987654/activate", new { }, csrf),
            HttpStatusCode.NotFound,
            "reference_catalog_not_found");
        await AssertProblemAsync(
            await SendAsync(client, HttpMethod.Post, $"{Path}/987654/deactivate", new { }, csrf),
            HttpStatusCode.NotFound,
            "reference_catalog_not_found");
    }

    [SkippableFact]
    public async Task Every_mutation_requires_the_antiforgery_header()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await SendAsync(client, HttpMethod.Post, Path, new { catalogType = "Sector", name = "Sin CSRF", isShared = true }, csrf: null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await SendAsync(client, HttpMethod.Patch, $"{Path}/1", new { name = "Sin CSRF" }, csrf: null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await SendAsync(client, HttpMethod.Post, $"{Path}/1/activate", new { }, csrf: null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await SendAsync(client, HttpMethod.Post, $"{Path}/1/deactivate", new { }, csrf: null)).StatusCode);

        // None of the refused writes created a row.
        await using BplaboralDbContext context = database.CreateContext();
        Assert.Equal(0, await context.CatalogItems.IgnoreQueryFilters().CountAsync());
    }

    // ---------------------------------------------------------------- helpers

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.Equal(expectedCode, problem.RootElement.GetProperty("code").GetString());
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        object body,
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
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia sintética R-83"));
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