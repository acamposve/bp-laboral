using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Bplaboral.Web.Security;

/// <summary>
/// Enforces the T1-07 rule that every controller action names an explicit policy (or is
/// deliberately anonymous). The fallback policy only requires authentication, so this middleware
/// closes the gap for a controller action that forgets its policy.
/// </summary>
public sealed class ExplicitPolicyMiddleware
{
    private readonly RequestDelegate next;

    public ExplicitPolicyMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        Endpoint? endpoint = context.GetEndpoint();
        ControllerActionDescriptor? action = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (action is not null && endpoint!.Metadata.GetMetadata<IAllowAnonymous>() is null)
        {
            bool hasPolicy = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                .Any(data => !string.IsNullOrWhiteSpace(data.Policy));
            if (!hasPolicy)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await this.next(context);
    }
}