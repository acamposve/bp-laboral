using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Jobs;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Reporting-line (jerarquía) coverage against PostgreSQL. Synthetic data only.
/// </summary>
public sealed class JobHierarchyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 17, 0, 0, TimeSpan.Zero);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private static async Task<(PostgresTestDatabase Database, BplaboralDbContext Context, JobRole Jefe, JobRole Peer, JobRole Subordinado)> SeedAsync()
    {
        PostgresTestDatabase database = await CreateMigratedAsync();
        BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole jefe = JobRole.Create(10, department.Id, department.Category, "Jefe de ventas", null, null, Now);
        context.JobRoles.Add(jefe);
        await context.SaveChangesAsync();
        JobRole peer = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(peer);
        await context.SaveChangesAsync();
        JobRole subordinado = JobRole.Create(10, department.Id, department.Category, "Asistente", null, null, Now);
        context.JobRoles.Add(subordinado);
        await context.SaveChangesAsync();
        return (database, context, jefe, peer, subordinado);
    }

    [Fact]
    public async Task Assign_and_clear_reporting_line_round_trip()
    {
        (PostgresTestDatabase database, BplaboralDbContext context, JobRole jefe, JobRole peer, _) = await SeedAsync();
        try
        {
            var service = Build(context, 10);

            JobHierarchyResult assigned = await service.AssignAsync(peer.Id, jefe.Id, default);
            Assert.Equal(JobHierarchyOutcome.Success, assigned.Outcome);
            Assert.Equal("Jefe de ventas", assigned.ParentName);

            JobHierarchyView? view = await service.GetAsync(peer.Id, default);
            Assert.NotNull(view);
            Assert.Equal(jefe.Id, view!.ParentJobId);
            Assert.Equal("Jefe de ventas", view.ParentName);

            JobHierarchyResult cleared = await service.AssignAsync(peer.Id, null, default);
            Assert.Equal(JobHierarchyOutcome.Success, assigned.Outcome);
            Assert.Equal(JobHierarchyOutcome.Success, cleared.Outcome);
            Assert.Null((await service.GetAsync(peer.Id, default))!.ParentJobId);
        }
        finally
        {
            await database.DisposeAsync();
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task Cycle_is_rejected()
    {
        (PostgresTestDatabase database, BplaboralDbContext context, JobRole jefe, JobRole peer, JobRole subordinado) = await SeedAsync();
        try
        {
            var service = Build(context, 10);
            Assert.Equal(JobHierarchyOutcome.Success, (await service.AssignAsync(peer.Id, jefe.Id, default)).Outcome);
            Assert.Equal(JobHierarchyOutcome.Success, (await service.AssignAsync(subordinado.Id, peer.Id, default)).Outcome);

            // jefe -> subordinado would close a cycle: jefe <- peer <- subordinado <- jefe.
            Assert.Equal(
                JobHierarchyOutcome.CycleDetected,
                (await service.AssignAsync(jefe.Id, subordinado.Id, default)).Outcome);
        }
        finally
        {
            await database.DisposeAsync();
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task Parent_from_another_tenant_is_not_found()
    {
        (PostgresTestDatabase database, BplaboralDbContext context, JobRole jefe, JobRole peer, _) = await SeedAsync();
        try
        {
            context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
            Department foreignDepartment = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
            context.Departments.Add(foreignDepartment);
            await context.SaveChangesAsync();
            JobRole foreignJob = JobRole.Create(11, foreignDepartment.Id, foreignDepartment.Category, "Ajeno", null, null, Now);
            context.JobRoles.Add(foreignJob);
            await context.SaveChangesAsync();

            var service = Build(context, 10);
            Assert.Equal(JobHierarchyOutcome.ParentNotFound, (await service.AssignAsync(peer.Id, foreignJob.Id, default)).Outcome);
            Assert.Null((await service.GetAsync(peer.Id, default))!.ParentJobId);
        }
        finally
        {
            await database.DisposeAsync();
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task Eligible_parents_exclude_self_and_descendants()
    {
        (PostgresTestDatabase database, BplaboralDbContext context, JobRole jefe, JobRole peer, JobRole subordinado) = await SeedAsync();
        try
        {
            var service = Build(context, 10);
            await service.AssignAsync(peer.Id, jefe.Id, default);
            await service.AssignAsync(subordinado.Id, peer.Id, default);

            // Jefe's eligible list: peer and subordinado are descendants, so only... none besides them.
            JobHierarchyView? jefeView = await service.GetAsync(jefe.Id, default);
            Assert.NotNull(jefeView);
            Assert.DoesNotContain(jefeView!.EligibleParents, candidate => candidate.Id == peer.Id);
            Assert.DoesNotContain(jefeView.EligibleParents, candidate => candidate.Id == subordinado.Id);

            // Subordinado's eligible list includes jefe and peer but not itself.
            JobHierarchyView? subordinadoView = await service.GetAsync(subordinado.Id, default);
            Assert.NotNull(subordinadoView);
            Assert.Contains(subordinadoView!.EligibleParents, candidate => candidate.Id == jefe.Id);
            Assert.Contains(subordinadoView.EligibleParents, candidate => candidate.Id == peer.Id);
            Assert.DoesNotContain(subordinadoView.EligibleParents, candidate => candidate.Id == subordinado.Id);
        }
        finally
        {
            await database.DisposeAsync();
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task Hierarchy_cannot_cross_tenants()
    {
        (PostgresTestDatabase database, BplaboralDbContext context, JobRole jefe, JobRole peer, _) = await SeedAsync();
        try
        {
            // A foreign job id (not in tenant 10) is simply not found.
            var service = Build(context, 10);
            Assert.Equal(JobHierarchyOutcome.JobNotFound, (await service.AssignAsync(9999, jefe.Id, default)).Outcome);
            Assert.Null(await service.GetAsync(9999, default));
        }
        finally
        {
            await database.DisposeAsync();
            await context.DisposeAsync();
        }
    }

    private static JobHierarchyService Build(BplaboralDbContext context, long tenantId)
    {
        return new JobHierarchyService(
            context,
            new FixedHierarchyTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)));
    }

    private sealed class FixedHierarchyTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}