using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Governance guards for the two sections that deliberately have no <c>/api/v1</c> surface (F8).
/// </summary>
/// <remarks>
/// <para>
/// <strong>R-83 — reference-data administration.</strong> The four shared catalogs live on the
/// reference tenant <c>83</c>, and <c>ReferenceTenantWriteGuardMiddleware</c> refuses every
/// <c>/api/v1</c> write for tenants <c>83</c>/<c>0</c>/<c>1</c> (A-003/D-06, fail-closed). Exposing
/// that administration as a JSON command would either bypass the guard or require an approved,
/// narrowly scoped exception, which is an authorization-policy change reserved for the owner. The
/// screen therefore stays in Razor and this test fails the day somebody adds the surface without
/// that decision — a silent widening of the write blast radius is exactly what must be caught.
/// </para>
/// <para>
/// <strong>R-ACC — account changes.</strong> No profile-update or password-change use case exists;
/// a self-service credential change is security-sensitive (re-authentication, session rotation,
/// audit) and needs an approved specification. <c>/app/cuenta</c> is read-only by design.
/// </para>
/// <para>
/// These tests assert the <em>absence</em> of an endpoint on purpose. They are not a claim that the
/// features are finished: they pin the documented, owner-blocked state so it cannot drift.
/// </para>
/// </remarks>
public sealed class ApiV1GovernanceTests
{
    public static TheoryData<string> UnmappedReferenceDataPaths => new()
    {
        { "/api/v1/admin/reference-data" },
        { "/api/v1/admin/reference-catalogs" },
        { "/api/v1/reference-data" },
        { "/api/v1/catalogs/reference" },
    };

    public static TheoryData<string> UnmappedAccountPaths => new()
    {
        { "/api/v1/account/profile" },
        { "/api/v1/account/password" },
        { "/api/v1/profile" },
    };

    [Theory]
    [MemberData(nameof(UnmappedReferenceDataPaths))]
    public async Task Reference_data_administration_has_no_api_v1_surface(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        string csrf = await GetCsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage get = await client.GetAsync(path);
        HttpResponseMessage post = await client.PostAsync(path, new StringContent("{}"));

        // Not "forbidden by the guard": there is no route at all, which is the documented decision.
        Assert.True(
            get.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"GET {path} answers {get.StatusCode}; reference-data administration must stay outside /api/v1 until R-83 is approved.");
        Assert.True(
            post.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {path} answers {post.StatusCode}; a reference-data write in /api/v1 needs the R-83 owner decision.");
    }

    [Theory]
    [MemberData(nameof(UnmappedAccountPaths))]
    public async Task Account_changes_have_no_api_v1_surface(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage put = await client.PutAsync(path, new StringContent("{}"));
        HttpResponseMessage post = await client.PostAsync(path, new StringContent("{}"));

        // The account screen is read-only until R-ACC is specified and approved.
        Assert.True(
            put.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"PUT {path} answers {put.StatusCode}; a profile command needs the R-ACC specification.");
        Assert.True(
            post.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {path} answers {post.StatusCode}; a profile command needs the R-ACC specification.");
    }

    /// <summary>
    /// The Razor reference-data screen is still the only supported path, so the platform
    /// administrator keeps a working (and guarded) surface while R-83 is open.
    /// </summary>
    [Fact]
    public async Task The_reference_data_screen_remains_a_guarded_razor_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();

        using HttpClient anonymous = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/admin/referencia")).StatusCode);

        using HttpClient customer = CreateClient(factory, "customer-a");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customer.GetAsync("/admin/referencia")).StatusCode);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await System.Text.Json.JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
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