using Microsoft.AspNetCore.Authorization;

namespace Bplaboral.Web.Authorization;

/// <summary>Requires one canonical resource/action policy.</summary>
public sealed record PermissionRequirement(string PolicyName) : IAuthorizationRequirement;

/// <summary>
/// Satisfies a permission requirement only from an explicit permission claim or the platform
/// administrator role. There is no wildcard, implicit grant, or self-escalation path.
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.IsInRole(Security.TenantClaimTypes.PlatformAdminRole)
            || context.User.HasClaim(Security.TenantClaimTypes.Permission, requirement.PolicyName))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}