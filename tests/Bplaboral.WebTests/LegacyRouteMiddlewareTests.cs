using System.Security.Claims;

using Bplaboral.Web.Routing;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Bplaboral.WebTests;

public sealed class LegacyRouteMiddlewareTests
{
    [Fact]
    public async Task EveryApprovedRoute_HasACompatibilityOutcome()
    {
        foreach (LegacyRoute route in LegacyRouteCatalog.Routes)
        {
            var context = CreateContext(route.LegacyPath, QueryFor(route), authenticated: true);
            bool nextCalled = false;
            var middleware = new LegacyRouteMiddleware(_ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            });

            await middleware.InvokeAsync(context);

            Assert.False(nextCalled, route.Id);
            if (route.PolicyDeferred || route.Kind == LegacyRouteKind.NotMigrated)
            {
                Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
            }
            else if (route.Kind == LegacyRouteKind.Direct)
            {
                Assert.Equal(StatusCodes.Status501NotImplemented, context.Response.StatusCode);
            }
            else
            {
                Assert.Equal(route.StatusCode, context.Response.StatusCode);
                Assert.False(string.IsNullOrWhiteSpace(context.Response.Headers.Location), route.Id);
                Assert.StartsWith("/", context.Response.Headers.Location.ToString(), StringComparison.Ordinal);
                Assert.DoesNotContain("://", context.Response.Headers.Location.ToString(), StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task PublicRoot_RedirectsToTheSpaSignIn()
    {
        var context = CreateContext("/", QueryString.Empty, authenticated: false);
        var middleware = new LegacyRouteMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        // F10: the Razor sign-in page is gone, so the legacy entry point targets the SPA route and
        // never the retired /cuenta/iniciar-sesion screen.
        Assert.Equal("/app/sesion", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task SessionRoute_RequiresAuthenticationBeforeRedirecting()
    {
        var anonymous = CreateContext("/dashboard", QueryString.Empty, authenticated: false);
        var middleware = new LegacyRouteMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(anonymous);
        Assert.Equal(StatusCodes.Status401Unauthorized, anonymous.Response.StatusCode);

        var authenticated = CreateContext("/dashboard", QueryString.Empty, authenticated: true);
        await middleware.InvokeAsync(authenticated);
        Assert.Equal(StatusCodes.Status302Found, authenticated.Response.StatusCode);
        Assert.Equal("/app/panel", authenticated.Response.Headers.Location.ToString());
    }

    [Theory]
    [InlineData("/insert-empresa/save.php")]
    [InlineData("/uploads/legacy-file.pdf")]
    [InlineData("/down/formato.xlsx")]
    [InlineData("/escalas/leyesdocumentos2.zip")]
    public async Task NotMigratedAndDeferredRoutes_Return404(string path)
    {
        var context = CreateContext(path, QueryString.Empty, authenticated: true);
        var middleware = new LegacyRouteMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task DirectEndpoint_IsExplicitlyNotImplemented()
    {
        var context = CreateContext("/usuarios/data_permisos.php", QueryString.Empty, authenticated: true);
        var middleware = new LegacyRouteMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status501NotImplemented, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnmappedPath_ContinuesToTheNormalPipeline()
    {
        var context = CreateContext("/not-in-the-approved-inventory", QueryString.Empty, authenticated: false);
        bool nextCalled = false;
        var middleware = new LegacyRouteMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task CanonicalHost_ForcesHttpsAndConfiguredHostOnly()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Routing:CanonicalHost"] = "canonical.example"
            })
            .Build();

        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("legacy.example");
        context.Request.Path = "/login";
        context.Request.QueryString = new QueryString("?x=1");
        var middleware = new CanonicalHostMiddleware(_ => Task.CompletedTask, configuration);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status308PermanentRedirect, context.Response.StatusCode);
        Assert.Equal("https://canonical.example/login?x=1", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task CanonicalHost_AllowsTheConfiguredHttpsHost()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Routing:CanonicalHost"] = "canonical.example"
            })
            .Build();

        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("canonical.example");
        context.Request.Path = "/Home/Privacy";
        bool nextCalled = false;
        var middleware = new CanonicalHostMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        }, configuration);

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    private static DefaultHttpContext CreateContext(string path, QueryString query, bool authenticated)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.QueryString = query;
        if (authenticated)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "synthetic-user")],
                authenticationType: "Synthetic"));
        }

        return context;
    }

    private static QueryString QueryFor(LegacyRoute route)
    {
        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.MapCategory))
        {
            return new QueryString("?ca=1");
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.JobAction))
        {
            return new QueryString("?ca=1&new=1");
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.IdPath))
        {
            return new QueryString("?id=1");
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.IdcPath))
        {
            return new QueryString("?idc=1");
        }

        return QueryString.Empty;
    }
}