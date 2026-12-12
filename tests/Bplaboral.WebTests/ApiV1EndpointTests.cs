using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>F2 /api/v1 session contract: default-deny, CSRF and server-resolved tenant context.</summary>
public sealed class ApiV1EndpointTests
{
    [Fact]
    public async Task Session_and_signout_are_default_denied()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/session")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/v1/auth/sign-out", null)).StatusCode);
    }

    [Fact]
    public async Task Customer_session_exposes_server_resolved_tenant_and_permissions()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/api/v1/session");
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(10, json.RootElement.GetProperty("tenant").GetProperty("tenantId").GetInt64());
        Assert.Equal("Customer", json.RootElement.GetProperty("tenant").GetProperty("kind").GetString());
        Assert.False(json.RootElement.GetProperty("tenant").GetProperty("isReadOnly").GetBoolean());
        Assert.Contains(
            json.RootElement.GetProperty("permissions").EnumerateArray().Select(item => item.GetString()),
            value => value == "Companies.Read");
    }

    [Fact]
    public async Task Reference_admin_gets_read_only_reference_context()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await client.GetAsync("/api/v1/session");
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(83, json.RootElement.GetProperty("tenant").GetProperty("tenantId").GetInt64());
        Assert.True(json.RootElement.GetProperty("tenant").GetProperty("isReference").GetBoolean());
        Assert.True(json.RootElement.GetProperty("tenant").GetProperty("isReadOnly").GetBoolean());
    }

    [Fact]
    public async Task Reference_non_admin_is_forbidden_by_tenant_middleware()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-user");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/session")).StatusCode);
    }

    [Fact]
    public async Task Csrf_is_public_but_mutations_require_it()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/csrf")).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/v1/auth/sign-in", new { email = "synthetic@example.invalid", password = "Synthetic-Pass-123!" })).StatusCode);
    }

    [Fact]
    public async Task Signout_without_csrf_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/v1/auth/sign-out", null)).StatusCode);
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