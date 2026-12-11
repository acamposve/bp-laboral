namespace Bplaboral.Application.Authorization;

/// <summary>
/// Canonical policy names. Controllers, menu entries and tests reference these constants;
/// no string literal is an authorization decision.
/// </summary>
public static class AuthorizationPolicies
{
    public const string Authenticated = "Authenticated";
    public const string CustomerTenant = "Tenant.Customer";

    public const string CompaniesCreate = "Companies.Create";
    public const string CompaniesRead = "Companies.Read";
    public const string CompaniesUpdate = "Companies.Update";

    public const string UsersRead = "Users.Read";
    public const string UsersCreate = "Users.Create";
    public const string UsersUpdate = "Users.Update";
    public const string UsersDelete = "Users.Delete";

    public const string RolesRead = "Roles.Read";
    public const string RolesManage = "Roles.Manage";

    public const string PermissionsRead = "Permissions.Read";
    public const string PermissionsManage = "Permissions.Manage";

    public const string DepartmentsRead = "Departments.Read";
    public const string DepartmentsManage = "Departments.Manage";
    public const string JobsRead = "Jobs.Read";
    public const string JobsManage = "Jobs.Manage";
    public const string PayrollRead = "Payroll.Read";
    public const string PayrollManage = "Payroll.Manage";
    public const string ValuationRead = "Valuation.Read";
    public const string ValuationManage = "Valuation.Manage";
    public const string SalaryBandsRead = "SalaryBands.Read";
    public const string SalaryBandsManage = "SalaryBands.Manage";
    public const string ResultsRead = "Results.Read";
    public const string ResultsManage = "Results.Manage";
    public const string BenefitsRead = "Benefits.Read";
    public const string BenefitsManage = "Benefits.Manage";
    public const string PerformanceRead = "Performance.Read";
    public const string PerformanceManage = "Performance.Manage";
    public const string SharedCatalogRead = "SharedCatalog.Read";
    public const string ReferenceDataRead = "ReferenceData.Read";
    public const string ReferenceDataManage = "ReferenceData.Manage";

    public const string DocumentsRead = "Documents.Read";
    public const string DocumentsUpdate = "Documents.Update";

    public const string LinksRead = "Links.Read";
    public const string LinksUpdate = "Links.Update";

    public const string GlossaryRead = "Glossary.Read";
    public const string GlossaryUpdate = "Glossary.Update";

    public const string ProfileRead = "Profile.Read";
    public const string ProfileUpdate = "Profile.Update";

    public const string PlatformManage = "Platform.Manage";
}