using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Benefits coverage after the Razor retirement (A-004/UI-6): the benefit matrix is the React
/// operations screen, its old URL answers a permanent redirect with no content, the /api/v1
/// benefits read fails closed without a database and the benefit mutation requires antiforgery.
/// </summary>
public sealed class BenefitsEndpointTests
{
    [Fact]
    public async Task Benefits_matrix_redirects_permanently_to_the_react_benefits_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage response = await client.GetAsync("/beneficios/matriz");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/app/beneficios", response.Headers.Location?.ToString());
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Benefits_read_fails_closed_without_database()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/v1/benefits")).StatusCode);
    }

    [Fact]
    public async Task Benefit_levels_read_requires_a_session()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/benefit-levels");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Benefit_levels_read_is_forbidden_without_benefits_read_permission()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-noexports");

        HttpResponseMessage response = await client.GetAsync("/api/v1/benefit-levels");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/api/v1/benefits",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["periodId"] = "1",
                ["name"] = "Seguro sintético",
                ["amount"] = "100",
                ["headcount"] = "1",
                ["frequency"] = "Annual",
                ["kind"] = "Fixed",
                ["budget"] = "100",
            }));

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without antiforgery token: {response.StatusCode}");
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