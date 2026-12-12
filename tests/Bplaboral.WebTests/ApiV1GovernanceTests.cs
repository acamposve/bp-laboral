using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Governance guards for the two sections that used to have no <c>/api/v1</c> surface: R-83
/// (reference-data administration) and R-ACC (self-service account changes).
/// </summary>
/// <remarks>
/// <para>
/// Both decisions were approved and the screens retired, so this file inverted its former
/// assertion: it used to pin the <em>absence</em> of the endpoints, and it now pins their
/// <em>guardrails</em> — the two are <c>PlatformAdminOnly</c>/policy-gated, every mutation needs
/// the antiforgery header, the retired transitional paths stay gone, and nothing outside these two
/// prefixes became reachable from a reference tenant (that matrix lives in
/// <see cref="ReferenceTenantWriteGuardTests"/>).
/// </para>
/// </remarks>
public sealed class ApiV1GovernanceTests
{
    /// <summary>
    /// Formerly "unmapped" paths. Only <c>/api/v1/reference-data</c> is the approved surface: the
    /// alternative spellings must stay unmapped so the administration exists in exactly one place.
    /// </summary>
    public static TheoryData<string> UnapprovedReferenceDataPaths => new()
    {
        { "/api/v1/admin/reference-data" },
        { "/api/v1/admin/reference-catalogs" },
        { "/api/v1/catalogs/reference" },
    };

    public static TheoryData<string> UnapprovedAccountPaths => new()
    {
        { "/api/v1/profile" },
        { "/api/v1/account/password/change" },
        { "/api/v1/account/email/change" },
    };

    [Theory]
    [MemberData(nameof(UnapprovedReferenceDataPaths))]
    public async Task Reference_data_administration_exists_only_at_the_approved_path(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        await AttachCsrfAsync(client);

        HttpResponseMessage get = await client.GetAsync(path);
        HttpResponseMessage post = await client.PostAsync(path, new StringContent("{}"));

        Assert.True(
            get.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"GET {path} answers {get.StatusCode}; the only approved surface is /api/v1/reference-data.");
        Assert.True(
            post.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {path} answers {post.StatusCode}; the only approved surface is /api/v1/reference-data.");
    }

    [Theory]
    [MemberData(nameof(UnapprovedAccountPaths))]
    public async Task Account_changes_exist_only_at_the_approved_paths(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        await AttachCsrfAsync(client);

        HttpResponseMessage put = await client.PutAsync(path, new StringContent("{}"));
        HttpResponseMessage post = await client.PostAsync(path, new StringContent("{}"));

        Assert.True(
            put.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"PUT {path} answers {put.StatusCode}; account changes live at /api/v1/account/email and /api/v1/account/password.");
        Assert.True(
            post.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {path} answers {post.StatusCode}; account changes live at /api/v1/account/email and /api/v1/account/password.");
    }

    /// <summary>
    /// R-83: the administration is <c>PlatformAdminOnly</c>. A customer manager carries every
    /// customer policy, so only the policy layer — not a missing permission — can refuse it.
    /// </summary>
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Reference_data_administration_refuses_a_customer_manager(string method)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        await AttachCsrfAsync(client);

        HttpResponseMessage response = await SendAsync(client, method, "/api/v1/reference-data", "{}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// R-ACC: the credential commands require <c>Profile.Update</c>, which a read-only principal
    /// does not hold, and they are mutations, so both controls are asserted independently.
    /// </summary>
    [Fact]
    public async Task Account_credential_commands_require_the_update_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient readOnly = CreateClient(factory, "customer-readonly");
        await AttachCsrfAsync(readOnly);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readOnly.PutAsync("/api/v1/account/email", Json("{}"))).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readOnly.PostAsync("/api/v1/account/password", Json("{}"))).StatusCode);
    }

    [Theory]
    [InlineData("PUT", "/api/v1/account/email")]
    [InlineData("POST", "/api/v1/account/password")]
    public async Task Account_credential_commands_require_the_antiforgery_header(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");

        // No CSRF token was requested, so no X-CSRF-TOKEN header is sent.
        HttpResponseMessage response = await SendAsync(client, method, path, "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reference_data_mutations_require_the_antiforgery_header()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        // Tenant 83 + PlatformAdmin passes the R-83 guard, so the rejection can only be the
        // antiforgery filter: the guard exemption never implies an unprotected write.
        HttpResponseMessage response = await SendAsync(client, "POST", "/api/v1/reference-data", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// UI-6: the Razor reference-data screen that used to be the only supported path is retired and
    /// answers a permanent redirect, so the JSON command is the only administration surface left.
    /// </summary>
    [Fact]
    public async Task The_reference_data_screen_is_retired_in_favour_of_the_api()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient anonymous = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage redirect = await anonymous.GetAsync("/admin/referencia");

        Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
        Assert.Equal("/app/referencia", redirect.Headers.Location?.ToString());

        using HttpClient customer = CreateClient(factory, "customer-a");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await customer.GetAsync("/api/v1/reference-data")).StatusCode);
    }

    private static StringContent Json(string body) => new(body, System.Text.Encoding.UTF8, "application/json");

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string method,
        string path,
        string body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = Json(body) };
        return await client.SendAsync(request);
    }

    private static async Task AttachCsrfAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!);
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