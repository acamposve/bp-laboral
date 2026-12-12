using Microsoft.AspNetCore.Http;

namespace Bplaboral.Web.Routing;

/// <summary>
/// One retired Razor screen and the React route that replaces it (constitution §8, A-004/UI-6,
/// approved 2026-12-11 in §12.6). <see cref="OldPath"/> is the Razor route as it was registered
/// on the deleted controller action; a <c>{parameter}</c> segment matches any single non-empty
/// segment and its value is deliberately not forwarded, because the React screen lists the
/// records and operates from there.
/// </summary>
public sealed record ReactRouteRedirect(string OldPath, string ReactPath);

/// <summary>
/// Approved old-to-new UI route map for the module-by-module Razor retirement. The target of
/// every row is a terminal React route under <c>/app</c>: no row points at another redirect, so
/// a client never has to follow a chain. Only read screens are listed; every retired Razor form
/// action moved to the versioned JSON API (<c>/api/v1</c>) — as of F5 that includes the salary-band
/// parameters and the compensation-result sales/budget inputs, so no Razor write path survives and
/// every row below is a plain screen redirect.
/// </summary>
public static class ReactRouteRedirects
{
    public const string ApprovalDecision = "A-004/UI-6";
    public const string ReactRoot = "/app";

    public static IReadOnlyList<ReactRouteRedirect> Routes { get; } =
    [
        // S1 dashboard: HomeController.Index (conventional "/Home/Index", the "/panel" route and
        // the one-segment "/home" form that relied on the default action).
        new("/Home/Index", "/app/panel"),
        new("/home", "/app/panel"),
        new("/panel", "/app/panel"),

        // S2 structure: OrganizationController.Index, JobDescriptionsController.Edit and
        // JobHierarchyController.Edit all resolved to /app/estructura, which lists departments,
        // jobs, descriptions and reporting lines. There is deliberately no "/cargos" row here:
        // the approved legacy catalogue already owns that path (R-047 maps it to
        // /app/estructura with the category query rule), so adding a row would never be reached.
        new("/organigrama", "/app/estructura"),
        new("/cargos/{jobId}/descripcion", "/app/estructura"),
        new("/cargos/{jobId}/jerarquia", "/app/estructura"),

        // S2 valuation: ValuationController.Index and .Edit.
        new("/valoracion", "/app/valoracion"),
        new("/valoracion/{jobRoleId}", "/app/valoracion"),

        // S3 salary bands: SalaryBandsController.Index and .Show (category is a filter the React
        // screen resolves itself, so the segment is not forwarded).
        new("/bandas", "/app/bandas"),
        new("/bandas/{category}", "/app/bandas"),

        // S3 results: CompensationResultsController.Index and .Show (the period is selected on
        // the React screen, so the identifier is not forwarded).
        new("/resultados", "/app/resultados"),
        new("/resultados/{periodId}", "/app/resultados"),

        // S3 payroll: PayrollController.Index and .Entries.
        new("/nominas", "/app/operaciones"),
        new("/nominas/{periodId}", "/app/operaciones"),

        // S4 benefits: BenefitsController.Index.
        new("/beneficios/matriz", "/app/beneficios"),

        // S5 performance: PerformanceController.Index, .Create and .Detail. The exact
        // "/desempeno/evaluaciones/nueva" row is matched before the "{id}" template.
        new("/desempeno/evaluaciones", "/app/desempeno"),
        new("/desempeno/evaluaciones/nueva", "/app/desempeno"),
        new("/desempeno/evaluaciones/{id}", "/app/desempeno"),

        // F6: the company, user-administration and content screens whose React replacement ships
        // with its own /api/v1 commands. The retired Razor forms are gone, so these are plain
        // screen redirects and the legacy catalogue targets the React route in one hop.
        new("/empresa/perfil", "/app/empresa"),
        new("/empresa/escalas", "/app/empresa"),
        new("/administracion/usuarios", "/app/administracion"),
        new("/catalogos/glosario", "/app/catalogos"),
        new("/catalogos/enlaces", "/app/catalogos"),

        // F7: the company onboarding flow, the two staged imports and the document section, each
        // with its own /api/v1 command (onboarding, multipart imports, multipart upload).
        new("/empresa/onboarding", "/app/empresa/onboarding"),
        new("/admin/importacion-slice2", "/app/importaciones"),
        new("/admin/importacion-beneficios", "/app/importaciones"),
        new("/catalogos/documentos", "/app/documentos"),
        // F7: the shared-catalog screen was already rendered by /app/catalogos since F5.
        new("/catalogos/compartidos", "/app/catalogos"),

        // F10 (UI-6 completed): the last Razor screens retire, so authentication, registration,
        // the account screen, the reference-data administration and the privacy page all have a
        // React destination. A challenge or an access-denied answer now points at those routes
        // (SecurityServiceCollectionExtensions), so a bookmarked Razor URL lands on the SPA.
        new("/cuenta/iniciar-sesion", "/app/sesion"),
        new("/cuenta/registro", "/app/registro"),
        new("/cuenta/acceso-denegado", "/app/acceso-denegado"),
        new("/cuenta/perfil", "/app/cuenta"),
        new("/admin/referencia", "/app/referencia"),
        new("/Home/Privacy", "/app/privacidad"),
    ];

