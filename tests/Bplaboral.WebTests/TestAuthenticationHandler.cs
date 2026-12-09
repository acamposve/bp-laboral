using System.Security.Claims;
using System.Text.Encodings.Web;

using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bplaboral.WebTests;

/// <summary>
/// Test-only authentication scheme. It never exists in the application: the factory below adds
/// it through ConfigureTestServices and selects it as the default scheme.
/// </summary>
internal sealed class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string PrincipalHeader = "X-Test-Principal";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? principal = this.Request.Headers[PrincipalHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(principal))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, principal),
            new(ClaimTypes.Name, principal),
        };

        switch (principal)
        {
            case "customer-a":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                break;
            case "customer-b":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "11"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                break;
            case "reference-admin":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "83"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
                break;
            case "reference-user":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "83"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                break;
            case "incomplete":
                // Authenticated, but no tenant claims. The tenant middleware must reject it.
                break;
            default:
                return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        this.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        this.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}