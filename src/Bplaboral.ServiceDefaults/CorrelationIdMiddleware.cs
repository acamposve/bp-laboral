using System.Diagnostics;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Accepts a safe correlation header or generates an opaque correlation ID,
/// propagates it on the response, and exposes it to PII-safe log entries.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";

    private static readonly Regex SafeCorrelationId = new(
        @"^[A-Za-z0-9._-]{1,64}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string? candidate = context.Request.Headers[HeaderName].FirstOrDefault();
        string correlationId = candidate is not null && SafeCorrelationId.IsMatch(candidate)
            ? candidate
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        CorrelationContext.Current = correlationId;

        try
        {
            await _next(context);
        }
        finally
        {
            CorrelationContext.Current = null;
        }
    }
}

/// <summary>Pipeline extension for correlation ID propagation.</summary>
public static class CorrelationIdApplicationBuilderExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CorrelationIdMiddleware>();
    }
}