using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Web.Authorization;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authorization;

namespace Bplaboral.WebTests;

/// <summary>
/// Least privilege: the platform-admin role alone does not satisfy ordinary resource/action
/// policies; the identity must carry the explicit permission claim.
/// </summary>
public sealed class PermissionAuthorizationHandlerTests
{
    [Fact]
    public async Task Role_alone_does_not_satisfy_an_ordinary_permission()
    {
        var handler = new PermissionAuthorizationHandler();
        var requirement = new PermissionRequirement(AuthorizationPolicies.CompaniesRead);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, TenantClaimTypes.PlatformAdminRole)],
            "test"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await handler.HandleAsync(context);

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public async Task Explicit_permission_claim_satisfies_the_policy()
    {
        var handler = new PermissionAuthorizationHandler();
        var requirement = new PermissionRequirement(AuthorizationPolicies.CompaniesRead);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(TenantClaimTypes.Permission, AuthorizationPolicies.CompaniesRead)],
            "test"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await handler.HandleAsync(context);

        Assert.True(context.HasSucceeded);
    }
}