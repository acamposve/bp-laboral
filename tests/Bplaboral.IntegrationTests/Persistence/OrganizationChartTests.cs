using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Organizational chart (organigrama) coverage against PostgreSQL. Synthetic data only.
/// Read-only structure: departments + jobs + reporting lines, no formulas.
/// </summary>
public sealed class OrganizationChartTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Chart_is_tenant_scoped_and_groups_jobs_by_department()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department ventas = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        Department taller = Department.Create(10, "Taller", DepartmentCategory.Workshop, Now);
        Department foreignDepartment = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
        context.Departments.AddRange(ventas, taller, foreignDepartment);
        await context.SaveChangesAsync();
        JobRole jefe = JobRole.Create(10, ventas.Id, ventas.Category, "Jefe de ventas", null, null, Now);
        context.JobRoles.Add(jefe);
        await context.SaveChangesAsync();
        JobRole analista = JobRole.Create(10, ventas.Id, ventas.Category, "Analista", 120, "A", Now);
        context.JobRoles.Add(analista);
        await context.SaveChangesAsync();
        analista.AssignParent(jefe.Id);
        await context.SaveChangesAsync();
        JobRole foreignJob = JobRole.Create(11, foreignDepartment.Id, foreignDepartment.Category, "Ajeno", null, null, Now);
        context.JobRoles.Add(foreignJob);
        await context.SaveChangesAsync();

        var service = new OrganizationChartService(
            context,
            new FixedChartTenantContextAccessor(new TenantContext(true, false, 10, TenantKind.Customer)));
        OrganizationChartView chart = await service.GetAsync(default);

        Assert.Equal(2, chart.Entries.Count);
        (Department ventasDept, IReadOnlyList<OrganizationJobView> ventasJobs) = chart.Entries.Single(entry => entry.Department.Name == "Ventas");
        Assert.Equal(2, ventasJobs.Count);
        OrganizationJobView analistaView = ventasJobs.Single(job => job.Name == "Analista");
        Assert.Equal("Jefe de ventas", analistaView.ParentName);
        Assert.Equal(jefe.Id, analistaView.ParentJobId);
        Assert.DoesNotContain(chart.Entries, entry => entry.Department.Name == "Ajenas");
    }

    private sealed class FixedChartTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}