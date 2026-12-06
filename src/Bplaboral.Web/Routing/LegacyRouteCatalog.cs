namespace Bplaboral.Web.Routing;

/// <summary>Kind of compatibility decision recorded in ROUTE_INVENTORY.md.</summary>
public enum LegacyRouteKind { Direct, Redirect, NotMigrated }

/// <summary>Approved query/action mapping for a legacy route.</summary>
[Flags]
public enum LegacyQueryPolicy { None = 0, MapCategory = 1, IdPath = 2, IdcPath = 4, JobAction = 8, PreserveFilters = 16 }

/// <summary>One approved legacy compatibility route (T0-12-ROUTES-001).</summary>
public sealed record LegacyRoute(
    string Id,
    string LegacyPath,
    LegacyRouteKind Kind,
    string? TargetPath,
    int? StatusCode,
    LegacyQueryPolicy QueryPolicy,
    bool RequiresAuthentication,
    bool PolicyDeferred,
    bool IsPrefix = false);

/// <summary>The approved 100-row compatibility catalogue.</summary>
public static class LegacyRouteCatalog
{
    public const string ApprovalDecision = "T0-12-ROUTES-001";
    public const string ApprovalDate = "2026-12-06";
    public const string ApprovalInventorySha = "8decf40ca3e4793cde6f0921c18132aad36d3575";

