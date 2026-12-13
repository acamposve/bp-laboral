using System.Security.Claims;
using System.Text.Encodings.Web;

using Bplaboral.Application.Authorization;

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
                AddCustomerPermissions(claims);
                break;
            case "customer-b":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "11"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddCustomerPermissions(claims);
                break;
            case "reference-admin":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "83"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
                AddAdminPermissions(claims);
                break;
            case "reference-user":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "83"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                break;
            case "customer-nojobs":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddCustomerPermissions(claims);
                claims.RemoveAll(claim => claim.Type == TenantClaimTypes.Permission && claim.Value == AuthorizationPolicies.JobsRead);
                break;
            case "customer-manager":
                // Every resource/action policy a customer tenant can hold, manage actions included.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddAdminPermissions(claims);
                break;
            case "customer-platform-admin":
                // A platform administrator whose active tenant is an ordinary customer: the only
                // principal that can reach a platform-admin-only command (imports) and still pass
                // the A-003/D-06 write guard, which refuses tenants 83/0/1.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
                AddAdminPermissions(claims);
                claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.PlatformManage));
                claims.RemoveAll(claim => claim.Type == ClaimTypes.NameIdentifier);
                claims.Add(new Claim(ClaimTypes.NameIdentifier, "10"));
                break;
            case "customer-manager-numeric":
                // Same grants as customer-manager, but with a numeric NameIdentifier like a real
                // user: the commands that audit the actor (company and user administration) read
                // the user id from that claim, so this principal exercises the success path.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddAdminPermissions(claims);
                claims.RemoveAll(claim => claim.Type == ClaimTypes.NameIdentifier);
                claims.Add(new Claim(ClaimTypes.NameIdentifier, "10"));
                break;
            case "customer-readonly":
                // Authenticated customer with read-only policies: no *.Manage permission at all.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddCustomerReadPermissions(claims);
                break;
            case "customer-b-reader":
                // Another customer with the two indicator read policies, used to prove the
                // period lookup is tenant-scoped rather than only policy-scoped.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "11"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                AddCustomerReadPermissions(claims);
                break;
            case "customer-noexports":
                // Authenticated customer without Results.Read/Payroll.Read: T3-15 exports must
                // default-deny even though other read modules are available.
                claims.Add(new Claim(TenantClaimTypes.TenantId, "10"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "Customer"));
                claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.JobsRead));
                break;
            case "reference-zero-admin":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "0"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
                AddAdminPermissions(claims);
                break;
            case "reference-one-admin":
                claims.Add(new Claim(TenantClaimTypes.TenantId, "1"));
                claims.Add(new Claim(TenantClaimTypes.TenantKind, "ReferenceTest"));
                claims.Add(new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole));
                AddAdminPermissions(claims);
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

    private static void AddCustomerPermissions(List<Claim> claims)
    {
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesCreate));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesUpdate));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.DepartmentsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ValuationRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ValuationManage));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.SalaryBandsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.SalaryBandsManage));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ResultsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ResultsManage));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.BenefitsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.BenefitsManage));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.PerformanceRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.PerformanceManage));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.JobsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.UsersRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.SharedCatalogRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.DocumentsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.LinksRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.GlossaryRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ProfileRead));
    }

    private static void AddCustomerReadPermissions(List<Claim> claims)
    {
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.UsersRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.DepartmentsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.JobsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.PayrollRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ValuationRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.SalaryBandsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.ResultsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.BenefitsRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.PerformanceRead));
        claims.Add(new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.SharedCatalogRead));
    }

    private static void AddAdminPermissions(List<Claim> claims)
    {
        foreach (PolicyDefinition policy in PolicyCatalog.All.Where(policy => !policy.PlatformAdminOnly))
        {
            claims.Add(new Claim(TenantClaimTypes.Permission, policy.Name));
        }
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