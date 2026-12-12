using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Bplaboral.Application.Companies;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F7 company onboarding as <c>/api/v1</c> commands. The options read is the closed catalog the
/// form may choose from; the create command is one transactional step that answers with the stored
/// profile. The suite pins default-deny, CSRF, the sanitized outcomes (already configured, invalid
/// catalog choice, reference tenant) and the fail-closed 503 without persistence.
/// </summary>
public sealed class ApiV1OnboardingEndpointTests
{
    [Fact]
    public async Task Options_require_a_session()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/company/onboarding/options")).StatusCode);
    }

    [Fact]
    public async Task Options_are_default_denied_without_the_create_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");

        // A read-only customer can read the company but may not start an onboarding.
        HttpResponseMessage response = await client.GetAsync("/api/v1/company/onboarding/options");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Options_answer_with_the_closed_catalog_lists()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/api/v1/company/onboarding/options");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Sector sintético", body, StringComparison.Ordinal);
        Assert.Contains("Producto sintético", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Options_fail_closed_without_persistence()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withServices: false);
        using HttpClient client = CreateClient(factory, "customer-a");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/v1/company/onboarding/options")).StatusCode);
    }

    [Fact]
    public async Task Onboarding_requires_the_antiforgery_token()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/company/onboarding",
            new { name = "Empresa sintética", sectorId = 1, productServiceId = 2 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Onboarding_is_default_denied_without_the_create_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await PostOnboardingAsync(client, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Onboarding_answers_with_the_stored_profile()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await PostOnboardingAsync(client, csrf);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"name\":\"Empresa sintética\"", body, StringComparison.Ordinal);
        Assert.Contains("\"scales\":[]", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_already_configured_tenant_is_a_conflict()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(outcome: CompanyOnboardingOutcome.AlreadyExists);
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await PostOnboardingAsync(client, csrf);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("onboarding_alreadyexists", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_invalid_catalog_choice_is_a_sanitized_bad_request()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(outcome: CompanyOnboardingOutcome.InvalidSector);
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await PostOnboardingAsync(client, csrf);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(body);
        Assert.Equal("onboarding_invalidsector", problem.RootElement.GetProperty("code").GetString());
        // Sanitized: the message names no catalog id, no tenant and no exception text.
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task An_invalid_payload_is_rejected_before_the_use_case()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/company/onboarding")
        {
            // Missing required name, non-positive catalog ids.
            Content = JsonContent.Create(new { name = string.Empty, sectorId = 0, productServiceId = 0 }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("errors", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// Posts the onboarding command with the antiforgery header set as a client default, so the
    /// request content is owned and disposed by the client once the response headers arrive.
    /// </summary>
    private static Task<HttpResponseMessage> PostOnboardingAsync(HttpClient client, string csrf)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        return client.PostAsync(
            "/api/v1/company/onboarding",
            JsonContent.Create(new { name = "Empresa sintética", sectorId = 1, productServiceId = 2 }));
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }

    private static WebApplicationFactory<Program> CreateFactory(
        bool withServices = true,
        CompanyOnboardingOutcome outcome = CompanyOnboardingOutcome.Created)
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

                    if (withServices)
                    {
                        services.AddSingleton<ICompanyOnboardingService>(new StubOnboardingService(outcome));
                        services.AddSingleton<ICompanyProfileService, StubCompanyProfileService>();
                    }
                });
            });
    }

    private sealed class StubOnboardingService(CompanyOnboardingOutcome outcome) : ICompanyOnboardingService
    {
        public Task<CompanyOnboardingOptions> GetOptionsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CompanyOnboardingOptions(
                [new CatalogOption(1, "Sector sintético")],
                [new CatalogOption(2, "Producto sintético")]));

        public Task<CompanyOnboardingResult> OnboardAsync(
            long userId,
            string name,
            long sectorId,
            long productServiceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new CompanyOnboardingResult(
                outcome,
                outcome == CompanyOnboardingOutcome.Created ? 500 : null));
    }

    private sealed class StubCompanyProfileService : ICompanyProfileService
    {
        public Task<CompanyProfileView?> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<CompanyProfileView?>(new CompanyProfileView(500, "Empresa sintética", [], [], []));

        public Task<CompanyProfileResult> UpdateNameAsync(long userId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CompanyProfileResult(CompanyProfileOutcome.Success));

        public Task<CompanyProfileResult> ReplaceScaleAsync(
            long userId,
            Bplaboral.Domain.Companies.ScaleCategory category,
            IReadOnlyList<Bplaboral.Domain.Companies.SalaryBand> bands,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new CompanyProfileResult(CompanyProfileOutcome.Success));
    }
}