using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F4 authorized mutations on <c>/api/v1</c>. The suite pins the four controls every write
/// inherits: default-deny (401 without a session, 403 without the module's <c>*.Manage</c>
/// policy), mandatory <c>X-CSRF-TOKEN</c>, and the A-003/D-06 fail-closed rejection of
/// reference/read-only tenants (<c>83</c>, <c>0</c>, <c>1</c>).
/// </summary>
public sealed class ApiV1CommandEndpointTests
{
    /// <summary>Every mutation exposed by <c>ApiV1CommandsController</c>, with its HTTP method.</summary>
    public static TheoryData<string, string> Mutations => new()
    {
        { "POST", "/api/v1/departments" },
        { "PATCH", "/api/v1/departments/1" },
        { "POST", "/api/v1/departments/1/deactivate" },
        { "POST", "/api/v1/jobs" },
        { "PATCH", "/api/v1/jobs/1" },
        { "POST", "/api/v1/jobs/1/deactivate" },
        { "PUT", "/api/v1/jobs/1/description/Functions" },
        { "POST", "/api/v1/jobs/1/description/complete" },
        { "POST", "/api/v1/jobs/1/description/draft" },
        { "PUT", "/api/v1/jobs/1/parent" },
        { "POST", "/api/v1/valuations/1/detailed" },
        { "POST", "/api/v1/valuations/1/direct" },
        { "POST", "/api/v1/valuations/1/recalculate" },
        { "POST", "/api/v1/salary-bands/1" },
        { "POST", "/api/v1/results/1/inputs" },
        { "PUT", "/api/v1/company/name" },
        { "PUT", "/api/v1/company/scales/1" },
        { "POST", "/api/v1/users" },
        { "PUT", "/api/v1/users/1" },
        { "POST", "/api/v1/users/1/deactivate" },
        { "POST", "/api/v1/catalogs/links" },
        { "PUT", "/api/v1/catalogs/links/1" },
        { "POST", "/api/v1/catalogs/links/1/deactivate" },
        { "POST", "/api/v1/catalogs/glossary" },
        { "PUT", "/api/v1/catalogs/glossary/1" },
        { "POST", "/api/v1/catalogs/glossary/1/deactivate" },
        { "POST", "/api/v1/company/onboarding" },
        { "POST", "/api/v1/imports/slice2" },
        { "POST", "/api/v1/imports/benefits" },
        { "POST", "/api/v1/catalogs/documents" },
        { "POST", "/api/v1/catalogs/documents/1/deactivate" },
        { "POST", "/api/v1/periods" },
        { "POST", "/api/v1/periods/1/close" },
        { "POST", "/api/v1/periods/1/reopen" },
        { "POST", "/api/v1/payroll" },
        { "PUT", "/api/v1/payroll/1" },
        { "POST", "/api/v1/payroll/1/deactivate" },
        { "POST", "/api/v1/payroll/1/reactivate" },
        { "POST", "/api/v1/benefits" },
        { "PUT", "/api/v1/benefits/1" },
        { "PUT", "/api/v1/benefits/1/levels" },
        { "POST", "/api/v1/benefit-levels" },
        { "PUT", "/api/v1/benefit-levels/1" },
        { "POST", "/api/v1/benefit-levels/1/deactivate" },
        { "POST", "/api/v1/benefit-levels/1/reactivate" },
        { "POST", "/api/v1/performance" },
        { "POST", "/api/v1/performance/1/tasks/1/rating" },
        { "POST", "/api/v1/performance/1/competencies/1/rating" },
        { "POST", "/api/v1/performance/1/finalize" },
        { "POST", "/api/v1/performance/1/objectives" },
        { "PUT", "/api/v1/performance/1/objectives/1" },
        { "DELETE", "/api/v1/performance/1/objectives/1" },
        { "POST", "/api/v1/performance/1/objectives/1/tasks" },
        { "PUT", "/api/v1/performance/1/tasks/1" },
        { "DELETE", "/api/v1/performance/1/tasks/1" },
    };