    public static IReadOnlyList<LegacyRoute> Routes { get; } =
    [
        new("R-001", "/", LegacyRouteKind.Redirect, "/cuenta/iniciar-sesion", 302, LegacyQueryPolicy.None, false, false, false),
        new("R-002", "/login", LegacyRouteKind.Redirect, "/cuenta/iniciar-sesion", 302, LegacyQueryPolicy.None, false, false, false),
        new("R-003", "/registration", LegacyRouteKind.Redirect, "/cuenta/registro", 302, LegacyQueryPolicy.None, false, true, false),
        new("R-004", "/layouts/logout", LegacyRouteKind.Redirect, "/cuenta/salir", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-005", "/destroy_session.php", LegacyRouteKind.Redirect, "/cuenta/salir", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-006", "/dashboard", LegacyRouteKind.Redirect, "/panel", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-007", "/insert-empresa", LegacyRouteKind.Redirect, "/empresa/registro", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-008", "/insert-empresa/saveempresa.php", LegacyRouteKind.Redirect, "/empresa/registro", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-009", "/insert-empresa/save.php", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-010", "/empresa", LegacyRouteKind.Redirect, "/empresa/perfil", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-011", "/empresa/save.php", LegacyRouteKind.Redirect, "/empresa/perfil", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-012", "/usuarios", LegacyRouteKind.Redirect, "/administracion/usuarios", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-013", "/usuarios/save.php", LegacyRouteKind.Redirect, "/administracion/usuarios", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-014", "/usuarios/data_permisos.php", LegacyRouteKind.Direct, "/administracion/usuarios/{id}/permisos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-015", "/perfil-usuario", LegacyRouteKind.Redirect, "/cuenta/perfil", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-016", "/perfil-usuario/save.php", LegacyRouteKind.Redirect, "/cuenta/perfil", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-017", "/actividades", LegacyRouteKind.Redirect, "/catalogos/actividades", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-018", "/actividades/save.php", LegacyRouteKind.Redirect, "/catalogos/actividades", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-019", "/sectores", LegacyRouteKind.Redirect, "/catalogos/sectores", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-020", "/sectores/save.php", LegacyRouteKind.Redirect, "/catalogos/sectores", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-021", "/productos-servicios", LegacyRouteKind.Redirect, "/catalogos/productos-servicios", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-022", "/productos-servicios/save.php", LegacyRouteKind.Redirect, "/catalogos/productos-servicios", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-023", "/frecuencias", LegacyRouteKind.Redirect, "/catalogos/frecuencias", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-024", "/frecuencias/save.php", LegacyRouteKind.Redirect, "/catalogos/frecuencias", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-025", "/nivel-empresarial", LegacyRouteKind.Redirect, "/catalogos/niveles-empresariales", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-026", "/nivel-empresarial/save.php", LegacyRouteKind.Redirect, "/catalogos/niveles-empresariales", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-027", "/relacion-externa", LegacyRouteKind.Redirect, "/catalogos/relaciones-externas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-028", "/relacion-externa/save.php", LegacyRouteKind.Redirect, "/catalogos/relaciones-externas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-029", "/glosario", LegacyRouteKind.Redirect, "/catalogos/glosario", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-030", "/glosario/save.php", LegacyRouteKind.Redirect, "/catalogos/glosario", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-031", "/links", LegacyRouteKind.Redirect, "/catalogos/links", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-032", "/links/save.php", LegacyRouteKind.Redirect, "/catalogos/links", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-033", "/leyesdocumentos", LegacyRouteKind.Redirect, "/catalogos/documentos", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-034", "/leyesdocumentos/save.php", LegacyRouteKind.Redirect, "/catalogos/documentos", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-035", "/leyesdocumentos2", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-036", "/leyesdocumentos2/save.php", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-037", "/view-glosario", LegacyRouteKind.Redirect, "/catalogos/glosario/ver", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-038", "/view-glosario/save.php", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-039", "/view-links", LegacyRouteKind.Redirect, "/catalogos/links/ver", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-040", "/view-links/save.php", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-041", "/uploads", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, true),
        new("R-042", "/departamentos", LegacyRouteKind.Redirect, "/organizacion/departamentos?categoria=administrativo", 302, LegacyQueryPolicy.MapCategory, true, false, false),
        new("R-043", "/departamentos/save.php", LegacyRouteKind.Redirect, "/organizacion/departamentos", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-044", "/escalas", LegacyRouteKind.Redirect, "/organizacion/escalas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-045", "/escalas/save.php", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, true, false, false),
        new("R-046", "/escalas/saveesacalas.php", LegacyRouteKind.Redirect, "/organizacion/escalas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-047", "/cargos", LegacyRouteKind.Redirect, "/organizacion/cargos", 302, LegacyQueryPolicy.MapCategory | LegacyQueryPolicy.JobAction, true, false, false),
        new("R-048", "/cargos/save.php", LegacyRouteKind.Redirect, "/organizacion/cargos", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-049", "/cargos/descripcion-cargo-administrativo.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{id}/descripcion?categoria=administrativo", 302, LegacyQueryPolicy.IdPath, true, false, false),
        new("R-050", "/cargos/descripcion-cargo-taller.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{id}/descripcion?categoria=taller", 302, LegacyQueryPolicy.IdPath, true, false, false),
        new("R-051", "/cargos/savedescripcion.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{id}/descripcion", 302, LegacyQueryPolicy.IdPath, true, false, false),
        new("R-052", "/cargos/savedescripciontaller.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{id}/descripcion", 302, LegacyQueryPolicy.IdPath, true, false, false),
        new("R-053", "/cargos/valoracion-adm.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{idc}/valoracion?categoria=administrativo", 302, LegacyQueryPolicy.IdcPath, true, false, false),
        new("R-054", "/cargos/valoracion-taller.php", LegacyRouteKind.Redirect, "/organizacion/cargos/{idc}/valoracion?categoria=taller", 302, LegacyQueryPolicy.IdcPath, true, false, false),
        new("R-055", "/cargos/buscar_grado.php", LegacyRouteKind.Direct, "/organizacion/cargos/valoracion/grado?categoria=administrativo", null, LegacyQueryPolicy.None, true, false, false),
        new("R-056", "/matriz-nomina", LegacyRouteKind.Redirect, "/compensacion/nomina", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-057", "/matriz-nomina/save.php", LegacyRouteKind.Redirect, "/compensacion/nomina", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-058", "/matriz-nomina/importar.php", LegacyRouteKind.Direct, "/compensacion/nomina/importar", null, LegacyQueryPolicy.None, true, false, false),
        new("R-059", "/matriz-nomina/data.php", LegacyRouteKind.Direct, "/compensacion/nomina/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-060", "/matriz-nomina/datos_grafica.php", LegacyRouteKind.Direct, "/compensacion/nomina/grafica", null, LegacyQueryPolicy.None, true, false, false),
        new("R-061", "/matriz-jerarquizacion", LegacyRouteKind.Redirect, "/compensacion/bandas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-062", "/matriz-jerarquizacion/save.php", LegacyRouteKind.Redirect, "/compensacion/bandas", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-063", "/matriz-jerarquizacion/matriz.php", LegacyRouteKind.Direct, "/compensacion/bandas/matriz", null, LegacyQueryPolicy.None, true, false, false),
        new("R-064", "/matriz-jerarquizacion/data.php", LegacyRouteKind.Direct, "/compensacion/bandas/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-065", "/matriz-jerarquizacion/datos_grafica.php", LegacyRouteKind.Direct, "/compensacion/bandas/grafica", null, LegacyQueryPolicy.None, true, false, false),
        new("R-066", "/matriz-jerarquizacion/datos_indicadores.php", LegacyRouteKind.Direct, "/compensacion/bandas/indicadores", null, LegacyQueryPolicy.None, true, false, false),
        new("R-067", "/matriz-resultados", LegacyRouteKind.Redirect, "/compensacion/resultados", 302, LegacyQueryPolicy.PreserveFilters, true, false, false),
        new("R-068", "/matriz-resultados/matriz.php", LegacyRouteKind.Direct, "/compensacion/resultados/matriz", null, LegacyQueryPolicy.None, true, false, false),
        new("R-069", "/matriz-resultados/percentiles.php", LegacyRouteKind.Direct, "/compensacion/resultados/percentiles", null, LegacyQueryPolicy.None, true, false, false),
        new("R-070", "/matriz-resultados/indicadores.php", LegacyRouteKind.Direct, "/compensacion/resultados/indicadores", null, LegacyQueryPolicy.None, true, false, false),
        new("R-071", "/matriz-resultados/data.php", LegacyRouteKind.Direct, "/compensacion/resultados/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-072", "/matriz-resultados/datos_grafica.php", LegacyRouteKind.Direct, "/compensacion/resultados/grafica", null, LegacyQueryPolicy.None, true, false, false),
        new("R-073", "/matriz-resultados/datos_indicadores.php", LegacyRouteKind.Direct, "/compensacion/resultados/indicadores/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-074", "/matriz-resultados/save.php", LegacyRouteKind.Redirect, "/compensacion/resultados", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-075", "/beneficios", LegacyRouteKind.Redirect, "/beneficios/catalogo", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-076", "/beneficios/save.php", LegacyRouteKind.Redirect, "/beneficios/catalogo", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-077", "/matriz-beneficios", LegacyRouteKind.Redirect, "/beneficios/matriz", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-078", "/matriz-beneficios/save.php", LegacyRouteKind.Redirect, "/beneficios/matriz", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-079", "/competencias", LegacyRouteKind.Redirect, "/desempeno/competencias", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-080", "/competencias/save.php", LegacyRouteKind.Redirect, "/desempeno/competencias", 302, LegacyQueryPolicy.None, true, true, false),
        new("R-081", "/evaluacion_desempeno", LegacyRouteKind.Redirect, "/desempeno/evaluaciones", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-082", "/evaluacion_desempeno/evaluacion.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/{id}/objetivos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-083", "/evaluacion_desempeno/competencias.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/{id}/competencias", null, LegacyQueryPolicy.None, true, false, false),
        new("R-084", "/evaluacion_desempeno/tareas.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/{id}/tareas", null, LegacyQueryPolicy.None, true, false, false),
        new("R-085", "/evaluacion_desempeno/data.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-086", "/evaluacion_desempeno/datos_grafica.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/grafica", null, LegacyQueryPolicy.None, true, false, false),
        new("R-087", "/evaluacion_desempeno/importar.php", LegacyRouteKind.Direct, "/desempeno/evaluaciones/importar", null, LegacyQueryPolicy.None, true, false, false),
        new("R-088", "/evaluacion_desempeno/save.php", LegacyRouteKind.Redirect, "/desempeno/evaluaciones", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-089", "/matriz-desempeno", LegacyRouteKind.Redirect, "/desempeno/matriz", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-090", "/matriz-desempeno/save.php", LegacyRouteKind.Redirect, "/desempeno/matriz", 302, LegacyQueryPolicy.None, true, false, false),
        new("R-091", "/matriz-desempeno/data.php", LegacyRouteKind.Direct, "/desempeno/matriz/datos", null, LegacyQueryPolicy.None, true, false, false),
        new("R-092", "/matriz-desempeno/datos_grafica.php", LegacyRouteKind.Direct, "/desempeno/matriz/grafica", null, LegacyQueryPolicy.None, true, false, false),
        new("R-093", "/matriz-desempeno/importar.php", LegacyRouteKind.Direct, "/desempeno/matriz/importar", null, LegacyQueryPolicy.None, true, false, false),
        new("R-094", "/importar-datos", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, false),
        new("R-095", "/moneda", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, false),
        new("R-096", "/tutorial", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, false),
        new("R-097", "/leyes-documentos", LegacyRouteKind.Redirect, "/catalogos/documentos", 301, LegacyQueryPolicy.None, false, false, false),
        new("R-098", "/matriz-resultados", LegacyRouteKind.Redirect, "/compensacion/resultados", 302, LegacyQueryPolicy.PreserveFilters, true, false, false),
        new("R-099", "/down/formato.xlsx", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, false),
        new("R-100", "/escalas/leyesdocumentos2.zip", LegacyRouteKind.NotMigrated, null, null, LegacyQueryPolicy.None, false, false, false),
    ];

    public static LegacyRoute? Find(string path)
    {
        string normalized = Normalize(path);
        return Routes.FirstOrDefault(route => !route.IsPrefix && string.Equals(route.LegacyPath, normalized, StringComparison.Ordinal))
            ?? Routes.FirstOrDefault(route => route.IsPrefix && (normalized == route.LegacyPath || normalized.StartsWith(route.LegacyPath + "/", StringComparison.Ordinal)));
    }

    public static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/";
        string normalized = path.Trim();
        if (normalized.Contains("://", StringComparison.Ordinal) || normalized.StartsWith("//", StringComparison.Ordinal)) return "/__invalid__";
        normalized = normalized.Split('?')[0].TrimEnd('/');
        return string.IsNullOrEmpty(normalized) ? "/" : normalized.ToLowerInvariant();
    }
}