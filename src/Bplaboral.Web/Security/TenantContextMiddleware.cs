using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Web.Security;

/// <summary>
/// Rejects an authenticated principal that cannot be resolved to a valid tenant, and any
/// non-admin reference/test principal. Anonymous requests continue so the authorization
/// middleware can issue the normal 401 challenge.
/// </summary>
public sealed class TenantContextMiddleware
{
    private readonly RequestDelegate next;

    public TenantContextMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContextAccessor tenantContextAccessor)
    {
        ITenantContext tenant = tenantContextAccessor.Current;
        if (tenant.IsAuthenticated
            && !tenant.IsPlatformAdmin
            && (tenant.TenantId is null || tenant.Kind is null
                || tenant.Kind == TenantKind.ReferenceTest))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await this.next(context);
    }
}