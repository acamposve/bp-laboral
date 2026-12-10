using Bplaboral.Application.Departments;
using Bplaboral.Application.Identity;
using Bplaboral.Application.Tenancy;
using Bplaboral.Application.Users;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Infrastructure.Users;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-10 PostgreSQL tests: tenant-scoped user CRUD, role ceilings, self-protection, password
/// preservation/reset and audit trail. All accounts and departments are synthetic.
/// </summary>
public sealed class UserAdministrationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private const string StrongPassword = "Synthetic-Pass-123!";

    [SkippableFact]
    public async Task Admin_lists_only_its_tenant_and_creates_a_customer_with_audit()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, AppUser target) = await SeedAsync(context);
        var service = CreateService(context, admin.Id);
        AppUser foreign = AppUser.Create(11, "foreign@example.invalid", "foreign@example.invalid", "hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(foreign);
        await context.SaveChangesAsync();

        IReadOnlyList<UserView> users = await service.ListAsync();
        Assert.Equal(2, users.Count);
        Assert.DoesNotContain(users, user => user.Id == foreign.Id);

        UserAdministrationResult created = await service.CreateAsync(
            admin.Id,
            "new@example.invalid",
            UserRole.Customer,
            StrongPassword);

        Assert.Equal(UserAdministrationOutcome.Success, created.Outcome);
        AppUser stored = await context.AppUsers.IgnoreQueryFilters().SingleAsync(user => user.NormalizedEmail == "new@example.invalid");
        Assert.Equal(UserRole.Customer, stored.Role);
        Assert.True(new Pbkdf2PasswordHasher().Verify(stored.PasswordHash, StrongPassword));
        Assert.Contains(await context.UserManagementAudits.IgnoreQueryFilters().ToArrayAsync(), audit => audit.Action == "UserCreated");

        UserAdministrationResult duplicate = await service.CreateAsync(admin.Id, "new@example.invalid", UserRole.Customer, StrongPassword);
        Assert.Equal(UserAdministrationOutcome.DuplicateEmail, duplicate.Outcome);
    }

    [SkippableFact]
    public async Task Customer_actor_cannot_create_or_modify_a_platform_admin()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, AppUser target) = await SeedAsync(context);
        AppUser customerActor = AppUser.Create(10, "actor@example.invalid", "actor@example.invalid", "hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(customerActor);
        await context.SaveChangesAsync();
        var service = CreateService(context, customerActor.Id);

        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.CreateAsync(customerActor.Id, "admin2@example.invalid", UserRole.PlatformAdmin, StrongPassword)).Outcome);
        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.UpdateAsync(customerActor.Id, admin.Id, admin.Email, UserRole.Customer, UserStatus.Active, null)).Outcome);
        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.UpdateAsync(customerActor.Id, target.Id, target.Email, UserRole.PlatformAdmin, UserStatus.Active, null)).Outcome);
        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.DeactivateAsync(customerActor.Id, admin.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Edit_without_password_preserves_hash_and_reset_replaces_it()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, AppUser target) = await SeedAsync(context);
        var service = CreateService(context, admin.Id);
        string originalHash = target.PasswordHash;

        UserAdministrationResult edit = await service.UpdateAsync(
            admin.Id,
            target.Id,
            "renamed@example.invalid",
            UserRole.Customer,
            UserStatus.Active,
            newPassword: null);
        Assert.Equal(UserAdministrationOutcome.Success, edit.Outcome);
        AppUser stored = await context.AppUsers.IgnoreQueryFilters().SingleAsync(user => user.Id == target.Id);
        Assert.Equal(originalHash, stored.PasswordHash);
        Assert.Equal("renamed@example.invalid", stored.Email);

        UserAdministrationResult reset = await service.UpdateAsync(
            admin.Id,
            target.Id,
            "renamed@example.invalid",
            UserRole.Customer,
            UserStatus.Active,
            "Different-Pass-456!");
        Assert.Equal(UserAdministrationOutcome.Success, reset.Outcome);
        stored = await context.AppUsers.IgnoreQueryFilters().SingleAsync(user => user.Id == target.Id);
        Assert.NotEqual(originalHash, stored.PasswordHash);
        Assert.True(new Pbkdf2PasswordHasher().Verify(stored.PasswordHash, "Different-Pass-456!"));
        Assert.Contains(await context.UserManagementAudits.IgnoreQueryFilters().ToArrayAsync(), audit => audit.Action == "PasswordReset");
    }

    [SkippableFact]
    public async Task Self_role_change_and_self_deactivation_are_forbidden()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, _) = await SeedAsync(context);
        var service = CreateService(context, admin.Id);

        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.UpdateAsync(admin.Id, admin.Id, admin.Email, UserRole.Customer, UserStatus.Active, null)).Outcome);
        Assert.Equal(
            UserAdministrationOutcome.Forbidden,
            (await service.DeactivateAsync(admin.Id, admin.Id)).Outcome);
    }

    [SkippableFact]
    public async Task Cross_tenant_and_reference_targets_are_not_found_or_forbidden()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, AppUser target) = await SeedAsync(context);
        AppUser foreign = AppUser.Create(11, "foreign2@example.invalid", "foreign2@example.invalid", "hash", UserRole.Customer, false, null, false, Now);
        context.AppUsers.Add(foreign);
        await context.SaveChangesAsync();
        var service = CreateService(context, admin.Id);
        var referenceService = CreateService(context, admin.Id, 83, TenantKind.ReferenceTest);

        Assert.Equal(
            UserAdministrationOutcome.NotFound,
            (await service.UpdateAsync(admin.Id, foreign.Id, foreign.Email, UserRole.Customer, UserStatus.Active, null)).Outcome);
        Assert.Equal(
            UserAdministrationOutcome.ReferenceTenant,
            (await referenceService.UpdateAsync(admin.Id, target.Id, target.Email, UserRole.Customer, UserStatus.Active, null)).Outcome);
    }

    [SkippableFact]
    public async Task Department_grants_survive_user_updates()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        (AppUser admin, AppUser target) = await SeedAsync(context);
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative, Now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        context.UserDepartmentAccesses.Add(UserDepartmentAccess.Create(10, target.Id, department.Id));
        await context.SaveChangesAsync();
        var service = CreateService(context, admin.Id);

        Assert.Equal(
            UserAdministrationOutcome.Success,
            (await service.UpdateAsync(admin.Id, target.Id, target.Email, UserRole.Customer, UserStatus.Active, null)).Outcome);
        Assert.Single(await context.UserDepartmentAccesses.IgnoreQueryFilters().ToArrayAsync());
    }

    private static UserAdministrationService CreateService(
        BplaboralDbContext context,
        long actorId,
        long tenantId = 10,
        TenantKind kind = TenantKind.Customer)
    {
        return new UserAdministrationService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, kind)),
            new FixedCurrentUserAccessor(actorId),
            new Pbkdf2PasswordHasher(),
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

    private static async Task<(AppUser Admin, AppUser Target)> SeedAsync(BplaboralDbContext context)
    {
        Tenant reference = Tenant.CreateReferenceTest(83, "Referencia sintética");
        Tenant customer = Tenant.CreateCustomer(10, "Cliente sintético");
        Tenant other = Tenant.CreateCustomer(11, "Otro cliente sintético");
        Pbkdf2PasswordHasher hasher = new();
        AppUser admin = AppUser.Create(10, "admin@example.invalid", "admin@example.invalid", hasher.Hash(StrongPassword), UserRole.PlatformAdmin, false, null, false, Now);
        AppUser target = AppUser.Create(10, "target@example.invalid", "target@example.invalid", hasher.Hash(StrongPassword), UserRole.Customer, false, null, false, Now);
        context.Tenants.AddRange(reference, customer, other);
        context.AppUsers.AddRange(admin, target);
        await context.SaveChangesAsync();
        return (admin, target);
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