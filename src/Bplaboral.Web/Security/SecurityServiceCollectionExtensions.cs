using Bplaboral.Application.Authorization;
using Bplaboral.Application.Tenancy;
using Bplaboral.Web.Authorization;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace Bplaboral.Web.Security;

/// <summary>
/// Slice 1 security baseline: cookie authentication, default deny, explicit resource/action
/// policies, tenant resolution, antiforgery and secure cookie defaults.
/// </summary>
public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddBplaboralSecurity(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(environment);

        // Secure by default in deployed environments; local HTTP development uses the request
        // scheme so the developer loop works. Production cookies remain HTTPS-only.
        CookieSecurePolicy cookieSecurePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        // __Host- cookies require Secure; local HTTP development uses unprefixed names so the
        // browser/test client can store them. Deployed environments keep the hardened names.
        string cookiePrefix = environment.IsDevelopment() ? string.Empty : "__Host-";

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContextAccessor, HttpTenantContextAccessor>();
        services.AddScoped<Bplaboral.Application.Departments.ICurrentUserAccessor, HttpCurrentUserAccessor>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = cookiePrefix + "bplaboral.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.SlidingExpiration = false;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.LoginPath = "/cuenta/iniciar-sesion";
                options.AccessDeniedPath = "/cuenta/acceso-denegado";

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

        services.AddScoped<Navigation.NavigationBuilder>();

        return services;
    }
}