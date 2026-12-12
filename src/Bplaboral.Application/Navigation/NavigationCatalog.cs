using Bplaboral.Application.Authorization;

namespace Bplaboral.Application.Navigation;

/// <summary>One menu entry, authorized only through its explicit policy.</summary>
public sealed record NavigationItem(string Label, string Path, string Policy);

/// <summary>
/// The destinations of the SPA, each with the policy that gates it. Since F10 there is no Razor
/// layout to render this list, so it is no longer a view model: it is the machine-checked map of
/// "screen → policy" that <see cref="AuthorizationPolicyCatalogTests"/> validates, which keeps the
/// claim "no screen is reachable without an explicit policy" verifiable now that the markup is in
/// React. Every path is a terminal <c>/app</c> route; the retired Razor routes are not listed.
/// </summary>
public static class NavigationCatalog
{
    private static readonly NavigationItem[] Items =
    [
        new("Panel", "/app/panel", AuthorizationPolicies.Authenticated),
        new("Contexto de tenant", "/app/tenant", AuthorizationPolicies.Authenticated),
        new("Configurar empresa", "/app/empresa/onboarding", AuthorizationPolicies.CompaniesCreate),
        new("Empresa", "/app/empresa", AuthorizationPolicies.CompaniesRead),
        new("Usuarios", "/app/administracion", AuthorizationPolicies.UsersRead),
        new("Catálogos compartidos", "/app/catalogos", AuthorizationPolicies.SharedCatalogRead),
        new("Documentos", "/app/documentos", AuthorizationPolicies.DocumentsRead),
        new("Importaciones por etapas", "/app/importaciones", AuthorizationPolicies.PlatformManage),
        new("Enlaces", "/app/catalogos/enlaces", AuthorizationPolicies.LinksRead),
        new("Glosario", "/app/catalogos/glosario", AuthorizationPolicies.GlossaryRead),
        new("Datos de referencia", "/app/referencia", AuthorizationPolicies.ReferenceDataRead),
        new("Estructura", "/app/estructura", AuthorizationPolicies.DepartmentsRead),
        new("Valoración", "/app/valoracion", AuthorizationPolicies.ValuationRead),
        new("Bandas salariales", "/app/bandas", AuthorizationPolicies.SalaryBandsRead),
        new("Resultados", "/app/resultados", AuthorizationPolicies.ResultsRead),
        new("Operaciones", "/app/operaciones", AuthorizationPolicies.PayrollRead),
        new("Beneficios", "/app/beneficios", AuthorizationPolicies.BenefitsRead),
        new("Desempeño", "/app/desempeno", AuthorizationPolicies.PerformanceRead),
        new("Mi cuenta", "/app/cuenta", AuthorizationPolicies.ProfileRead),
    ];

    public static IReadOnlyList<NavigationItem> All => Items;
}