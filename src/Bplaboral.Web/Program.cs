using Bplaboral.ServiceDefaults;
using Bplaboral.Web.Configuration;
using Bplaboral.Web.Routing;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// MVC with global antiforgery validation for every unsafe HTTP method. Controllers may opt
// out only where a protocol explicitly requires it (none in Slice 1).
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// PostgreSQL persistence baseline (T0-06a). Registers the DbContext only when
// ConnectionStrings:Default is supplied externally; otherwise the app runs without a database.
builder.Services.AddBplaboralPersistence(builder.Configuration);
builder.Services.AddBplaboralIdentity(builder.Configuration);

// Slice 1 baseline: cookie authentication, default deny, tenant claims, antiforgery,
// secure cookies/session and access to the current tenant context.
builder.Services.AddBplaboralSecurity(builder.Environment, builder.Configuration);
builder.Services.AddBplaboralRuntimeValidation(builder.Configuration, builder.Environment);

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
app.UseBplaboralSecurityHeaders();
app.UseCanonicalHost();
app.UseW3CTraceContext();
app.UseCorrelationId();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Legacy redirects must run after authentication so RequiresAuthentication legacy
// routes see the signed-in user (H-1) and before MVC so redirects win over endpoints.
app.UseLegacyRoutes();
app.UseBplaboralTenantContext();
app.UseMiddleware<ExplicitPolicyMiddleware>();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapDefaultEndpoints();

app.Run();

public partial class Program
{
}