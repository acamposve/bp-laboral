namespace Bplaboral.Application.Authorization;

/// <summary>One explicit resource/action policy.</summary>
public sealed record PolicyDefinition(
    string Name,
    AuthorizationResource Resource,
    AuthorizationAction Action,
    bool PlatformAdminOnly = false);

/// <summary>
/// Closed catalog of Slice 1 policies. A resource/action pair not present here has no policy
/// and therefore cannot authorize anything; the global fallback still requires authentication.
/// </summary>
public static class PolicyCatalog
{
    private static readonly PolicyDefinition[] Definitions =
    [
        new(AuthorizationPolicies.CompaniesCreate, AuthorizationResource.Company, AuthorizationAction.Create),
        new(AuthorizationPolicies.CompaniesRead, AuthorizationResource.Company, AuthorizationAction.Read),
        new(AuthorizationPolicies.CompaniesUpdate, AuthorizationResource.Company, AuthorizationAction.Update),
        new(AuthorizationPolicies.UsersRead, AuthorizationResource.User, AuthorizationAction.Read),
        new(AuthorizationPolicies.UsersCreate, AuthorizationResource.User, AuthorizationAction.Create),
        new(AuthorizationPolicies.UsersUpdate, AuthorizationResource.User, AuthorizationAction.Update),
        new(AuthorizationPolicies.UsersDelete, AuthorizationResource.User, AuthorizationAction.Delete),
        new(AuthorizationPolicies.RolesRead, AuthorizationResource.Role, AuthorizationAction.Read),
        new(AuthorizationPolicies.RolesManage, AuthorizationResource.Role, AuthorizationAction.Manage),
        new(AuthorizationPolicies.PermissionsRead, AuthorizationResource.Permission, AuthorizationAction.Read),
        new(AuthorizationPolicies.PermissionsManage, AuthorizationResource.Permission, AuthorizationAction.Manage),
        new(AuthorizationPolicies.DepartmentsRead, AuthorizationResource.Department, AuthorizationAction.Read),
        new(AuthorizationPolicies.DepartmentsManage, AuthorizationResource.Department, AuthorizationAction.Manage),
        new(AuthorizationPolicies.JobsRead, AuthorizationResource.Job, AuthorizationAction.Read),
        new(AuthorizationPolicies.JobsManage, AuthorizationResource.Job, AuthorizationAction.Manage),
        new(AuthorizationPolicies.PayrollRead, AuthorizationResource.Payroll, AuthorizationAction.Read),
        new(AuthorizationPolicies.PayrollManage, AuthorizationResource.Payroll, AuthorizationAction.Manage),
        new(AuthorizationPolicies.ValuationRead, AuthorizationResource.Valuation, AuthorizationAction.Read),
        new(AuthorizationPolicies.ValuationManage, AuthorizationResource.Valuation, AuthorizationAction.Manage),
        new(AuthorizationPolicies.SalaryBandsRead, AuthorizationResource.SalaryBands, AuthorizationAction.Read),
        new(AuthorizationPolicies.SalaryBandsManage, AuthorizationResource.SalaryBands, AuthorizationAction.Manage),
        new(AuthorizationPolicies.ResultsRead, AuthorizationResource.Results, AuthorizationAction.Read),
        new(AuthorizationPolicies.ResultsManage, AuthorizationResource.Results, AuthorizationAction.Manage),
        new(AuthorizationPolicies.BenefitsRead, AuthorizationResource.Benefit, AuthorizationAction.Read),
        new(AuthorizationPolicies.BenefitsManage, AuthorizationResource.Benefit, AuthorizationAction.Manage),
        new(AuthorizationPolicies.PerformanceRead, AuthorizationResource.Performance, AuthorizationAction.Read),
        new(AuthorizationPolicies.PerformanceManage, AuthorizationResource.Performance, AuthorizationAction.Manage),
        new(AuthorizationPolicies.SharedCatalogRead, AuthorizationResource.SharedCatalog, AuthorizationAction.Read),
        new(AuthorizationPolicies.ReferenceDataRead, AuthorizationResource.ReferenceData, AuthorizationAction.Read, PlatformAdminOnly: true),
        new(AuthorizationPolicies.ReferenceDataManage, AuthorizationResource.ReferenceData, AuthorizationAction.Manage, PlatformAdminOnly: true),
        new(AuthorizationPolicies.DocumentsRead, AuthorizationResource.Document, AuthorizationAction.Read),
        new(AuthorizationPolicies.DocumentsUpdate, AuthorizationResource.Document, AuthorizationAction.Update),
        new(AuthorizationPolicies.LinksRead, AuthorizationResource.Link, AuthorizationAction.Read),
        new(AuthorizationPolicies.LinksUpdate, AuthorizationResource.Link, AuthorizationAction.Update),
        new(AuthorizationPolicies.GlossaryRead, AuthorizationResource.Glossary, AuthorizationAction.Read),
        new(AuthorizationPolicies.GlossaryUpdate, AuthorizationResource.Glossary, AuthorizationAction.Update),
        new(AuthorizationPolicies.ProfileRead, AuthorizationResource.Profile, AuthorizationAction.Read),
        new(AuthorizationPolicies.ProfileUpdate, AuthorizationResource.Profile, AuthorizationAction.Update),
        new(AuthorizationPolicies.PlatformManage, AuthorizationResource.Platform, AuthorizationAction.Manage, PlatformAdminOnly: true),
    ];

    public static IReadOnlyList<PolicyDefinition> All => Definitions;

    public static bool TryGet(
        AuthorizationResource resource,
        AuthorizationAction action,
        out PolicyDefinition? definition)
    {
        definition = Definitions.FirstOrDefault(
            item => item.Resource == resource && item.Action == action);
        return definition is not null;
    }

    public static bool Exists(string policyName)
    {
        return Definitions.Any(item => string.Equals(item.Name, policyName, StringComparison.Ordinal));
    }
}