using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F7: the form-encoded <c>/api/documents</c>, <c>/api/glossary</c>, <c>/api/links</c> and
/// <c>/api/catalogs/shared</c> controllers were duplicate write/read surfaces outside
/// <c>/api/v1</c>; their last consumers were the Razor screens retired in F6/F7. They are gone, so
/// the only catalog surface left is the versioned JSON API, which keeps the reference-tenant write
/// guard, the antiforgery header and the sanitized <c>ProblemDetails</c> contract in one place.
/// </summary>
public sealed class ContentEndpointTests
{
    [Theory]
    [InlineData("/api/documents")]
    [InlineData("/api/glossary")]
    [InlineData("/api/links")]
    [InlineData("/api/catalogs/shared")]
    public async Task The_form_encoded_catalog_apis_no_longer_exist(string retiredPath)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage get = await client.GetAsync(retiredPath);
        Assert.True(
            get.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"GET {retiredPath} still answers: {get.StatusCode}");

        HttpResponseMessage post = await client.PostAsync(retiredPath, new StringContent("{}"));
        Assert.True(
            post.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {retiredPath} still answers: {post.StatusCode}");
    }

    /// <summary>The versioned equivalents stay reachable and keep their fail-closed behaviour.</summary>
    [Theory]
    [InlineData("/api/v1/catalogs/documents")]
    [InlineData("/api/v1/catalogs/glossary")]
    [InlineData("/api/v1/catalogs/links")]
    [InlineData("/api/v1/catalogs/shared")]
    public async Task The_versioned_catalog_reads_require_a_session(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/catalogs/documents")]
    [InlineData("/api/v1/catalogs/glossary")]
    [InlineData("/api/v1/catalogs/links")]
    [InlineData("/api/v1/catalogs/shared")]
    public async Task The_versioned_catalog_reads_fail_closed_without_persistence(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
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