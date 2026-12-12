using System.Net;
using System.Text.Json;

using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// The R-83 exception to the A-003/D-06 fail-closed write guard, proved on the real pipeline.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ReferenceTenantWriteGuardMiddleware"/> refuses every <c>/api/v1</c> write when the
/// active tenant is <c>83</c>, <c>0</c> or <c>1</c>. R-83 (owner-approved) adds one exemption with
/// three simultaneous conditions: the exact <c>/api/v1/reference-data</c> prefix, the reference
/// tenant <c>83</c>, and a <c>PlatformAdmin</c> principal.
/// </para>
/// <para>
/// Every test here runs <em>without</em> persistence, which is what makes the matrix readable: an
/// exempted write reaches the use case and fails with 503 <c>service_unavailable</c>, while a
/// refused write stops at the guard with 403 <c>reference_tenant_read_only</c>. A 403 without that
/// code is a refusal by an earlier or later control (the tenant middleware, or the policy layer) —
/// never the exemption.
/// </para>
/// </remarks>
public sealed class ReferenceTenantWriteGuardTests
{
    private const string GuardCode = "reference_tenant_read_only";

    [Theory]
    [InlineData("reference-admin", "POST", "/api/v1/reference-data", """{"catalogType":"Sector","name":"Sintético F10","isShared":false}""")]
    [InlineData("reference-admin", "PATCH", "/api/v1/reference-data/1", """{"name":"Sintético F10"}""")]
    [InlineData("reference-admin", "POST", "/api/v1/reference-data/1/activate", "{}")]
    [InlineData("reference-admin", "POST", "/api/v1/reference-data/1/deactivate", "{}")]
    public async Task Tenant_83_platform_admin_passes_the_guard_on_the_reference_data_path(
        string principal,
        string method,
        string path,
        string json)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, principal);

        HttpResponseMessage response = await SendAsync(client, method, path, json);

        // The write is not refused: it reaches the use case, which fails closed because this host
        // has no persistence. 503 here is the proof that the guard let it through.
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/v1/reference-data")]
    [InlineData("PATCH", "/api/v1/reference-data/1")]
    [InlineData("POST", "/api/v1/reference-data/1/deactivate")]
    public async Task Tenant_0_and_1_stay_read_only_even_for_a_platform_admin(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();

        foreach (string principal in new[] { "reference-zero-admin", "reference-one-admin" })
        {
            using HttpClient client = CreateClient(factory, principal);

            HttpResponseMessage response = await SendAsync(client, method, path);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            using JsonDocument problem = await ReadJsonAsync(response);
            Assert.Equal(GuardCode, problem.RootElement.GetProperty("code").GetString());
        }
    }

    /// <summary>
    /// The exemption is path-scoped: the same tenant-83 platform administrator keeps being refused
    /// on every other <c>/api/v1</c> write, so R-83 did not widen the write blast radius.
    /// </summary>
    [Theory]
    [InlineData("POST", "/api/v1/imports/slice2")]
    [InlineData("POST", "/api/v1/imports/benefits")]
    [InlineData("POST", "/api/v1/commands/departments")]
    public async Task Tenant_83_platform_admin_is_still_refused_on_every_other_write(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await SendAsync(client, method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.Equal(GuardCode, problem.RootElement.GetProperty("code").GetString());
    }

    /// <summary>
    /// A reference principal without the platform-administrator role is refused before the guard
    /// (by the tenant middleware), so it can never reach the exempted surface either.
    /// </summary>
    [Fact]
    public async Task Tenant_83_without_the_platform_role_cannot_write()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-user");

        // No antiforgery token on purpose: the refusal this test pins happens before the CSRF
        // filter (the principal cannot even obtain a token), so fetching one would only add noise.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/reference-data")
        {
            Content = new StringContent(
                """{"catalogType":"Sector","name":"Sintético F10","isShared":false}""",
                System.Text.Encoding.UTF8,
                "application/json"),
        };
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.False(
            problem.RootElement.TryGetProperty("code", out JsonElement code) && code.GetString() == GuardCode,
            "A reference principal without the platform role must be refused before the R-83 exemption.");
    }

    /// <summary>
    /// An ordinary customer tenant is not a reference tenant, so the guard lets the write through
    /// and the platform-administrator policy is what refuses it: 403 without the guard code.
    /// </summary>
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Customer_tenant_is_refused_by_the_policy_not_by_the_guard(string method)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await SendAsync(client, method, "/api/v1/reference-data");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using JsonDocument problem = await ReadJsonAsync(response);
        Assert.False(
            problem.RootElement.TryGetProperty("code", out JsonElement code) && code.GetString() == GuardCode,
            "A customer tenant must be refused by ReferenceData policy, not by the reference-tenant guard.");
    }

    /// <summary>
    /// The personal credential commands are excluded from the guard on purpose: the only
    /// administrator of the shared catalogs lives in tenant <c>83</c> and must be able to rotate
    /// their own password.
    /// </summary>
    [Fact]
    public async Task Tenant_83_platform_admin_can_reach_its_own_account_write()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await SendAsync(
            client,
            "POST",
            "/api/v1/account/password",
            """{"currentPassword":"Sintetica-Actual-2026!","newPassword":"Sintetica-Nueva-2026!"}""");

        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    /// <summary>
    /// Reads were never guarded, so the reference administrator can still read the shared catalog;
    /// the 503 proves the request crossed the guard and the policy layer.
    /// </summary>
    [Fact]
    public async Task Tenant_83_platform_admin_can_read_the_reference_data()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await client.GetAsync("/api/v1/reference-data");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    /// <summary>Anonymous writes are refused by default-deny, not by the guard.</summary>
    [Fact]
    public async Task Anonymous_write_is_unauthorized()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await SendAsync(client, "POST", "/api/v1/reference-data");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>
    /// Sends a write the way the SPA would: with a fresh antiforgery token. Without the token the
    /// global CSRF filter answers 400 before the guard is consulted, so the probe would not say
    /// anything about the guard itself.
    /// </summary>
    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string method,
        string path,
        string json = "{}")
    {
        string token = await GetCsrfTokenAsync(client);
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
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
}