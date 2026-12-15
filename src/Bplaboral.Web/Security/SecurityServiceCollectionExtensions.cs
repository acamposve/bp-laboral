using System.Threading.RateLimiting;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Tenancy;
using Bplaboral.Web.Authorization;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bplaboral.Web.Security;

/// <summary>
/// Slice 1 security baseline: cookie authentication, default deny, explicit resource/action
/// policies, tenant resolution, antiforgery and secure cookie defaults.
/// </summary>
public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddBplaboralSecurity(
        this IServiceCollection services,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(configuration);

        // Secure by default in deployed environments; local HTTP development uses the request
        // scheme so the developer loop works. Production cookies remain HTTPS-only.
        CookieSecurePolicy cookieSecurePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        // __Host- cookies require Secure; local HTTP development uses unprefixed names so the
        // browser/test clients can store them. Deployed environments keep the hardened names.
        string cookiePrefix = environment.IsDevelopment() ? string.Empty : "__Host-";

        // H-2: the key ring must live outside the app directory at a configured absolute path.
        // Development falls back to a local folder under the content root; in deployed
        // environments a missing or relative DataProtection:KeyRingPath is rejected at startup
        // by the runtime configuration validation (CONFIG_DATA_PROTECTION_MISSING), which runs
        // before any request is served, so the fallback here is never used in production.
        string dataProtectionKeyRingPath = environment.IsDevelopment()
            ? Path.Combine(environment.ContentRootPath, "keys")
            : configuration["DataProtection:KeyRingPath"]
                ?? Path.Combine(environment.ContentRootPath, "keys");

        // Fail fast in deployed environments when the key ring directory is not usable:
        // otherwise the first cookie/antiforgery operation (e.g. POST sign-in) fails with a
        // generic 500 InvalidOperationException while /alive and static files keep working.
        // The message carries only the configuration key, never the path value or any secret.
        if (!environment.IsDevelopment())
        {
            string configuredKeyRingPath = configuration["DataProtection:KeyRingPath"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(configuredKeyRingPath)
                || !Path.IsPathRooted(configuredKeyRingPath)
                || !Directory.Exists(configuredKeyRingPath))
            {
                throw new InvalidOperationException(
                    "DataProtection:KeyRingPath must point to an existing directory in deployed environments (CONFIG_DATA_PROTECTION_KEYRING_UNAVAILABLE).");
            }

            try
            {
                string probe = Path.Combine(configuredKeyRingPath, $".probe-{Guid.NewGuid():N}");
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    "DataProtection:KeyRingPath is not writable by the service account in deployed environments (CONFIG_DATA_PROTECTION_KEYRING_UNAVAILABLE).",
                    exception);
            }
        }

        services.AddHttpContextAccessor();
        services.AddMemoryCache();

        // M-1: throttle credential endpoints. Fixed window per remote address keeps brute
        // force and trial-farming off the login/registration paths without a distributed store.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
        });

        services.AddScoped<ITenantContextAccessor, HttpTenantContextAccessor>();
        services.AddScoped<Bplaboral.Application.Departments.ICurrentUserAccessor, HttpCurrentUserAccessor>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // H-2: persist the key ring at the configured path so cookies survive restarts and
        // multi-instance deployments share keys; the application name isolates key usage.
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyRingPath))
            .SetApplicationName("Bplaboral");

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = cookiePrefix + "bplaboral.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.SlidingExpiration = false;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                // UI-6 completed in F10: no Razor screen remains, so a challenge lands on the SPA's own
                // sign-in route instead of a deleted page.
                options.LoginPath = "/app/sesion";
                options.AccessDeniedPath = "/app/acceso-denegado";

                // H-4: reject tickets whose security stamp no longer matches the stored user
                // (role/status/password/email changed) so deactivation or a role ceiling drop
                // revokes active sessions immediately. A short-lived cache avoids a database
                // hit on every request; the cache window bounds revocation latency.
                options.Events.OnValidatePrincipal = context =>
                {
                    return SecurityStampValidator.ValidateAsync(context);
                };

                // API callers get explicit status codes; browser pages keep the login redirect.
                options.Events.OnRedirectToLogin = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization(options =>
        {
            // Default deny: every endpoint requires an authenticated principal unless it is
            // explicitly marked AllowAnonymous (health, error, login later).
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(AuthorizationPolicies.Authenticated, policy =>
                policy.RequireAuthenticatedUser());

            options.AddPolicy(AuthorizationPolicies.CustomerTenant, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(TenantClaimTypes.TenantKind, "Customer"));

            // The catalog is the only source of resource/action policies; unknown pairs have
            // no policy and therefore cannot authorize.
            foreach (PolicyDefinition definition in PolicyCatalog.All)
            {
                if (definition.PlatformAdminOnly)
                {
                    options.AddPolicy(definition.Name, policy =>
                        policy.RequireAuthenticatedUser()
                            .RequireRole(TenantClaimTypes.PlatformAdminRole));
                }
                else
                {
                    options.AddPolicy(definition.Name, policy =>
                    {
                        policy.RequireAuthenticatedUser();
                        policy.AddRequirements(new PermissionRequirement(definition.Name));
                    });
                }
            }
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = cookiePrefix + "bplaboral.af";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = cookieSecurePolicy;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });


        return services;
    }
}