    /// <summary>
    /// Matches a request path against the approved rows: exact (case-insensitive, as MVC routing
    /// is) first, then a single-parameter template. Query strings, trailing slashes and the
    /// identifier itself are ignored, so nothing from the old request is forwarded.
    /// </summary>
    public static bool TryMatch(string? path, out string reactPath)
    {
        reactPath = string.Empty;
        string normalized = Normalize(path);
        if (normalized.Length == 0)
        {
            return false;
        }

        foreach (ReactRouteRedirect redirect in Routes)
        {
            if (string.Equals(redirect.OldPath, normalized, StringComparison.OrdinalIgnoreCase))
            {
                reactPath = redirect.ReactPath;
                return true;
            }
        }

        foreach (ReactRouteRedirect redirect in Routes)
        {
            if (MatchesTemplate(redirect.OldPath, normalized))
            {
                reactPath = redirect.ReactPath;
                return true;
            }
        }

        return false;
    }

    /// <summary>Trailing-slash and case normalization; absolute or ambiguous paths never match.</summary>
    private static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        string normalized = path.Trim();
        if (normalized.Contains("://", StringComparison.Ordinal)
            || normalized.StartsWith("//", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return normalized.Split('?')[0].TrimEnd('/');
    }

    private static bool MatchesTemplate(string template, string normalized)
    {
        if (!template.Contains('{'))
        {
            return false;
        }

        string[] templateSegments = template.Split('/');
        string[] pathSegments = normalized.Split('/');
        if (templateSegments.Length != pathSegments.Length)
        {
            return false;
        }

        for (int index = 0; index < templateSegments.Length; index++)
        {
            string segment = templateSegments[index];
            if (segment.StartsWith('{') && segment.EndsWith('}'))
            {
                if (pathSegments[index].Length == 0)
                {
                    return false;
                }

                continue;
            }

            if (!string.Equals(segment, pathSegments[index], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>
/// Answers a permanent (301) redirect from a retired Razor screen to its React replacement. It
/// runs after the approved legacy catalogue and before tenant resolution, authorization and MVC,
/// so the old URL never renders a view, returns no body and forwards no query string: the
/// redirect cannot leak data. State-changing requests are not redirected, because a POST must
/// never be answered with a GET screen.
/// </summary>
public sealed class ReactRouteRedirectMiddleware
{
    private readonly RequestDelegate next;

    public ReactRouteRedirectMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            await this.next(context);
            return;
        }

        if (!ReactRouteRedirects.TryMatch(context.Request.Path.Value, out string reactPath))
        {
            await this.next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
        context.Response.Headers.Location = reactPath;
    }
}

/// <summary>Pipeline extension for the approved Razor-to-React route map.</summary>
public static class ReactRouteRedirectApplicationBuilderExtensions
{
    public static IApplicationBuilder UseReactRouteRedirects(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ReactRouteRedirectMiddleware>();
    }
}