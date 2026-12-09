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
        Assert.True(
            login.Headers.Location!.ToString() is "/" or "/Home/Index",
            $"Unexpected login redirect: {login.Headers.Location}");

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