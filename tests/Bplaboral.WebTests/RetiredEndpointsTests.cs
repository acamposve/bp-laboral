using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F10 (A-004/UI-6 completed): the Razor screens and the transitional MVC/JSON controllers that
/// only served them are deleted. This file pins both halves of the resulting contract — the
/// retired pages answer one permanent redirect to their React replacement, and the retired API
/// surfaces answer nothing at all — so a reinstated route is caught instead of silently reopening
/// a write surface outside <c>/api/v1</c>.
/// </summary>
/// <remarks>
/// The retired-API probes run with an authenticated customer principal on purpose: the fallback
/// policy answers 401 to any anonymous request, mapped or not, so only a signed-in caller can tell
/// "the route is gone" (404/405) from "the route exists but denies you" (403).
/// </remarks>
public sealed class RetiredEndpointsTests
{
    private const string Principal = "customer-manager";

    /// <summary>
    /// The retired transitional APIs. They were form-encoded, outside the versioned contract and
    /// outside the reference-tenant write guard, so "gone" is the security-relevant assertion:
    /// 404 (no route) or 405 (path exists, method does not) — never 200 or 403, which would mean a
    /// live endpoint answered.
    /// </summary>
    [Theory]
    [InlineData("/api/departments/admin")]
    [InlineData("/api/departments/visible")]
    [InlineData("/api/departments/1/access/2")]
    [InlineData("/api/tenant/context")]
    [InlineData("/api/tenant/heartbeat")]
    [InlineData("/api/customer/ping")]
    [InlineData("/api/reference/ping")]
    [InlineData("/api/admin/reference-catalogs/83")]
    [InlineData("/api/reference")]
    public async Task Retired_transitional_endpoints_are_no_longer_mapped(string retiredPath)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory);

        HttpResponseMessage get = await client.GetAsync(retiredPath);
        HttpResponseMessage post = await client.PostAsync(retiredPath, new StringContent("{}"));

        foreach (HttpResponseMessage response in new[] { get, post })
        {
            Assert.True(
                response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
                $"{response.RequestMessage?.Method} {retiredPath} answers {response.StatusCode}; the endpoint was retired with its Razor screen.");
        }
    }

    /// <summary>
    /// Every retired screen keeps working for bookmarks, but as a single permanent redirect to a
    /// terminal <c>/app</c> route: no body, no query string and no Razor render.
    /// </summary>
    [Theory]
    [InlineData("/cuenta/iniciar-sesion", "/app/sesion")]
    [InlineData("/cuenta/registro", "/app/registro")]
    [InlineData("/cuenta/acceso-denegado", "/app/acceso-denegado")]
    [InlineData("/cuenta/perfil", "/app/cuenta")]
    [InlineData("/admin/referencia", "/app/referencia")]
    [InlineData("/Home/Privacy", "/app/privacidad")]
    public async Task Retired_razor_pages_redirect_permanently_to_the_react_route(string retiredPath, string reactPath)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage response = await client.GetAsync(retiredPath);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(reactPath, response.Headers.Location?.ToString());
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// A retired screen must never turn a write into a screen: the React redirect only answers GET
    /// and HEAD, so the old form actions cannot be replayed against the SPA.
    /// </summary>
    [Theory]
    [InlineData("/cuenta/iniciar-sesion")]
    [InlineData("/cuenta/perfil")]
    [InlineData("/admin/referencia")]
    public async Task Retired_screens_never_answer_a_write_with_a_redirect(string retiredPath)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory);

        HttpResponseMessage response = await client.PostAsync(
            retiredPath,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = "synthetic@example.invalid",
            }));

        Assert.True(
            response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"POST {retiredPath} answers {response.StatusCode}; a retired form action must not reach a screen.");
        Assert.Null(response.Headers.Location);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, Principal);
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