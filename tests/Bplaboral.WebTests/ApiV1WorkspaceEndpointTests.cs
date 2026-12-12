using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F5 read endpoints for the company and account-administration screens. The suite pins the two
/// controls every read inherits — default-deny (401 without a session, 403 without the section's
/// read policy) — and the fail-closed 503 that replaces a 500 when persistence is absent. Only
/// synthetic principals are used.
/// </summary>
public sealed class ApiV1WorkspaceEndpointTests
{
    /// <summary>Every read in <c>ApiV1WorkspaceController</c>.</summary>
    public static TheoryData<string> Reads => new()
    {
        { "/api/v1/company" },
        { "/api/v1/users" },
    };

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Reads_require_a_session(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Reads_are_default_denied_without_the_section_policy(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-user");

        // reference-user is authenticated but holds no permission claim at all.
        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Reads_fail_closed_without_persistence(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        // Web tests run without ConnectionStrings:Default, so the use case is not registered:
        // passing authorization must surface the sanitized 503, never a 500.
        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Users_read_requires_users_read_not_only_authentication()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-nojobs");

        // customer-nojobs holds the full customer grant minus Jobs.Read: the users section stays
        // reachable, which proves the policy is the section's own and not a leftover of another.
        HttpResponseMessage response = await client.GetAsync("/api/v1/users");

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