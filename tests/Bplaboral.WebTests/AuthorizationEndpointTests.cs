using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T0-10 endpoint-level authorization on the surfaces that survive F10: default deny, an explicit
/// resource/action policy per action, the server-resolved tenant context (a client cannot choose
/// its tenant), and the antiforgery requirement on every mutation.
/// </summary>
public sealed class AuthorizationEndpointTests
{
    [Theory]
    [InlineData("/api/v1/session")]
    [InlineData("/api/v1/session/tenant")]
    [InlineData("/api/v1/account/profile")]
    [InlineData("/api/v1/reference-data")]
    public async Task Default_deny_answers_401_without_authentication(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// The same action answers differently depending on the grant: without <c>Profile.Read</c> the
    /// authorization layer refuses it (403); with the grant it reaches the use case, which fails
    /// closed with 503 because this host has no persistence configured. 503 — not 403 — is what
    /// proves the policy passed.
    /// </summary>
    [Fact]
    public async Task Profile_read_is_required_and_authorized_by_an_explicit_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();

        using HttpClient readOnly = CreateClient(factory, "customer-readonly");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await readOnly.GetAsync("/api/v1/account/profile")).StatusCode);

        using HttpClient customer = CreateClient(factory, "customer-a");
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            (await customer.GetAsync("/api/v1/account/profile")).StatusCode);
    }

    [Theory]
    [InlineData("incomplete")]
    [InlineData("reference-user")]
    public async Task Principal_without_a_usable_tenant_is_refused(string principal)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, principal);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/session")).StatusCode);
    }

    [Fact]
    public async Task Tenant_context_comes_from_the_principal_and_ignores_a_client_supplied_tenant()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/api/v1/session/tenant?tenantId=11");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(10, body.RootElement.GetProperty("tenantId").GetInt64());
        Assert.Equal("Customer", body.RootElement.GetProperty("kind").GetString());
        Assert.False(body.RootElement.GetProperty("isReadOnly").GetBoolean());
    }

    [Fact]
    public async Task Reference_tenant_context_is_marked_read_only()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await client.GetAsync("/api/v1/session/tenant");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(83, body.RootElement.GetProperty("tenantId").GetInt64());
        Assert.True(body.RootElement.GetProperty("isReference").GetBoolean());
        Assert.True(body.RootElement.GetProperty("isReadOnly").GetBoolean());
    }

    [Fact]
    public async Task State_change_without_antiforgery_token_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync("/api/v1/auth/sign-out", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }
}