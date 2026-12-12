using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Tenancy;

using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Security;

/// <summary>
/// A-003 / D-06 fail-closed write guard for the JSON API. Reference/test tenants — <c>83</c>,
/// <c>0</c> and <c>1</c> — are read-only from the SPA's point of view: their operational rows
/// exist as migration evidence and shared-catalog reference data, never as customer data to be
/// edited through a customer flow. The React client disables the controls, but UX is not
/// authorization, so the server refuses the request even when a customer principal were to carry
/// the matching <c>*.Manage</c> permission.
/// </summary>
/// <remarks>
/// The guard runs after authentication and tenant resolution and before model binding, so no
/// request body is ever read for a rejected tenant. <c>/api/v1/auth</c> is excluded on purpose: a
/// platform administrator whose session resolves to tenant <c>83</c> must still be able to sign
/// out, and the sign-in endpoint itself runs before a principal exists. Sign-in, registration and
/// the profile/password screens are anonymous or personal writes and are likewise out of scope.
/// </remarks>
public sealed class ReferenceTenantWriteGuardMiddleware
{
    /// <summary>Reference/test tenant identifiers fixed by A-003 (never ordinary customers).</summary>
    private static readonly long[] ReferenceTenantIds = [0, 1, 83];

    /// <summary>
    /// MVC write actions that survive the UI-6 transition because no <c>/api/v1</c> command
    /// replaces them yet. They are outside <c>/api/v1</c>, so they are listed explicitly and the
    /// same fail-closed rule applies. This list must shrink to empty as each action gains an
    /// <c>/api/v1</c> command and is deleted.
    /// </summary>
    private static readonly string[] TransitionalMvcWritePaths = ["/bandas", "/resultados"];

    private readonly RequestDelegate next;

    public ReferenceTenantWriteGuardMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContextAccessor tenantContextAccessor)
    {
        if (IsGuarded(context.Request) && IsReadOnlyTenant(tenantContextAccessor.Current))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.Headers.CacheControl = "no-store";
            // Same shape and serializer as the API's own 403 responses (Program.cs status pages).
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Tenant de referencia en solo lectura",
                Detail = "El tenant activo es de referencia o solo lectura: no admite escrituras.",
                Extensions = { ["code"] = "reference_tenant_read_only" },
            });
            return;
        }

        await this.next(context);
    }

    private static bool IsGuarded(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method)
            || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method)
            || HttpMethods.IsTrace(request.Method))
        {
            return false;
        }

        if (request.Path.StartsWithSegments("/api/v1", StringComparison.OrdinalIgnoreCase))
        {
            return !request.Path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase);
        }

        return TransitionalMvcWritePaths.Any(prefix =>
            request.Path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsReadOnlyTenant(ITenantContext tenant)
    {
        if (!tenant.IsAuthenticated)
        {
            // Anonymous callers are rejected by the default-deny policy, not here.
            return false;
        }

        return tenant.Kind == TenantKind.ReferenceTest
            || (tenant.TenantId is long tenantId && ReferenceTenantIds.Contains(tenantId));
    }
}