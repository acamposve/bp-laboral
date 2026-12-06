using System.Diagnostics;

using Bplaboral.ServiceDefaults;

using Microsoft.AspNetCore.Http;

namespace Bplaboral.WebTests;

public sealed class W3CTraceContextMiddlewareTests
{
    private const string TraceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";

    [Fact]
    public async Task ValidTraceParent_IsAcceptedAndBecomesTheCurrentActivityParent()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[W3CTraceContextMiddleware.TraceParentHeader] = TraceParent;
        context.Request.Headers[W3CTraceContextMiddleware.TraceStateHeader] = "vendor=value";
        string? observedTraceId = null;
        var middleware = new W3CTraceContextMiddleware(_ =>
        {
            observedTraceId = Activity.Current?.TraceId.ToString();
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.Equal("4bf92f3577b34da6a3ce929d0e0e4736", observedTraceId);
    }

    [Fact]
    public async Task InvalidTraceParent_IsIgnored()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[W3CTraceContextMiddleware.TraceParentHeader] = "not-a-traceparent";
        bool sawActivity = false;
        var middleware = new W3CTraceContextMiddleware(_ =>
        {
            sawActivity = Activity.Current is not null;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(sawActivity);
    }
}