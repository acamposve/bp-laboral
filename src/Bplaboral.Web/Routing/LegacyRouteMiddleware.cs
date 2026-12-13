using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace Bplaboral.Web.Routing;

/// <summary>
/// Executes the approved T0-12 compatibility catalogue before MVC. Redirects are static,
/// internal targets; direct endpoints are not implemented and answer 501 without executing
/// business logic; not-migrated and policy-deferred routes answer 404.
/// </summary>
public sealed class LegacyRouteMiddleware
{
    private readonly RequestDelegate _next;

    public LegacyRouteMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string path = LegacyRouteCatalog.Normalize(context.Request.Path.Value);
        LegacyRoute? route = LegacyRouteCatalog.Find(path);
        if (route is null)
        {
            await _next(context);
            return;
        }

        if (route.PolicyDeferred || route.Kind == LegacyRouteKind.NotMigrated)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (route.RequiresAuthentication && context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        if (route.SignsOut)
        {
            // H-05: the legacy logout URL must revoke the session, not only redirect to the
            // sign-in screen (which bounces back to the panel while the cookie is still valid).
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        if (route.Kind == LegacyRouteKind.Direct)
        {
            context.Response.StatusCode = StatusCodes.Status501NotImplemented;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { status = "not_implemented" });
            return;
        }

        if (!LegacyRouteTargetBuilder.TryBuild(route, context.Request.Query, out string? location, out int statusCode))
        {
            context.Response.StatusCode = statusCode;
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.Headers.Location = location;
    }
}

/// <summary>Pipeline extension for the approved legacy route map.</summary>
public static class LegacyRouteApplicationBuilderExtensions
{
    public static IApplicationBuilder UseLegacyRoutes(this IApplicationBuilder app)
    {
        return app.UseMiddleware<LegacyRouteMiddleware>();
    }
}