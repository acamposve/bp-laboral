using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Bplaboral.WebTests;

public sealed class HealthEndpointTests
{
    [Fact]
    public async Task Alive_IsProcessLivenessOnly()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("alive", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connection", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("schema", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Health_IsReadyAndDoesNotLeakDetails()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ready", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connection", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("schema", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Health_ReturnsServiceUnavailableWhenReadinessCheckFails()
    {
        using var factory = new FailingReadinessFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage alive = await client.GetAsync("/alive");
        HttpResponseMessage health = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
        string body = await health.Content.ReadAsStringAsync();
        Assert.Contains("not_ready", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("failing", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CorrelationId_IsPropagatedWhenSafe()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/alive");
        request.Headers.Add("X-Correlation-ID", "fixture-correlation-001");

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal("fixture-correlation-001", response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task CorrelationId_IsGeneratedWhenUnsafe()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/alive");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", "unsafe header with spaces");

        HttpResponseMessage response = await client.SendAsync(request);

        string correlationId = response.Headers.GetValues("X-Correlation-ID").Single();
        Assert.NotEqual("unsafe header with spaces", correlationId, StringComparer.Ordinal);
        Assert.Matches("^[A-Za-z0-9._-]{1,64}$", correlationId);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    private sealed class FailingReadinessFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services =>
            {
                services.AddHealthChecks().AddCheck("failing", () => HealthCheckResult.Unhealthy());
            });
        }
    }
}