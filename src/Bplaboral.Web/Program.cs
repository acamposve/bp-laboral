using System.Net;

using Bplaboral.ServiceDefaults;
using Bplaboral.Web.Configuration;
using Bplaboral.Web.Routing;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// API-only application (UI-6 is complete: no Razor view remains to render), with global
// antiforgery validation for every unsafe HTTP method. AddControllers() alone is not enough: the
// [ValidateAntiForgeryToken] filter is a ViewFeatures service, so without the MVC view services
// registered the attribute throws at request time instead of validating the token. Registering the
// services costs nothing now that no view exists, and the global filter keeps CSRF enforced even
// for a future action that forgets the attribute.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// OpenAPI contract for the versioned JSON API (A-004 rule 2; ADR 0003 §6). The generated
// document at /api/v1/openapi/v1.json is the contract from which the SPA's TypeScript
// client types are generated (frontend `npm run generate:api`). Only /api/v1 endpoints
// belong to the contract; legacy MVC routes are excluded from the document.
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        // Keep only paths under /api/v1 in the contract document.
        foreach (string path in document.Paths.Keys.Where(p => !p.StartsWith("/api/v1", StringComparison.Ordinal)).ToList())
        {
            document.Paths.Remove(path);
        }
        return Task.CompletedTask;
    }));

// PostgreSQL persistence baseline (T0-06a). Registers the DbContext only when
// ConnectionStrings:Default is supplied externally; otherwise the app runs without a database.
builder.Services.AddBplaboralPersistence(builder.Configuration);
builder.Services.AddBplaboralIdentity(builder.Configuration);

// Slice 1 baseline: cookie authentication, default deny, tenant claims, antiforgery,
// secure cookies/session and access to the current tenant context.
builder.Services.AddBplaboralSecurity(builder.Environment, builder.Configuration);
builder.Services.AddBplaboralRuntimeValidation(builder.Configuration, builder.Environment);

// The test Droplet terminates local TLS on a loopback reverse proxy. Trust X-Forwarded-*
// only from loopback proxy addresses: clear the broader framework defaults, allow exactly
// the two loopback addresses, and accept a single forwarding hop. X-Forwarded-Host is not
// trusted. This lets Request.IsHttps reflect the proxy's X-Forwarded-Proto without letting
// arbitrary clients spoof the scheme.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});

var app = builder.Build();

// Sanitized error handling in every environment: no exception text, SQL, or stack trace is
// returned to the client, and the handler cannot itself fail by re-executing a page.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    context.Response.ContentType = "text/plain; charset=utf-8";
    context.Response.Headers.CacheControl = "no-store";
    await context.Response.WriteAsync("server_error");
}));
// Must run before the HTTPS redirection and anything else that relies on Request.IsHttps.
app.UseForwardedHeaders();
app.UseBplaboralSecurityHeaders();
app.UseStatusCodePages(async statusContext =>
{
    HttpContext context = statusContext.HttpContext;
    if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        || context.Response.HasStarted
        || context.Response.ContentLength is > 0
        || context.Response.StatusCode is not (StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden))
    {
        return;
    }

    context.Response.ContentType = "application/problem+json; charset=utf-8";
    await context.Response.WriteAsJsonAsync(new ProblemDetails
    {
        Status = context.Response.StatusCode,
        Title = context.Response.StatusCode == StatusCodes.Status401Unauthorized ? "No autenticado" : "Prohibido",
        Detail = "La operación requiere una sesión y permisos válidos.",
    });
});
app.UseCanonicalHost();
app.UseW3CTraceContext();
app.UseCorrelationId();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// The SPA is served from the physical web root, not only from the static-web-assets manifest: the
// manifest is generated before the Vite output is copied, so relying on it alone served index.html
// while its hashed bundle 404'd (the SPA then never mounted, which the accessibility scan caught).
// UseStaticFiles short-circuits before routing, so these files win over the manifest entry.
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Legacy redirects must run after authentication so RequiresAuthentication legacy
// routes see the signed-in user (H-1) and before MVC so redirects win over endpoints.
app.UseLegacyRoutes();
app.UseReactRouteRedirects();
app.UseBplaboralTenantContext();
// A-003/D-06 fail-closed: no write reaches a reference/read-only tenant (83, 0, 1).
app.UseMiddleware<ReferenceTenantWriteGuardMiddleware>();
app.UseMiddleware<ExplicitPolicyMiddleware>();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapOpenApi("/api/v1/openapi/{documentName}.json");
// A-004 SPA shell: same-origin static React app, anonymous shell; data endpoints stay default-deny.
app.MapFallbackToFile("/app", "app/index.html").AllowAnonymous();
app.MapFallbackToFile("/app/{*path:nonfile}", "app/index.html").AllowAnonymous();

app.MapDefaultEndpoints();

// F0 (ADR 0003): build-time OpenAPI document emission. `dotnet <dll> --write-openapi <path>`
// writes the /api/v1 contract document and exits without starting the server, so the
// frontend TypeScript types can be generated in CI and locally without a listening port.
// The document provider is registered by AddOpenApi as a keyed service per document name;
// serialization uses the Microsoft.OpenApi writer (OpenApi 2.x is not STJ-serializable).
if (args is ["--write-openapi", string outputPath])
{
    using var scope = app.Services.CreateScope();
    var documentProvider = scope.ServiceProvider.GetRequiredKeyedService<Microsoft.AspNetCore.OpenApi.IOpenApiDocumentProvider>("v1");
    var document = await documentProvider.GetOpenApiDocumentAsync(CancellationToken.None);
    await using var stream = System.IO.File.Create(outputPath);
    await document.SerializeAsJsonAsync(stream, Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0);
    return;
}

app.Run();

public partial class Program
{
}