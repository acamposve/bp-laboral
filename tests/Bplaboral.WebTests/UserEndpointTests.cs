using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// User administration after F6. The tenant user list and its mutations moved from the
/// form-encoded <c>/api/users</c> controller to explicit <c>/api/v1</c> commands with sanitized
/// <c>ProblemDetails</c>; the retired routes must not answer at all. The 401/403/CSRF matrix for
/// every mutation lives in <see cref="ApiV1CommandEndpointTests"/>.
/// </summary>
public sealed class UserEndpointTests
{
    [Fact]
    public async Task The_retired_form_api_no_longer_exists()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        Assert.True(
            (await client.GetAsync("/api/users")).StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            "GET /api/users still answers; the form-based user API must be gone.");
        Assert.True(
            (await client.PostAsJsonAsync("/api/users", new { email = "synthetic@example.invalid" })).StatusCode
                is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            "POST /api/users still answers; the form-based user API must be gone.");
    }

    [Fact]
    public async Task The_user_list_requires_authentication()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_user_list_fails_closed_without_database()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    /// <summary>
    /// A user-administration write must reach its own policy before any use case: a principal with
    /// read-only grants is refused, and the refusal is a sanitized problem document.
    /// </summary>
    [Fact]
    public async Task Creating_a_user_is_default_denied_without_the_create_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
        {
            Content = JsonContent.Create(new
            {
                email = "synthetic@example.invalid",
                role = 2,
                password = "Synthetic-Pass-123!",
            }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("synthetic@example.invalid", await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await System.Text.Json.JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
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