using Bplaboral.Domain.Departments;

namespace Bplaboral.Application.Departments;

/// <summary>One job inside the organizational chart, with its reporting line.</summary>
public sealed record OrganizationJobView(
    long Id,
    string Name,
    long? ParentJobId,
    string? ParentName,
    int? Score,
    string? Grade,
    bool IsActive);

/// <summary>One department with its jobs, ordered for a tree rendering.</summary>
public sealed record OrganizationDepartmentView(
    long Id,
    string Name,
    DepartmentCategory Category,
    bool IsActive,
    IReadOnlyList<OrganizationJobView> Jobs);

/// <summary>Tenant-scoped organizational structure (departments + jobs + reporting lines).</summary>
public sealed record OrganizationChartView(IReadOnlyList<(Department Department, IReadOnlyList<OrganizationJobView> Jobs)> Entries);

/// <summary>
/// Read-only organizational queries over departments and jobs of one tenant. No formulas,
/// no score/grade derivation — structure only (gates D-02/D-04/D-05 untouched).
/// </summary>
public interface IOrganizationChartService
{
    Task<OrganizationChartView> GetAsync(CancellationToken cancellationToken = default);
}