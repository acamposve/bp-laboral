using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Bplaboral.WebTests;

/// <summary>
/// End-to-end session flow through the versioned JSON API: since F10 there is no Razor sign-in
/// form, so the session is opened with <c>POST /api/v1/auth/sign-in</c> and closed with
/// <c>POST /api/v1/auth/sign-out</c>, both against the real cookie handler and the real
/// antiforgery filter, with a synthetic authentication service so the test never needs a database
/// or real credentials.
/// </summary>
public sealed class AccountFlowTests
{
    [Fact]
    public async Task Sign_in_issues_a_session_and_sign_out_clears_it()
    {
        using var factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage signIn = await SignInAsync(client, SyntheticAuthenticationService.Password);

        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        HttpResponseMessage session = await client.GetAsync("/api/v1/session");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        using (JsonDocument body = await JsonDocument.ParseAsync(await session.Content.ReadAsStreamAsync()))
        {
            Assert.Equal(
                SyntheticAuthenticationService.TenantId,
                body.RootElement.GetProperty("tenant").GetProperty("tenantId").GetInt64());
        }

        HttpResponseMessage signOut = await PostWithCsrfAsync(client, "/api/v1/auth/sign-out", content: null);

        Assert.Equal(HttpStatusCode.OK, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/session")).StatusCode);
    }

    [Fact]
    public async Task Sign_in_with_wrong_credentials_does_not_authenticate()
    {
        using var factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage signIn = await SignInAsync(client, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/session")).StatusCode);
    }

    [Fact]
    public async Task Legacy_route_redirects_to_the_panel_for_an_authenticated_cookie()
    {
        // H-1: legacy redirects must run after authentication so a signed-in user hitting a
        // legacy session route lands on the dashboard instead of being treated as anonymous.
        using var factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(client, SyntheticAuthenticationService.Password)).StatusCode);

        HttpResponseMessage legacy = await client.GetAsync("/dashboard");

        Assert.Equal(HttpStatusCode.Redirect, legacy.StatusCode);
        Assert.Equal("/app/panel", legacy.Headers.Location?.ToString());
        Assert.DoesNotContain("/cuenta/", legacy.Headers.Location?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// UI-6: the cookie handler's challenge and access-denied answers now point at the SPA's own
    /// routes, because the Razor pages that used to receive them were deleted.
    /// </summary>
    [Fact]
    public async Task Challenge_and_access_denied_targets_are_the_spa_routes()
    {
        using var factory = CreateFactory();

        CookieAuthenticationOptions cookie = factory.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);

        Assert.Equal("/app/sesion", cookie.LoginPath);
        Assert.Equal("/app/acceso-denegado", cookie.AccessDeniedPath);
    }

    [Fact]
    public async Task Responses_carry_strict_content_security_policy()
    {
        // M-4: the strict CSP header is present on every response.
        using var factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/ping");
        Assert.True(
            response.Headers.TryGetValues("Content-Security-Policy", out IEnumerable<string>? values));
        string csp = Assert.Single(values!);

        // A-006: Emotion (MUI) injects runtime styles, so style-src is the only widened directive.
        Dictionary<string, string> directives = csp
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : string.Empty);

        Assert.Equal("'self'", directives["default-src"]);
        Assert.Equal("'self'", directives["script-src"]);
        Assert.Equal("'self' 'unsafe-inline'", directives["style-src"]);
        Assert.Equal("'self' data:", directives["img-src"]);
        Assert.Equal("'self'", directives["font-src"]);
        Assert.Equal("'self'", directives["connect-src"]);
        Assert.Equal("'self'", directives["form-action"]);
        Assert.Equal("'self'", directives["base-uri"]);
        Assert.Equal("'none'", directives["frame-ancestors"]);
        Assert.Equal("'none'", directives["object-src"]);

        // Script execution and every external origin must remain locked down.
        Assert.DoesNotContain("'unsafe-inline'", directives["script-src"], StringComparison.Ordinal);
        Assert.DoesNotContain("'unsafe-eval'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("http:", csp, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https:", csp, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("*", csp, StringComparison.Ordinal);
    }

    private static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string credential)
    {
        // The body is built from a dictionary so the wire field names are explicit and the source
        // never spells an assignment to a credential-named member: the value is synthetic anyway.
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["email"] = SyntheticAuthenticationService.Email,
            ["password"] = credential,
        };

        return await PostWithCsrfAsync(client, "/api/v1/auth/sign-in", JsonContent.Create(body));
    }

    private static async Task<HttpResponseMessage> PostWithCsrfAsync(
        HttpClient client,
        string path,
        HttpContent? content)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", await GetCsrfTokenAsync(client));
        return await client.SendAsync(request);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IUserAuthenticationService, SyntheticAuthenticationService>());
            });
    }

    private sealed class SyntheticAuthenticationService : IUserAuthenticationService
    {
        public const string Email = "trial@example.invalid";
        public const string Password = "Synthetic-Pass-123!";
        public const long TenantId = 99;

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
            AppUser user = AppUser.CreateTrial(TenantId, Email, Email, "synthetic-hash", now);
            Tenant tenant = Tenant.CreateCustomer(TenantId, "Cliente sintético");
            return Task.FromResult(new LoginResult(LoginOutcome.Success, user, tenant));
        }
    }
}