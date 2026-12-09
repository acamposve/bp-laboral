namespace Bplaboral.Application.Authorization;

/// <summary>How one legacy permission column is handled in the target model.</summary>
public enum LegacyPermissionDisposition
{
    /// <summary>Maps to one or more canonical policies; the flag alone never authorizes.</summary>
    Mapped = 1,

    /// <summary>Belongs to a later slice; no policy exists yet, so the flag denies.</summary>
    Deferred = 2,

    /// <summary>Data-scope input (department list), not an authorization policy.</summary>
    ScopeOnly = 3,
}

/// <summary>Traceability row for one legacy <c>p_*</c> flag.</summary>
public sealed record LegacyPermission(
    string Flag,
    LegacyPermissionDisposition Disposition,
    IReadOnlyList<string> Policies,
    string? Target);

/// <summary>
/// Complete mapping of the 30 legacy permission columns. There is no 22/8 partition and no
/// implicit grant: a flag contributes only the canonical policies listed here, and deferred
/// flags contribute none.
/// </summary>
public static class LegacyPermissionCatalog
{
    public const int ExpectedFlagCount = 30;

    private static readonly LegacyPermission[] Rows =
    [
        new("p_setup", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.PlatformManage], null),
        new("p_usuarios", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.UsersRead, AuthorizationPolicies.UsersCreate, AuthorizationPolicies.UsersUpdate, AuthorizationPolicies.UsersDelete], null),
        new("p_departamentos_adm", LegacyPermissionDisposition.Deferred, [], "Departments.Admin.Read/Update"),
        new("p_departamentos_taller", LegacyPermissionDisposition.Deferred, [], "Departments.Workshop.Read/Update"),
        new("p_cargos", LegacyPermissionDisposition.Deferred, [], "Cargos.Manage"),
        new("p_cargos_adm", LegacyPermissionDisposition.Deferred, [], "Cargos.Admin.Read/Update"),
        new("p_cargos_taller", LegacyPermissionDisposition.Deferred, [], "Cargos.Workshop.Read/Update"),
        new("p_descripcion", LegacyPermissionDisposition.Deferred, [], "Descriptions.Manage"),
        new("p_descripcion_adm", LegacyPermissionDisposition.Deferred, [], "Descriptions.Admin.Read/Update"),
        new("p_descripcion_taller", LegacyPermissionDisposition.Deferred, [], "Descriptions.Workshop.Read/Update"),
        new("p_escalas", LegacyPermissionDisposition.Deferred, [], "Scales.Read/Update"),
        new("p_valoracion", LegacyPermissionDisposition.Deferred, [], "Valuation.Manage"),
        new("p_valoracion_adm", LegacyPermissionDisposition.Deferred, [], "Valuation.Admin.Read/Update"),
        new("p_valoracion_taller", LegacyPermissionDisposition.Deferred, [], "Valuation.Workshop.Read/Update"),
        new("p_matrices", LegacyPermissionDisposition.Deferred, [], "Payroll.Matrices.Read"),
        new("p_nomina", LegacyPermissionDisposition.Deferred, [], "Payroll.Read"),
        new("p_jerarquizacion", LegacyPermissionDisposition.Deferred, [], "Bands.Read"),
        new("p_resultados", LegacyPermissionDisposition.Deferred, [], "Results.Read"),
        new("p_beneficios", LegacyPermissionDisposition.Deferred, [], "Benefits.Read/Update"),
        new("p_tablas", LegacyPermissionDisposition.Deferred, [], "Tables.Read"),
        new("p_links", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.LinksRead, AuthorizationPolicies.LinksUpdate], null),
        new("p_glosario", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.GlossaryRead, AuthorizationPolicies.GlossaryUpdate], null),
        new("p_perfiles", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.CompaniesUpdate], null),
        new("p_perfil_organizacion", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.CompaniesRead], null),
        new("p_perfil_usuario", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.ProfileRead, AuthorizationPolicies.ProfileUpdate], null),
        new("p_view_links", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.LinksRead], null),
        new("p_view_glosario", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.GlossaryRead], null),
        new("p_departamentos", LegacyPermissionDisposition.ScopeOnly, [], "UserDepartmentAccess"),
        new("p_documentos", LegacyPermissionDisposition.Mapped, [AuthorizationPolicies.DocumentsRead, AuthorizationPolicies.DocumentsUpdate], null),
        new("p_editarcompe", LegacyPermissionDisposition.Deferred, [], "Competency.Edit"),
    ];

    public static IReadOnlyList<LegacyPermission> All => Rows;

    public static LegacyPermission? Get(string flag)
    {
        return Rows.FirstOrDefault(row => string.Equals(row.Flag, flag, StringComparison.Ordinal));
    }
}