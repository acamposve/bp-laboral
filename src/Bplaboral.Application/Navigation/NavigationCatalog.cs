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
        new("Configurar empresa", "/app/empresa/onboarding", AuthorizationPolicies.CompaniesCreate),
        new("Usuarios", "/app/administracion", AuthorizationPolicies.UsersRead),
        new("Roles", "/roles", AuthorizationPolicies.RolesRead),
        new("Catálogos compartidos", "/app/catalogos", AuthorizationPolicies.SharedCatalogRead),
        new("Documentos", "/app/documentos", AuthorizationPolicies.DocumentsRead),
        new("Importaciones por etapas", "/app/importaciones", AuthorizationPolicies.PlatformManage),
        new("Enlaces", "/app/catalogos/enlaces", AuthorizationPolicies.LinksRead),
        new("Glosario", "/app/catalogos/glosario", AuthorizationPolicies.GlossaryRead),
        new("Datos de referencia", "/admin/referencia", AuthorizationPolicies.ReferenceDataRead),
        new("Valoración", "/app/valoracion", AuthorizationPolicies.ValuationRead),
        new("Bandas salariales", "/app/bandas", AuthorizationPolicies.SalaryBandsRead),
        new("Resultados", "/app/resultados", AuthorizationPolicies.ResultsRead),
        new("Beneficios", "/app/beneficios", AuthorizationPolicies.BenefitsRead),
        new("Desempeño", "/app/desempeno", AuthorizationPolicies.PerformanceRead),
        new("Mi perfil", "/cuenta/perfil", AuthorizationPolicies.ProfileRead),
    ];

    public static IReadOnlyList<NavigationItem> All => Items;
}