using Bplaboral.Application.Authorization;

namespace Bplaboral.Application.Navigation;

/// <summary>One menu entry, authorized only through its explicit policy.</summary>
public sealed record NavigationItem(string Label, string Path, string Policy);

/// <summary>Slice 1 navigation. Every item names a policy; there is no unpolicied entry.</summary>
public static class NavigationCatalog
{
    private static readonly NavigationItem[] Items =
    [
        new("Empresas", "/empresas", AuthorizationPolicies.CompaniesRead),
        new("Configurar empresa", "/empresa/onboarding", AuthorizationPolicies.CompaniesCreate),
        new("Usuarios", "/usuarios", AuthorizationPolicies.UsersRead),
        new("Roles", "/roles", AuthorizationPolicies.RolesRead),
        new("Catálogos compartidos", "/catalogos/compartidos", AuthorizationPolicies.SharedCatalogRead),
        new("Documentos", "/catalogos/documentos", AuthorizationPolicies.DocumentsRead),
        new("Enlaces", "/catalogos/enlaces", AuthorizationPolicies.LinksRead),
        new("Glosario", "/catalogos/glosario", AuthorizationPolicies.GlossaryRead),
        new("Datos de referencia", "/admin/referencia", AuthorizationPolicies.ReferenceDataRead),
        new("Valoración", "/valoracion", AuthorizationPolicies.ValuationRead),
        new("Bandas salariales", "/bandas", AuthorizationPolicies.SalaryBandsRead),
        new("Resultados", "/resultados", AuthorizationPolicies.ResultsRead),
        new("Beneficios", "/beneficios/matriz", AuthorizationPolicies.BenefitsRead),
        new("Desempeño", "/desempeno/evaluaciones", AuthorizationPolicies.PerformanceRead),
        new("Mi perfil", "/cuenta/perfil", AuthorizationPolicies.ProfileRead),
    ];

    public static IReadOnlyList<NavigationItem> All => Items;
}