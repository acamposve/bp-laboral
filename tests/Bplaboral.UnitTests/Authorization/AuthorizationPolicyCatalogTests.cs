using Bplaboral.Application.Authorization;
using Bplaboral.Application.Navigation;

namespace Bplaboral.UnitTests.Authorization;

public sealed class AuthorizationPolicyCatalogTests
{
    [Fact]
    public void Policy_names_and_resource_action_pairs_are_unique()
    {
        Assert.Equal(
            PolicyCatalog.All.Count,
            PolicyCatalog.All.Select(policy => policy.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(
            PolicyCatalog.All.Count,
            PolicyCatalog.All.Select(policy => (policy.Resource, policy.Action)).Distinct().Count());
    }

    [Fact]
    public void Unknown_resource_action_has_no_policy()
    {
        Assert.False(PolicyCatalog.TryGet(
            (AuthorizationResource)999,
            AuthorizationAction.Read,
            out _));
        Assert.False(PolicyCatalog.TryGet(
            AuthorizationResource.Company,
            AuthorizationAction.Delete,
            out _));
    }

    [Fact]
    public void Navigation_items_all_name_an_existing_policy()
    {
        Assert.NotEmpty(NavigationCatalog.All);
        Assert.All(NavigationCatalog.All, item =>
        {
            // Two shell entries (the dashboard and the tenant context) are gated only by the
            // session itself. "Authenticated" is a policy the security baseline registers, but it
            // is not a resource/action pair, so it deliberately has no PolicyCatalog row; every
            // other entry must resolve inside the closed catalog.
            bool isSessionPolicy = string.Equals(
                item.Policy,
                AuthorizationPolicies.Authenticated,
                StringComparison.Ordinal);
            Assert.True(
                isSessionPolicy || PolicyCatalog.Exists(item.Policy),
                $"Navigation policy does not exist: {item.Policy}");
        });
        Assert.Equal(
            NavigationCatalog.All.Count,
            NavigationCatalog.All.Select(item => item.Path).Distinct(StringComparer.Ordinal).Count());
    }
}

public sealed class LegacyPermissionCatalogTests
{
    private static readonly string[] ExpectedFlags =
    [
        "p_setup", "p_usuarios", "p_departamentos_adm", "p_departamentos_taller",
        "p_cargos", "p_cargos_adm", "p_cargos_taller", "p_descripcion",
        "p_descripcion_adm", "p_descripcion_taller", "p_escalas", "p_valoracion",
        "p_valoracion_adm", "p_valoracion_taller", "p_matrices", "p_nomina",
        "p_jerarquizacion", "p_resultados", "p_beneficios", "p_tablas",
        "p_links", "p_glosario", "p_perfiles", "p_perfil_organizacion",
        "p_perfil_usuario", "p_view_links", "p_view_glosario", "p_departamentos",
        "p_documentos", "p_editarcompe",
    ];

    [Fact]
    public void Exactly_all_thirty_legacy_flags_are_present_once()
    {
        Assert.Equal(LegacyPermissionCatalog.ExpectedFlagCount, LegacyPermissionCatalog.All.Count);
        Assert.Equal(
            ExpectedFlags.OrderBy(flag => flag, StringComparer.Ordinal),
            LegacyPermissionCatalog.All.Select(row => row.Flag).OrderBy(flag => flag, StringComparer.Ordinal));
    }

    [Fact]
    public void Every_mapped_policy_exists_and_no_flag_grants_implicitly()
    {
        foreach (LegacyPermission row in LegacyPermissionCatalog.All)
        {
            if (row.Disposition == LegacyPermissionDisposition.Mapped)
            {
                Assert.NotEmpty(row.Policies);
                Assert.All(row.Policies, policy => Assert.True(
                    PolicyCatalog.Exists(policy),
                    $"Legacy flag {row.Flag} maps to missing policy {policy}."));
            }
            else
            {
                Assert.Empty(row.Policies);
                Assert.False(string.IsNullOrWhiteSpace(row.Target));
            }
        }
    }

    [Fact]
    public void Deferred_and_scope_only_flags_never_authorize_a_policy()
    {
        Assert.Empty(LegacyPermissionCatalog.Get("p_departamentos")!.Policies);
        Assert.Equal(
            LegacyPermissionDisposition.ScopeOnly,
            LegacyPermissionCatalog.Get("p_departamentos")!.Disposition);
        Assert.Empty(LegacyPermissionCatalog.Get("p_valoracion")!.Policies);
        Assert.Equal(
            LegacyPermissionDisposition.Deferred,
            LegacyPermissionCatalog.Get("p_valoracion")!.Disposition);
        Assert.Null(LegacyPermissionCatalog.Get("p_not_a_real_flag"));
    }

    [Fact]
    public void Setup_flag_maps_to_the_platform_administration_policy()
    {
        LegacyPermission row = LegacyPermissionCatalog.Get("p_setup")!;

        Assert.Equal(LegacyPermissionDisposition.Mapped, row.Disposition);
        Assert.Equal([AuthorizationPolicies.PlatformManage], row.Policies);
        PolicyDefinition definition = PolicyCatalog.All.Single(policy => policy.Name == AuthorizationPolicies.PlatformManage);
        Assert.True(definition.PlatformAdminOnly);
    }
}