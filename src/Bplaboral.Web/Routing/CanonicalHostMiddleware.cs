using Microsoft.AspNetCore.Http;

namespace Bplaboral.Web.Routing;

/// <summary>
/// When <c>Routing:CanonicalHost</c> is configured, forces HTTPS and the canonical host.
/// The destination comes only from configuration, never from a request header or returnUrl.
/// </summary>
public sealed class CanonicalHostMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string? _canonicalHost;

    public CanonicalHostMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _canonicalHost = configuration["Routing:CanonicalHost"];
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (string.IsNullOrWhiteSpace(_canonicalHost)
            || (context.Request.IsHttps
                && string.Equals(context.Request.Host.Host, _canonicalHost, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        string path = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.StatusCode = StatusCodes.Status308PermanentRedirect;
        context.Response.Headers.Location = $"https://{_canonicalHost}{path}";
    }
}

/// <summary>Pipeline extension for canonical host enforcement.</summary>
public static class CanonicalHostApplicationBuilderExtensions
{
    public static IApplicationBuilder UseCanonicalHost(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CanonicalHostMiddleware>();
    }
}