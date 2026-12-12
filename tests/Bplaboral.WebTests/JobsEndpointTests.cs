using System.Net;
using System.Text;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// S2 jobs coverage after the Razor retirement (A-004/UI-6). The Razor job list is gone; its
/// legacy path is owned by the approved catalogue row R-047, which maps the category query to the
/// React structure screen and rejects an unknown category. The write surface moved to
/// /api/v1/jobs with Jobs.Manage and antiforgery. Synthetic hosts only.
/// </summary>
public sealed class JobsEndpointTests
{
    [Fact]
    public async Task Legacy_cargos_route_lands_on_the_react_structure_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        // R-047 requires authentication, so the compatibility redirect is only reached with a
        // signed-in principal; an anonymous request keeps answering 401 (asserted here).
        using HttpClient anonymous = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/cargos?ca=1")).StatusCode);

        using HttpClient client = CreateClient(factory, "customer-manager");
        HttpResponseMessage response = await client.GetAsync("/cargos?ca=1");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/app/estructura?categoria=administrativo", response.Headers.Location?.ToString());
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Legacy_cargos_route_rejects_an_unknown_category()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await client.GetAsync("/cargos?ca=3");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Create_without_antiforgery_token_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpRequestMessage request = new(HttpMethod.Post, "/api/v1/jobs")
        {
            Content = new StringContent(
                "{\"departmentId\":1,\"name\":\"Cargo sintético\"}",
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Add("X-Test-Principal", "customer-a");
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without antiforgery token: {response.StatusCode}");
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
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