using Bplaboral.Application.Departments;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-09 PostgreSQL tests: explicit user/department grants, empty means no access, tenant
/// intersection, revoke-on-next-request and database-level tenant consistency. Synthetic data only.
/// </summary>
public sealed class DepartmentScopeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Empty_grants_means_empty_visibility_and_grant_persists()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser user, Department sales, Department operations) = await SeedAsync(context);
        var service = CreateService(context, 10, user.Id);

        Assert.Empty(await service.GetVisibleAsync());

        Assert.Equal(DepartmentScopeOutcome.Success, (await service.GrantAsync(user.Id, user.Id, sales.Id)).Outcome);
        Assert.Equal(DepartmentScopeOutcome.AlreadyExists, (await service.GrantAsync(user.Id, user.Id, sales.Id)).Outcome);

        IReadOnlyList<DepartmentView> visible = await service.GetVisibleAsync();
        Assert.Single(visible);
        Assert.Equal(sales.Id, visible[0].Id);

        Assert.Equal(DepartmentScopeOutcome.Success, (await service.GrantAsync(user.Id, user.Id, operations.Id)).Outcome);
        Assert.Equal(2, (await service.GetVisibleAsync()).Count);

        Assert.Equal(DepartmentScopeOutcome.Success, (await service.RevokeAsync(user.Id, user.Id, sales.Id)).Outcome);
        visible = await service.GetVisibleAsync();
        Assert.Single(visible);
        Assert.Equal(operations.Id, visible[0].Id);
    }

    [SkippableFact]
    public async Task Cross_tenant_and_reference_grants_are_rejected()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser user, Department department, _) = await SeedAsync(context);
        AppUser foreign = AppUser.Create(11, "foreign@example.invalid", "foreign@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(foreign);
        await context.SaveChangesAsync();
        var service = CreateService(context, 10, user.Id);
        var referenceService = CreateService(context, 83, user.Id, TenantKind.ReferenceTest);

        Assert.Equal(DepartmentScopeOutcome.UserNotInTenant, (await service.GrantAsync(user.Id, foreign.Id, department.Id)).Outcome);
        Assert.Equal(DepartmentScopeOutcome.ReferenceTenant, (await referenceService.GrantAsync(user.Id, user.Id, department.Id)).Outcome);
        Assert.Empty(await context.UserDepartmentAccesses.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Database_rejects_access_rows_that_mix_tenants()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (_, Department department, _) = await SeedAsync(context);
        AppUser foreign = AppUser.Create(11, "foreign@example.invalid", "foreign@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(foreign);
        await context.SaveChangesAsync();

        // Department 10 with user 11 violates the composite (TenantId, UserId) FK.
        context.UserDepartmentAccesses.Add(UserDepartmentAccess.Create(10, foreign.Id, department.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [SkippableFact]
    public async Task Inactive_departments_are_not_visible()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser user, Department department, _) = await SeedAsync(context);
        context.UserDepartmentAccesses.Add(UserDepartmentAccess.Create(10, user.Id, department.Id));
        department.Deactivate();
        await context.SaveChangesAsync();
        var service = CreateService(context, 10, user.Id);

        Assert.Empty(await service.GetVisibleAsync());
    }

    private static DepartmentScopeService CreateService(
        BplaboralDbContext context,
        long tenantId,
        long userId,
        TenantKind kind = TenantKind.Customer)
    {
        return new DepartmentScopeService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, kind)),
            new FixedCurrentUserAccessor(userId),
            new FixedTimeProvider(Now));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(AppUser User, Department Sales, Department Operations)> SeedAsync(
        BplaboralDbContext context)
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        Tenant other = Tenant.CreateCustomer(11, "Otro cliente sintético");
        AppUser user = AppUser.Create(10, "scope@example.invalid", "scope@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false, Now);
        Department sales = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        Department operations = Department.Create(10, "Operaciones", DepartmentCategory.Workshop, Now);
        context.Tenants.AddRange(reference, customer, other);
        context.AppUsers.Add(user);
        context.Departments.AddRange(sales, operations);
        await context.SaveChangesAsync();
        return (user, sales, operations);
    }

    private sealed class FixedTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedCurrentUserAccessor(long userId) : ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}