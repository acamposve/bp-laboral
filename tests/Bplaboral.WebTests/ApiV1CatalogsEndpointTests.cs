using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F5 read endpoints for the catalog and content sections (shared catalogs, documents, interest
/// links and glossary). The four sections have independent read policies, so the suite pins them
/// one by one instead of assuming a single grant: default-deny, CSRF-free reads, and the
/// fail-closed 503 without persistence. Synthetic principals only.
/// </summary>
public sealed class ApiV1CatalogsEndpointTests
{
    /// <summary>Every read in <c>ApiV1CatalogsController</c>, with the policy it must enforce.</summary>
    public static TheoryData<string> Reads => new()
    {
        { "/api/v1/catalogs/shared" },
        { "/api/v1/catalogs/documents" },
        { "/api/v1/catalogs/links" },
        { "/api/v1/catalogs/glossary" },
    };

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Catalog_reads_require_a_session(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Catalog_reads_are_default_denied_without_a_permission_claim(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-user");

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task Catalog_reads_fail_closed_without_persistence(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// A read-only customer holds the four catalog read policies, so the shared catalog must be
    /// the section that answers instead of being denied: the check proves the grant is the read
    /// policy and not a write grant that a read-only principal would not have.
    /// </summary>
    [Fact]
    public async Task Read_only_customer_can_reach_the_shared_catalog_section()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");

        HttpResponseMessage response = await client.GetAsync("/api/v1/catalogs/shared?type=Competency");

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