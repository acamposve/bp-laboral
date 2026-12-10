using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T2-09 web/security coverage: payroll screens are policy-gated (Payroll.Read /
/// Payroll.Manage) and mutations are antiforgery-protected. Synthetic hosts only.
/// </summary>
public sealed class PayrollEndpointTests
{
    [Fact]
    public async Task Index_requires_authentication()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/nominas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Index_rejected_without_payroll_read_permission()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpRequestMessage request = new(HttpMethod.Get, "/nominas");
        request.Headers.Add("X-Test-Principal", "customer-nojobs");
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without Payroll.Read: {response.StatusCode}");
    }

    [Fact]
    public async Task CreateEntry_without_antiforgery_token_is_rejected()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpRequestMessage request = new(HttpMethod.Post, "/nominas/1/entradas")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["jobRoleId"] = "1",
                ["monthlySalary"] = "1000",
                ["annualPackage"] = "15000",
            }),
        };
        request.Headers.Add("X-Test-Principal", "customer-a");
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.BadRequest,
            $"Unexpected status without antiforgery token: {response.StatusCode}");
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
                        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthenticationHandler>(
                            TestAuthenticationHandler.SchemeName,
                            _ => { });

                    services.Configure<Microsoft.AspNetCore.Authentication.AuthenticationOptions>(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                    });
                });
            });
    }
}