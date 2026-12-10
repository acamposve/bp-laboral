using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Jobs;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-05: tenant-scoped job CRUD against PostgreSQL. Synthetic data only.
/// </summary>
public sealed class JobAdminTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    [Fact]
    public async Task Create_requires_department_in_same_tenant_and_matching_category()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department workshop = Department.Create(10, "Taller", DepartmentCategory.Workshop, Now);
        context.Departments.Add(workshop);
        await context.SaveChangesAsync();

        var service = Build(context, 10);

        // A job created against the department inherits its category; uniqueness is
        // tenant+department+category+normalized name.
        JobAdminResult created = await service.CreateAsync(workshop.Id, "Soldador", 120, "A-1", default);
        Assert.Equal(JobAdminOutcome.Success, created.Outcome);
        Assert.Equal(DepartmentCategory.Workshop, created.Job!.Category);

        JobAdminResult duplicate = await service.CreateAsync(workshop.Id, "  soldador ", null, null, default);
        Assert.Equal(JobAdminOutcome.DuplicateName, duplicate.Outcome);
    }

    [Fact]
    public async Task Create_cannot_reference_another_tenants_department()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department foreign = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(foreign);
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        JobAdminResult result = await service.CreateAsync(foreign.Id, "Intruso", null, null, default);
        Assert.Equal(JobAdminOutcome.NotFound, result.Outcome);
        Assert.Empty(await context.JobRoles.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Create_rejects_inactive_departments()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        department.Deactivate();
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        JobAdminResult result = await service.CreateAsync(department.Id, "Analista", null, null, default);
        Assert.Equal(JobAdminOutcome.DepartmentInactive, result.Outcome);
    }

    [Fact]
    public async Task Mutations_cannot_touch_other_tenants()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department foreignDepartment = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(foreignDepartment);
        await context.SaveChangesAsync();
        JobRole foreignJob = JobRole.Create(11, foreignDepartment.Id, foreignDepartment.Category, "Ajeno", null, null, Now);
        context.JobRoles.Add(foreignJob);
        await context.SaveChangesAsync();

        var service = Build(context, 10);

        Assert.Equal(JobAdminOutcome.NotFound, (await service.RenameAsync(foreignJob.Id, "Hackeado", default)).Outcome);
        Assert.Equal(JobAdminOutcome.NotFound, (await service.AssignScoreAsync(foreignJob.Id, 10, default)).Outcome);
        Assert.Equal(JobAdminOutcome.NotFound, (await service.AssignGradeAsync(foreignJob.Id, "Z9", default)).Outcome);
        Assert.Equal(JobAdminOutcome.NotFound, (await service.DeactivateAsync(foreignJob.Id, default)).Outcome);

        // Creating a job in the same-named department of tenant 10 works and stays separate.
        Department own = Department.Create(10, "Propias", DepartmentCategory.Administrative, Now);
        context.Departments.Add(own);
        await context.SaveChangesAsync();
        JobAdminResult created = await service.CreateAsync(own.Id, "Propio", null, null, default);
        Assert.Equal(JobAdminOutcome.Success, created.Outcome);
        Assert.NotEqual(foreignJob.Id, created.Job!.Id);
    }

    [Fact]
    public async Task List_returns_only_current_tenant_rows()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department own = Department.Create(10, "Propias", DepartmentCategory.Administrative, Now);
        Department foreign = Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now);
        context.Departments.AddRange(own, foreign);
        await context.SaveChangesAsync();
        context.JobRoles.Add(JobRole.Create(10, own.Id, own.Category, "Propio", null, null, Now));
        context.JobRoles.Add(JobRole.Create(11, foreign.Id, foreign.Category, "Ajeno", null, null, Now));
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        IReadOnlyList<JobAdminView> rows = await service.ListAsync(default);

        Assert.Single(rows);
        Assert.Equal("Propio", rows[0].Name);
        Assert.Equal("Propias", rows[0].DepartmentName);
    }

    [Fact]
    public async Task Score_and_grade_updates_are_tenant_scoped_and_validated()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Taller", DepartmentCategory.Workshop, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Soldador", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        Assert.Equal(JobAdminOutcome.InvalidScore, (await service.AssignScoreAsync(job.Id, -5, default)).Outcome);
        Assert.Equal(JobAdminOutcome.InvalidGrade, (await service.AssignGradeAsync(job.Id, new string('x', 21), default)).Outcome);

        JobAdminResult scored = await service.AssignScoreAsync(job.Id, 77, default);
        Assert.Equal(JobAdminOutcome.Success, scored.Outcome);
        Assert.Equal(77, scored.Job!.Score);

        JobAdminResult graded = await service.AssignGradeAsync(job.Id, "C-3", default);
        Assert.Equal("C-3", graded.Job!.Grade);
    }

    private static JobAdminService Build(BplaboralDbContext context, long tenantId)
    {
        return new JobAdminService(
            context,
            new FixedJobTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedJobTimeProvider(Now));
    }

    private sealed class FixedJobTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedJobTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}