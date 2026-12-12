using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Results coverage after the Razor retirement (A-004/UI-6): the results screens are the React
/// results screen and their old URLs answer one permanent redirect with no content; the
/// /api/v1 results read fails closed without a database; the sales/budget input — which still has
/// no API command — keeps its antiforgery-protected form action.
/// </summary>
public sealed class ResultsEndpointTests
{
    [Fact]
    public async Task Results_screens_redirect_permanently_to_the_react_results_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage index = await client.GetAsync("/resultados");
        Assert.Equal(HttpStatusCode.MovedPermanently, index.StatusCode);
        Assert.Equal("/app/resultados", index.Headers.Location?.ToString());
        Assert.Empty(await index.Content.ReadAsStringAsync());

        HttpResponseMessage show = await client.GetAsync("/resultados/1");
        Assert.Equal(HttpStatusCode.MovedPermanently, show.StatusCode);
        Assert.Equal("/app/resultados", show.Headers.Location?.ToString());
        Assert.Empty(await show.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Results_read_fails_closed_without_database()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/api/v1/results/1");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Inputs_without_antiforgery_are_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/resultados/1/ventas-presupuesto",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["sales"] = "1000",
                ["budget"] = "500",
            }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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