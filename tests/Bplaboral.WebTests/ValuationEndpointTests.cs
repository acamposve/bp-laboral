using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Valuation and salary-band coverage after the Razor retirement (A-004/UI-6): both screens are
/// React routes, the retired URLs answer one permanent redirect with no content, and since F5 the
/// valuation write and the salary-band parameters are both <c>/api/v1</c> commands — no Razor form
/// action remains. Synthetic hosts only.
/// </summary>
public sealed class ValuationEndpointTests
{
    [Fact]
    public async Task Valuation_and_bands_screens_redirect_permanently_to_the_react_routes()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage valuation = await client.GetAsync("/valoracion");
        Assert.Equal(HttpStatusCode.MovedPermanently, valuation.StatusCode);
        Assert.Equal("/app/valoracion", valuation.Headers.Location?.ToString());
        Assert.Empty(await valuation.Content.ReadAsStringAsync());

        HttpResponseMessage bands = await client.GetAsync("/bandas/Workshop");
        Assert.Equal(HttpStatusCode.MovedPermanently, bands.StatusCode);
        Assert.Equal("/app/bandas", bands.Headers.Location?.ToString());
        Assert.Empty(await bands.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Detailed_valuation_post_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/api/v1/valuations/1/detailed",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["acreditacion"] = "false" }));

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without antiforgery token: {response.StatusCode}");
    }

    [Fact]
    public async Task Salary_band_parameters_post_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        // F5 moved the parameter form to POST /api/v1/salary-bands/{category}; the retired Razor
        // action is gone, so the antiforgery requirement is the JSON API's own.
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/salary-bands/1",
            new
            {
                minimumSalary = 1000m,
                growthRate = 0.5m,
                progressionRate = 0.9m,
                annualMinimumSalary = 12000m,
                annualGrowthRate = 0.5m,
                annualProgressionRate = 0.9m,
            });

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