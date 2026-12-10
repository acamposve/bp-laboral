using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-02: tenant-scoped department CRUD against PostgreSQL. Synthetic data only.
/// </summary>
public sealed class DepartmentAdminTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private static (ITenantContextAccessor Accessor, BplaboralDbContext Context) Build(
        BplaboralDbContext context, long tenantId)
    {
        var accessor = new TestTenantContextAccessor(tenantId);
        return (accessor, context);
    }

    [Fact]
    public async Task Create_is_tenant_scoped_and_rejects_duplicates_within_category()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();

        (ITenantContextAccessor accessor, _) = Build(context, 10);
        var service = new DepartmentAdminService(context, accessor, new FixedTimeProvider(Now));

        DepartmentAdminResult created = await service.CreateAsync("Ventas", DepartmentCategory.Administrative);
        Assert.Equal(DepartmentAdminOutcome.Success, created.Outcome);

        DepartmentAdminResult duplicate = await service.CreateAsync("  ventas ", DepartmentCategory.Administrative);
        Assert.Equal(DepartmentAdminOutcome.DuplicateName, duplicate.Outcome);

        // Same normalized name in the other category is allowed (uniqueness is tenant+category+name).
        DepartmentAdminResult otherCategory = await service.CreateAsync("Ventas", DepartmentCategory.Workshop);
        Assert.Equal(DepartmentAdminOutcome.Success, otherCategory.Outcome);
    }

    [Fact]
    public async Task Rename_and_deactivate_cannot_touch_other_tenants()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        Department foreign = Department.Create(11, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(foreign);
        await context.SaveChangesAsync();

        (ITenantContextAccessor accessor, _) = Build(context, 10);
        var service = new DepartmentAdminService(context, accessor, new FixedTimeProvider(Now));

        DepartmentAdminResult renamed = await service.RenameAsync(foreign.Id, "Hackeado", default);
        Assert.Equal(DepartmentAdminOutcome.NotFound, renamed.Outcome);

        DepartmentAdminResult deactivated = await service.DeactivateAsync(foreign.Id, default);
        Assert.Equal(DepartmentAdminOutcome.NotFound, deactivated.Outcome);

        DepartmentAdminResult created = await service.CreateAsync("Ventas", DepartmentCategory.Administrative, default);
        Assert.Equal(DepartmentAdminOutcome.Success, created.Outcome);
        Assert.NotEqual(foreign.Id, created.Department!.Id);
    }

    [Fact]
    public async Task Deactivate_is_blocked_while_access_grants_reference_the_department()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        AppUser user = AppUser.Create(10, "dept-admin@example.invalid", "dept@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.AppUsers.Add(user);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        context.UserDepartmentAccesses.Add(UserDepartmentAccess.Create(10, user.Id, department.Id));
        await context.SaveChangesAsync();

        (ITenantContextAccessor accessor, _) = Build(context, 10);
        var service = new DepartmentAdminService(context, accessor, new FixedTimeProvider(Now));

        DepartmentAdminResult blocked = await service.DeactivateAsync(department.Id, default);
        Assert.Equal(DepartmentAdminOutcome.InUse, blocked.Outcome);
        Assert.True(
            (await context.Departments
                .IgnoreQueryFilters()
                .SingleAsync(d => d.Id == department.Id)).IsActive);
    }

    [Fact]
    public async Task List_returns_only_current_tenant_rows()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        context.Departments.Add(Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now));
        context.Departments.Add(Department.Create(11, "Ajenas", DepartmentCategory.Administrative, Now));
        await context.SaveChangesAsync();

        (ITenantContextAccessor accessor, _) = Build(context, 10);
        var service = new DepartmentAdminService(context, accessor, new FixedTimeProvider(Now));

        IReadOnlyList<DepartmentAdminView> rows = await service.ListAsync(default);
        Assert.Single(rows);
        Assert.Equal("Ventas", rows[0].Name);
    }

    private sealed class TestTenantContextAccessor(long tenantId) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = new TenantContext(
            IsAuthenticated: true,
            IsPlatformAdmin: false,
            TenantId: tenantId,
            Kind: TenantKind.Customer);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}