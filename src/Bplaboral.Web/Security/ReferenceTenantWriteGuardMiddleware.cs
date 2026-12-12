using Bplaboral.Application.Authorization;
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
/// <para>
/// The guard runs after authentication and tenant resolution and before model binding, so no
/// request body is ever read for a rejected tenant. <c>/api/v1/auth</c> is excluded on purpose: a
/// platform administrator whose session resolves to tenant <c>83</c> must still be able to sign
/// out, and the sign-in endpoint itself runs before a principal exists. <c>/api/v1/account</c> is
/// excluded because it is a personal, self-scoped credential operation that always requires the
/// current password — without it the only administrator of the shared catalogs could not rotate
/// their own password.
/// </para>
/// <para>
/// <strong>R-83 (owner-approved) is the single scoped exception.</strong> The shared catalogs live
/// on tenant <c>83</c>, so administering them is a write from that tenant. Instead of opening a
/// path, the guard requires all of: the exact <c>/api/v1/reference-data</c> prefix, the reference
/// tenant <c>83</c> (never <c>0</c> or <c>1</c>) and a principal in the <c>PlatformAdmin</c> role.
/// Anything else — a different reference tenant, a different path, or a platform administrator
/// acting on <c>0</c>/<c>1</c> — keeps being refused with <c>reference_tenant_read_only</c>.
/// </para>
/// </remarks>
public sealed class ReferenceTenantWriteGuardMiddleware
{
    /// <summary>Reference/test tenant identifiers fixed by A-003 (never ordinary customers).</summary>
    private static readonly long[] ReferenceTenantIds = [0, 1, 83];

    /// <summary>The only reference tenant whose shared catalogs may be administered (R-83).</summary>
    private const long ReferenceDataTenantId = 83;

    /// <summary>The only path prefix exempted from the guard for tenant 83 (R-83).</summary>
    private static readonly PathString ReferenceDataPath = "/api/v1/reference-data";

    private readonly RequestDelegate next;

    public ReferenceTenantWriteGuardMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContextAccessor tenantContextAccessor)
    {
        ITenantContext tenant = tenantContextAccessor.Current;
        if (IsGuarded(context.Request) && IsReadOnlyTenant(tenant) && !IsApprovedReferenceDataWrite(context, tenant))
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

        // F5 closed the last gap: every write the product exposes is an /api/v1 command, so the
        // guard no longer needs a list of transitional MVC paths — it would only be a place for a
        // future write to escape the rule unnoticed.
        return request.Path.StartsWithSegments("/api/v1", StringComparison.OrdinalIgnoreCase)
            && !request.Path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase)
            && !request.Path.StartsWithSegments("/api/v1/account", StringComparison.OrdinalIgnoreCase);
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

    /// <summary>
    /// R-83: the one scoped exemption. Every condition is required, so the exception cannot widen by
    /// accident — a new reference tenant, a longer path or a non-platform principal all fall back to
    /// the fail-closed branch above.
    /// </summary>
    private static bool IsApprovedReferenceDataWrite(HttpContext context, ITenantContext tenant)
    {
        if (tenant.TenantId != ReferenceDataTenantId)
        {
            // Tenants 0 and 1 keep the historical refusal: only 83 owns shared catalogs.
            return false;
        }

        if (!context.Request.Path.StartsWithSegments(ReferenceDataPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // The policy on the endpoints already requires PlatformAdminOnly; this repeats the check at
        // the guard so the exemption does not depend on a controller attribute staying in place.
        return context.User.Identity?.IsAuthenticated == true
            && context.User.IsInRole(PlatformAdministratorRole);
    }

    /// <summary>Role claim value that grants the platform-administrator policies.</summary>
    internal const string PlatformAdministratorRole = "PlatformAdmin";
}