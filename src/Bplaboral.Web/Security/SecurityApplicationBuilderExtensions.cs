namespace Bplaboral.Web.Security;

/// <summary>Small, non-configurable response-header baseline for Slice 1.</summary>
public static class SecurityApplicationBuilderExtensions
{
    public static IApplicationBuilder UseBplaboralSecurityHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            // M-4/A-006: strict CSP. Emotion (the MUI styling engine) injects runtime style
            // elements, so `style-src` is the one deliberate exception. Scripts, images, fonts,
            // connections and form targets stay same-origin; frame-ancestors 'none' doubles
            // X-Frame-Options for modern browsers.
            context.Response.Headers["Content-Security-Policy"] =
                "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
                "font-src 'self'; connect-src 'self'; form-action 'self'; frame-ancestors 'none'; " +
                "base-uri 'self'; object-src 'none'";

            await next(context);
        });
    }

    public static IApplicationBuilder UseBplaboralTenantContext(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<TenantContextMiddleware>();
    }
}