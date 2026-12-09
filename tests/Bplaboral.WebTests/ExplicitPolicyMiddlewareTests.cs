using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Bplaboral.WebTests;

/// <summary>
/// Runtime complement to the static coverage test: a controller action without an explicit
/// policy is denied before MVC can execute it.
/// </summary>
public sealed class ExplicitPolicyMiddlewareTests
{
    [Fact]
    public async Task Controller_action_without_policy_is_forbidden()
    {
        bool nextCalled = false;
        var middleware = new ExplicitPolicyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        DefaultHttpContext context = CreateContext(new ControllerActionDescriptor());

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.False(nextCalled);
    }

    [Fact]
    public async Task Controller_action_with_explicit_policy_continues()
    {
        bool nextCalled = false;
        var middleware = new ExplicitPolicyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        DefaultHttpContext context = CreateContext(
            new ControllerActionDescriptor(),
            new AuthorizeAttribute { Policy = "Companies.Read" });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.NotEqual(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task Allow_anonymous_controller_action_continues()
    {
        bool nextCalled = false;
        var middleware = new ExplicitPolicyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        DefaultHttpContext context = CreateContext(
            new ControllerActionDescriptor(),
            new AllowAnonymousAttribute());

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    private static DefaultHttpContext CreateContext(params object[] metadata)
    {
        var context = new DefaultHttpContext();
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(metadata),
            "test"));
        return context;
    }
}