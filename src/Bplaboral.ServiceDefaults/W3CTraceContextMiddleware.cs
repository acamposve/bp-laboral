using System.Diagnostics;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Accepts a valid W3C <c>traceparent</c>/<c>tracestate</c> pair when the host has not already
/// created an Activity, and starts a request Activity with that parent. ASP.NET Core/OpenTelemetry
/// normally performs extraction; this middleware makes the contract explicit and testable.
/// Invalid headers are ignored, never trusted.
/// </summary>
public sealed class W3CTraceContextMiddleware
{
    public const string TraceParentHeader = "traceparent";
    public const string TraceStateHeader = "tracestate";

    private readonly RequestDelegate _next;

    public W3CTraceContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string? traceParent = context.Request.Headers[TraceParentHeader].FirstOrDefault();
        string? traceState = context.Request.Headers[TraceStateHeader].FirstOrDefault();

        if (Activity.Current is null
            && ActivityContext.TryParse(traceParent, traceState, out ActivityContext parent))
        {
            using var activity = new Activity("bplaboral.request");
            activity.SetParentId(parent.TraceId, parent.SpanId, parent.TraceFlags);
            activity.Start();
            try
            {
                await _next(context);
            }
            finally
            {
                activity.Stop();
            }

            return;
        }

        await _next(context);
    }
}

/// <summary>Pipeline extension for explicit W3C trace-context acceptance.</summary>
public static class W3CTraceContextApplicationBuilderExtensions
{
    public static IApplicationBuilder UseW3CTraceContext(this IApplicationBuilder app)
    {
        return app.UseMiddleware<W3CTraceContextMiddleware>();
    }
}