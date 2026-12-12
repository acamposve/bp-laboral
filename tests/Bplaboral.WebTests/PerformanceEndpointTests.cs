using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// Performance coverage after the Razor retirement (A-004/UI-6): the evaluations screens are the
/// React operations screen, their old URLs answer one permanent redirect with no content, the
/// /api/v1 performance read fails closed without a database and create/finalize require
/// antiforgery. Synthetic hosts only.
/// </summary>
public sealed class PerformanceEndpointTests
{
    [Fact]
    public async Task Evaluation_screens_redirect_permanently_to_the_react_performance_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage index = await client.GetAsync("/desempeno/evaluaciones");
        Assert.Equal(HttpStatusCode.MovedPermanently, index.StatusCode);
        Assert.Equal("/app/desempeno", index.Headers.Location?.ToString());
        Assert.Empty(await index.Content.ReadAsStringAsync());

        HttpResponseMessage detail = await client.GetAsync("/desempeno/evaluaciones/1");
        Assert.Equal(HttpStatusCode.MovedPermanently, detail.StatusCode);
        Assert.Equal("/app/desempeno", detail.Headers.Location?.ToString());
        Assert.Empty(await detail.Content.ReadAsStringAsync());

        HttpResponseMessage create = await client.GetAsync("/desempeno/evaluaciones/nueva");
        Assert.Equal(HttpStatusCode.MovedPermanently, create.StatusCode);
        Assert.Equal("/app/desempeno", create.Headers.Location?.ToString());
        Assert.Empty(await create.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Performance_read_fails_closed_without_database()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/v1/performance")).StatusCode);
    }

    [Fact]
    public async Task Create_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/api/v1/performance",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["periodId"] = "1",
                ["payrollEntryId"] = "1",
                ["objectiveName"] = "Objetivo sintético",
                ["objectiveWeight"] = "200",
                ["taskDescriptions"] = "Tarea 1",
                ["competencyName"] = "Competencia sintética",
                ["competencyWeight"] = "200",
            }));

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without antiforgery token: {response.StatusCode}");
    }

    [Fact]
    public async Task Finalize_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/api/v1/performance/1/finalize",
            new FormUrlEncodedContent(new Dictionary<string, string>()));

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