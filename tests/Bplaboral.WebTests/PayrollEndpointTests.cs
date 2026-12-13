using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T2-09 web/security coverage after the Razor retirement (A-004/UI-6): the payroll screens are
/// the React operations screen, the retired URLs answer one permanent redirect with no content,
/// Payroll.Read is enforced on the /api/v1 payroll read and every payroll mutation requires
/// antiforgery. Synthetic hosts only.
/// </summary>
public sealed class PayrollEndpointTests
{
    [Fact]
    public async Task Payroll_screens_redirect_permanently_to_the_react_operations_screen()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage periods = await client.GetAsync("/nominas");
        Assert.Equal(HttpStatusCode.MovedPermanently, periods.StatusCode);
        Assert.Equal("/app/operaciones", periods.Headers.Location?.ToString());
        Assert.Empty(await periods.Content.ReadAsStringAsync());

        HttpResponseMessage entries = await client.GetAsync("/nominas/1");
        Assert.Equal(HttpStatusCode.MovedPermanently, entries.StatusCode);
        Assert.Equal("/app/operaciones", entries.Headers.Location?.ToString());
        Assert.Empty(await entries.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Payroll_read_is_forbidden_without_payroll_read_permission()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-nojobs");

        HttpResponseMessage response = await client.GetAsync("/api/v1/payroll/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Period_audits_require_a_session()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/periods/1/audits");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Period_audits_require_the_administration_permission()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-readonly");

        HttpResponseMessage response = await client.GetAsync("/api/v1/periods/1/audits");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEntry_without_antiforgery_token_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.PostAsync(
            "/api/v1/payroll",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["periodId"] = "1",
                ["jobRoleId"] = "1",
                ["monthlySalary"] = "1000",
                ["annualPackage"] = "15000",
            }));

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