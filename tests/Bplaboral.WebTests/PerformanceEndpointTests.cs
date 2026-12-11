using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>Performance evaluations are explicitly policied and mutations require antiforgery.</summary>
public sealed class PerformanceEndpointTests
{
    [Fact]
    public async Task Evaluations_require_authentication()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/desempeno/evaluaciones")).StatusCode);
    }

    [Fact]
    public async Task Evaluations_fail_closed_without_database()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/desempeno/evaluaciones")).StatusCode);
    }

    [Fact]
    public async Task Create_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/desempeno/evaluaciones/nueva",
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

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Finalize_without_antiforgery_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/desempeno/evaluaciones/1/finalizar",
            new FormUrlEncodedContent(new Dictionary<string, string>()));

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