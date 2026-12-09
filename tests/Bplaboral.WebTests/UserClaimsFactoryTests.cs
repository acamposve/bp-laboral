using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Web.Security;

namespace Bplaboral.WebTests;

public sealed class UserClaimsFactoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Trial_principal_has_minimal_company_and_profile_permissions()
    {
        AppUser user = AppUser.CreateTrial(10, "trial@example.invalid", "TRIAL@EXAMPLE.INVALID", "hash", Now);
        Tenant tenant = Tenant.CreateCustomer(10, "Cliente sintético");

        ClaimsPrincipal principal = UserClaimsFactory.Create(user, tenant, Now);
        string[] permissions = principal.FindAll(TenantClaimTypes.Permission).Select(claim => claim.Value).ToArray();

        Assert.Equal(
            [
                AuthorizationPolicies.ProfileRead,
                AuthorizationPolicies.ProfileUpdate,
                AuthorizationPolicies.CompaniesCreate,
                AuthorizationPolicies.CompaniesRead,
                AuthorizationPolicies.CompaniesUpdate,
            ],
            permissions);
        Assert.DoesNotContain(AuthorizationPolicies.UsersRead, permissions);
        Assert.DoesNotContain(ClaimTypes.Role, principal.Claims.Select(claim => claim.Type));
    }

    [Fact]
    public void Platform_admin_gets_role_and_explicit_policy_claims()
    {
        AppUser user = AppUser.Create(83, "admin@example.invalid", "ADMIN@EXAMPLE.INVALID", "hash", UserRole.PlatformAdmin, false, null, false, Now);
        Tenant tenant = Tenant.CreateReferenceTest(83, "Referencia sintética");

        ClaimsPrincipal principal = UserClaimsFactory.Create(user, tenant, Now);

        Assert.True(principal.IsInRole(TenantClaimTypes.PlatformAdminRole));
        Assert.Contains(principal.FindAll(TenantClaimTypes.Permission), claim => claim.Value == AuthorizationPolicies.CompaniesRead);
        Assert.Contains(principal.FindAll(TenantClaimTypes.Permission), claim => claim.Value == AuthorizationPolicies.ProfileRead);
    }

    [Fact]
    public void Each_login_gets_a_fresh_session_identifier()
    {
        AppUser user = AppUser.CreateTrial(10, "trial@example.invalid", "TRIAL@EXAMPLE.INVALID", "hash", Now);
        Tenant tenant = Tenant.CreateCustomer(10, "Cliente sintético");

        string first = UserClaimsFactory.Create(user, tenant, Now).FindFirst(UserClaimsFactory.SessionIdClaim)!.Value;
        string second = UserClaimsFactory.Create(user, tenant, Now).FindFirst(UserClaimsFactory.SessionIdClaim)!.Value;

        Assert.NotEqual(first, second);
        Assert.Equal(32, first.Length);
    }
}