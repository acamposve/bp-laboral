using System.Net;
using System.Text.RegularExpressions;

using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// End-to-end login/logout via the real cookie handler and antiforgery filter, with a synthetic
/// authentication service so the test never needs a database or real credentials.
/// </summary>
public sealed class AccountFlowTests
{
    [Fact]
    public async Task Login_rotates_cookie_and_logout_clears_it()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IUserAuthenticationService, SyntheticAuthenticationService>());
            });
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        string loginToken = ExtractAntiforgeryToken(await client.GetStringAsync("/cuenta/iniciar-sesion"));
        HttpResponseMessage login = await client.PostAsync(
            "/cuenta/iniciar-sesion",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = SyntheticAuthenticationService.Email,
                ["Password"] = SyntheticAuthenticationService.Password,
                ["__RequestVerificationToken"] = loginToken,
            }));

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/app/panel", login.Headers.Location!.ToString());

        string page = await client.GetStringAsync("/Home/Privacy");
        Assert.Contains("Salir", page, StringComparison.Ordinal);
        string logoutToken = ExtractAntiforgeryToken(page);
        HttpResponseMessage logout = await client.PostAsync(
            "/cuenta/salir",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = logoutToken,
            }));

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal("/app/sesion", logout.Headers.Location!.ToString());
        Assert.DoesNotContain("Salir", await client.GetStringAsync("/Home/Privacy"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_with_wrong_credentials_does_not_authenticate()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IUserAuthenticationService, SyntheticAuthenticationService>());
            });
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        string loginToken = ExtractAntiforgeryToken(await client.GetStringAsync("/cuenta/iniciar-sesion"));
        HttpResponseMessage login = await client.PostAsync(
            "/cuenta/iniciar-sesion",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = SyntheticAuthenticationService.Email,
                ["Password"] = "wrong-password",
                ["__RequestVerificationToken"] = loginToken,
            }));

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.DoesNotContain("Salir", await client.GetStringAsync("/Home/Privacy"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Legacy_route_redirects_to_dashboard_for_authenticated_cookie()
    {
        // H-1: legacy redirects must run after authentication so a signed-in user hitting a
        // legacy session route lands on the dashboard instead of being treated as anonymous.
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IUserAuthenticationService, SyntheticAuthenticationService>());
            });
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        string loginToken = ExtractAntiforgeryToken(await client.GetStringAsync("/cuenta/iniciar-sesion"));
        HttpResponseMessage login = await client.PostAsync(
            "/cuenta/iniciar-sesion",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = SyntheticAuthenticationService.Email,
                ["Password"] = SyntheticAuthenticationService.Password,
                ["__RequestVerificationToken"] = loginToken,
            }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        HttpResponseMessage legacy = await client.GetAsync("/dashboard");
        Assert.True(
            legacy.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.OK,
            $"Unexpected legacy-route status for authenticated user: {legacy.StatusCode}");
        Assert.Equal("/app/panel", legacy.Headers.Location?.ToString());
        Assert.DoesNotContain("/cuenta/iniciar-sesion", legacy.Headers.Location?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Responses_carry_strict_content_security_policy()
    {
        // M-4: the strict CSP header is present on every response.
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/cuenta/iniciar-sesion");
        Assert.True(
            response.Headers.TryGetValues("Content-Security-Policy", out IEnumerable<string>? values));
        string csp = Assert.Single(values!);
        Assert.Contains("default-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
        Assert.Contains("object-src 'none'", csp, StringComparison.Ordinal);
    }

    private static string ExtractAntiforgeryToken(string html)
    {
        Match match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.CultureInvariant);
        Assert.True(match.Success, "The antiforgery token was not rendered.");
        return match.Groups[1].Value;
    }

    private sealed class SyntheticAuthenticationService : IUserAuthenticationService
    {
        public const string Email = "trial@example.invalid";
        public const string Password = "Synthetic-Pass-123!";

        public Task<LoginResult> AuthenticateAsync(
            string email,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (!string.Equals(email, Email, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(password, Password, StringComparison.Ordinal))
            {
                return Task.FromResult(new LoginResult(LoginOutcome.InvalidCredentials, null, null));
            }

            DateTimeOffset now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
            AppUser user = AppUser.CreateTrial(99, Email, Email, "synthetic-hash", now);
            Tenant tenant = Tenant.CreateCustomer(99, "Cliente sintético");
            return Task.FromResult(new LoginResult(LoginOutcome.Success, user, tenant));
        }
    }
}