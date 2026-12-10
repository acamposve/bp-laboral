using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Jobs;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-06/T2-07: structured job descriptions against PostgreSQL. Synthetic data only.
/// </summary>
public sealed class JobDescriptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 16, 0, 0, TimeSpan.Zero);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    [Fact]
    public async Task Save_and_load_round_trip_preserves_section_order()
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

        // T2-06: repeated fields become ordered collections preserving order.
        JobDescriptionResult saved = await service.SaveSectionAsync(
            job.Id,
            JobDescriptionSection.Functions,
            ["Primera función", "Segunda función", "Tercera función"],
            default);
        Assert.Equal(JobDescriptionOutcome.Success, saved.Outcome);

        JobDescriptionView? loaded = await service.GetAsync(job.Id, default);
        Assert.NotNull(loaded);
        List<JobDescriptionItemView> functions = [.. loaded!.Items.Where(item => item.Section == JobDescriptionSection.Functions)];
        Assert.Equal(3, functions.Count);
        Assert.Equal(0, functions[0].Position);
        Assert.Equal("Primera función", functions[0].Text);
        Assert.Equal(2, functions[2].Position);
    }

    [Fact]
    public async Task Section_save_replaces_items_atomically()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        await service.SaveSectionAsync(job.Id, JobDescriptionSection.Functions, ["A", "B", "C"], default);
        JobDescriptionResult replaced = await service.SaveSectionAsync(job.Id, JobDescriptionSection.Functions, ["Solo queda una"], default);

        Assert.Equal(JobDescriptionOutcome.Success, replaced.Outcome);
        JobDescriptionView? loaded = await service.GetAsync(job.Id, default);
        List<JobDescriptionItemView> functions = [.. loaded!.Items.Where(item => item.Section == JobDescriptionSection.Functions)];
        Assert.Single(functions);
        Assert.Equal("Solo queda una", functions[0].Text);
        Assert.Equal(0, functions[0].Position);
    }

    [Fact]
    public async Task Complete_is_blocked_until_required_sections_are_filled()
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

        // Workshop requires purpose, functions, environment and risks.
        Assert.Equal(JobDescriptionOutcome.MissingRequired, (await service.MarkCompleteAsync(job.Id, default)).Outcome);

        await service.SaveSectionAsync(job.Id, JobDescriptionSection.Purpose, ["Propósito"], default);
        await service.SaveSectionAsync(job.Id, JobDescriptionSection.Functions, ["Función"], default);
        Assert.Equal(JobDescriptionOutcome.MissingRequired, (await service.MarkCompleteAsync(job.Id, default)).Outcome);

        await service.SaveSectionAsync(job.Id, JobDescriptionSection.Environment, ["Ambiente"], default);
        await service.SaveSectionAsync(job.Id, JobDescriptionSection.Risks, ["Riesgo"], default);
        JobDescriptionResult completed = await service.MarkCompleteAsync(job.Id, default);
        Assert.Equal(JobDescriptionOutcome.Success, completed.Outcome);
        Assert.Equal(JobDescriptionStatus.Complete, completed.Description!.Status);
    }

    [Fact]
    public async Task Workshop_sections_are_rejected_for_administrative_jobs()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var service = Build(context, 10);
        JobDescriptionResult result = await service.SaveSectionAsync(
            job.Id,
            JobDescriptionSection.Environment,
            ["No aplica"],
            default);
        Assert.Equal(JobDescriptionOutcome.InvalidSection, result.Outcome);
    }

    [Fact]
    public async Task Descriptions_cannot_be_created_or_read_across_tenants()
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
        Assert.Null(await service.GetAsync(foreignJob.Id, default));
        Assert.Equal(
            JobDescriptionOutcome.JobNotFound,
            (await service.SaveSectionAsync(foreignJob.Id, JobDescriptionSection.Purpose, ["X"], default)).Outcome);
        Assert.Empty(await context.JobDescriptions.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Section_limits_are_enforced()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista", null, null, Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        var service = Build(context, 10);

        // Purpose is single-value: a second item is rejected.
        Assert.Equal(
            JobDescriptionOutcome.TooManyItems,
            (await service.SaveSectionAsync(job.Id, JobDescriptionSection.Purpose, ["Una", "Dos"], default)).Outcome);

        // Text over the limit is rejected.
        Assert.Equal(
            JobDescriptionOutcome.InvalidText,
            (await service.SaveSectionAsync(job.Id, JobDescriptionSection.Functions, [new string('x', 1001)], default)).Outcome);
    }

    private static JobDescriptionService Build(BplaboralDbContext context, long tenantId)
    {
        return new JobDescriptionService(
            context,
            new FixedDescriptionTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedDescriptionTimeProvider(Now));
    }

    private sealed class FixedDescriptionTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedDescriptionTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}