    [Theory]
    [MemberData(nameof(Mutations))]
    public async Task Mutations_require_a_session(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [MemberData(nameof(Mutations))]
    public async Task Mutations_are_default_denied_without_the_manage_permission(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await SendWithCsrfAsync(client, method, path, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Mutations))]
    public async Task Mutations_reject_a_missing_antiforgery_token(string method, string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        // A platform administrator whose active tenant is an ordinary customer holds every
        // policy, including the platform-admin-only ones (imports), so every row reaches the
        // antiforgery gate instead of stopping at authorization.
        using HttpClient client = CreateClient(factory, "customer-platform-admin");

        HttpResponseMessage response = await client.SendAsync(CreateRequest(method, path, csrf: null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Mutations_reject_a_forged_antiforgery_token()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/departments")
        {
            Content = JsonContent.Create(new { name = "Departamento sintético", category = 1 }),
        };
        request.Headers.Add("X-CSRF-TOKEN", "forged-token-value");

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("reference-admin")]
    [InlineData("reference-zero-admin")]
    [InlineData("reference-one-admin")]
    public async Task Reference_tenants_are_read_only_fail_closed(string principal)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, principal);
        string csrf = await GetCsrfTokenAsync(client);

        // The write guard runs before model binding and before antiforgery, so even a request
        // with a valid token and a fully authorized principal cannot write reference data.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/departments")
        {
            Content = JsonContent.Create(new { name = "Departamento sintético", category = 1 }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("application/json", response.Content.Headers.ContentType?.MediaType);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("reference_tenant_read_only", problem.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("Departamento sintético", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Authenticated_write_reaches_the_use_case_when_persistence_is_absent()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);

        // Web tests run without ConnectionStrings:Default, so the use case is not registered:
        // passing authorization and antiforgery must surface the sanitized 503, never a 500.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/departments")
        {
            Content = JsonContent.Create(new { name = "Departamento sintético", category = 1 }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("service_unavailable", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Invalid_payload_is_rejected_with_a_sanitized_validation_problem()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/departments")
        {
            // Missing required name and out-of-range category enum value.
            Content = JsonContent.Create(new { name = string.Empty, category = 99 }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("errors", body, StringComparison.OrdinalIgnoreCase);
        // Sanitized: no exception text, stack trace or SQL fragment is echoed back.
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reopening_a_period_requires_the_administration_permission_as_well()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");
        string csrf = await GetCsrfTokenAsync(client);

        // customer-a holds Valuation/Benefits/Performance manage but neither Payroll.Manage nor
        // Roles.Manage, so PER-2 reopening is denied before any use case runs.
        HttpResponseMessage response = await SendWithCsrfAsync(client, "POST", "/api/v1/periods/1/reopen", csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// F5/F6 retired Razor write actions. Their replacements are <c>/api/v1</c> commands, so the old
    /// URLs must not answer at all — a 403 would mean the write path still exists.
    /// </summary>
    [Theory]
    [InlineData("/bandas/Administrative")]
    [InlineData("/resultados/1/ventas-presupuesto")]
    [InlineData("/empresa/perfil")]
    [InlineData("/empresa/escalas/1")]
    [InlineData("/glosario")]
    [InlineData("/glosario/1/desactivar")]
    [InlineData("/enlaces")]
    [InlineData("/enlaces/1/desactivar")]
    [InlineData("/api/users")]
    public async Task Retired_razor_write_actions_no_longer_exist(string retiredPath)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");
        string csrf = await GetCsrfTokenAsync(client);

        HttpResponseMessage response = await SendWithCsrfAsync(client, "POST", retiredPath, csrf);

        // 404 when no route matches and 405 when only the static-asset fallback matches: either
        // way no MVC action accepts the request. A 403 would mean the old write path still exists.
        Assert.True(
            response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"The retired write action still answered: {response.StatusCode}");
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    /// <summary>
    /// Builds a mutation request with a JSON body and, when supplied, the antiforgery header.
    /// The body is intentionally minimal: these cases assert the control that rejects the request
    /// before any use case runs, so a 415/400 from binding never masks the expected status.
    /// </summary>
    private static HttpRequestMessage CreateRequest(string method, string path, string? csrf)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = JsonContent.Create(new { }),
        };
        if (csrf is not null)
        {
            request.Headers.Add("X-CSRF-TOKEN", csrf);
        }

        return request;
    }

    private static Task<HttpResponseMessage> SendWithCsrfAsync(
        HttpClient client,
        string method,
        string path,
        string csrf)
    {
        return client.SendAsync(CreateRequest(method, path, csrf));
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