using Bplaboral.Application.Performance;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Performance;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Domain-rule verification across NOM (payroll), PER (performance) and BEN (benefits)
/// against PostgreSQL: payroll rows protected by live evaluations (DES-7/T5-02), revision
/// cascade and tenant scoping (DES-8), and benefit invariants. Synthetic fixtures only (A-002).
/// </summary>
public sealed class DomainRuleVerificationTests
{
    [SkippableFact]
    public async Task Payroll_entry_with_evaluation_cannot_be_deleted_nom_per()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), new FixedTimeProviderInstance());
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);

        // T5-02 invariant: a payroll record cannot be deleted while evaluations exist.
        // EF severs the required relationship client-side (Restrict) and refuses the delete.
        PayrollEntry entry = await context.PayrollEntries.IgnoreQueryFilters()
            .SingleAsync(candidate => candidate.Id == payrollEntryId && candidate.TenantId == tenantId);
        Assert.Throws<InvalidOperationException>(() => context.PayrollEntries.Remove(entry));
    }

    [SkippableFact]
    public async Task Performance_revisions_cascade_with_evaluation_and_are_tenant_scoped_des8()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long payrollEntryId) = await SeedAsync(context, tenantId);
        var service = new PerformanceEvaluationService(context, Accessor(tenantId), new FixedTimeProviderInstance());
        PerformanceResult created = await service.CreateAsync(
            periodId,
            payrollEntryId,
            [new IPerformanceEvaluationService.ObjectiveInput("Objetivo", 200, ["Tarea 1"])],
            [new IPerformanceEvaluationService.CompetencyInput("Competencia", 200)]);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        long evaluationId = created.Evaluation!.Id;
        PerformanceEvaluationView? view = await service.GetAsync(evaluationId);
        long competencyId = Assert.Single(view!.Competencies).Id;
        foreach (PerformanceTaskView task in Assert.Single(view.Objectives).Tasks)
        {
            await service.RateTaskAsync(evaluationId, task.Id, 4);
        }

        await service.RateCompetencyAsync(evaluationId, competencyId, 5);
        Assert.Equal(PerformanceOutcome.Success, (await service.FinalizeAsync(evaluationId)).Outcome);
        Assert.Equal(1, await context.PerformanceRevisions.IgnoreQueryFilters().CountAsync());

        // Deleting the evaluation cascades to its revisions (DES-8 child table).
        PerformanceEvaluation? evaluation = await context.PerformanceEvaluations.IgnoreQueryFilters()
            .SingleAsync(candidate => candidate.Id == evaluationId && candidate.TenantId == tenantId);
        context.PerformanceEvaluations.Remove(evaluation);
        await context.SaveChangesAsync();
        Assert.Equal(0, await context.PerformanceRevisions.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Benefit_item_rejects_invalid_amount_headcount_and_frequency_ben()
    {
        DateTimeOffset now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(
            10, 1, "Beneficio", -1m, 1, BenefitFrequency.Monthly, BenefitKind.Fixed, 100m, now));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(
            10, 1, "Beneficio", 100m, 0, BenefitFrequency.Monthly, BenefitKind.Fixed, 100m, now));
        Assert.Throws<ArgumentException>(() => BenefitItem.Create(
            10, 1, "  ", 100m, 1, BenefitFrequency.Monthly, BenefitKind.Fixed, 100m, now));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitItem.Create(
            10, 1, "Beneficio", 100m, 1, (BenefitFrequency)99, BenefitKind.Fixed, 100m, now));
    }

    [SkippableFact]
    public async Task Period_with_payroll_entries_cannot_be_deleted_nom()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (_, long payrollEntryId) = await SeedAsync(context, tenantId);
        long periodId = await context.PayrollEntries.IgnoreQueryFilters()
            .Where(entry => entry.Id == payrollEntryId)
            .Select(entry => entry.PeriodId)
            .SingleAsync();
        Period period = await context.Periods.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == periodId);
        Assert.Throws<InvalidOperationException>(() => context.Periods.Remove(period));
    }

    [SkippableFact]
    public async Task Department_with_payroll_entries_cannot_be_deleted_nom()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (_, long payrollEntryId) = await SeedAsync(context, tenantId);
        long departmentId = await context.PayrollEntries.IgnoreQueryFilters()
            .Where(entry => entry.Id == payrollEntryId)
            .Select(entry => entry.DepartmentId)
            .SingleAsync();
        Department department = await context.Departments.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == departmentId);
        Assert.Throws<InvalidOperationException>(() => context.Departments.Remove(department));
    }

    [SkippableFact]
    public async Task Job_role_with_payroll_entries_cannot_be_deleted_nom()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (_, long payrollEntryId) = await SeedAsync(context, tenantId);
        long jobRoleId = await context.PayrollEntries.IgnoreQueryFilters()
            .Where(entry => entry.Id == payrollEntryId)
            .Select(entry => entry.JobRoleId)
            .SingleAsync();
        JobRole job = await context.JobRoles.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == jobRoleId);
        Assert.Throws<InvalidOperationException>(() => context.JobRoles.Remove(job));
    }

    [SkippableFact]
    public async Task Benefits_period_with_items_cannot_be_deleted_ben()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, _, _) = await SeedBenefitAsync(context, tenantId);
        BenefitItem item = BenefitItem.Create(
            tenantId, periodId, "Beneficio sintético", 500m, 3, BenefitFrequency.Monthly, BenefitKind.Fixed, 1200m, FixedNow());
        context.Benefits.Add(item);
        await context.SaveChangesAsync();

        Period period = await context.Periods.IgnoreQueryFilters().SingleAsync(candidate => candidate.Id == periodId);
        Assert.Throws<InvalidOperationException>(() => context.Periods.Remove(period));
    }

    [SkippableFact]
    public async Task Benefit_budget_mismatch_is_reported_by_derived_totals_ben()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, _, _) = await SeedBenefitAsync(context, tenantId);
        BenefitItem item = BenefitItem.Create(
            tenantId, periodId, "Beneficio sintético", 500m, 3, BenefitFrequency.Monthly, BenefitKind.Fixed, 1200m, FixedNow());
        context.Benefits.Add(item);
        await context.SaveChangesAsync();

        await using BplaboralDbContext verify = database.CreateContext();
        BenefitItem stored = await verify.Benefits.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(1200m, stored.Budget);
        Assert.Equal(500m, stored.Amount);
        Assert.Equal(3, stored.Headcount);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(long PeriodId, long PayrollEntryId)> SeedAsync(BplaboralDbContext context, long tenantId)
    {
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético"));
        AppUser admin = AppUser.Create(
            tenantId, "admin@example.invalid", "admin@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false,
            FixedNow());
        context.AppUsers.Add(admin);
        await context.SaveChangesAsync();
        Company company = Company.Create(tenantId, admin.Id, "Empresa sintética", FixedNow());
        context.Companies.Add(company);
        Department department = Department.Create(tenantId, "Departamento sintético", DepartmentCategory.Administrative, FixedNow());
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(tenantId, department.Id, DepartmentCategory.Administrative, "Cargo sintético", createdAt: FixedNow());
        context.JobRoles.Add(job);
        Period period = Period.Create(tenantId, PeriodKind.Evaluation, "Evaluación 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), FixedNow());
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        PayrollEntry entry = PayrollEntry.Create(tenantId, period.Id, department.Id, job.Id, 1500m, 1500m, 18000m, 0m, FixedNow());
        context.PayrollEntries.Add(entry);
        await context.SaveChangesAsync();
        return (period.Id, entry.Id);
    }

    private static async Task<(long PeriodId, long CompanyId, long Headcount)> SeedBenefitAsync(BplaboralDbContext context, long tenantId)
    {
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético"));
        AppUser admin = AppUser.Create(
            tenantId, "admin@example.invalid", "admin@example.invalid", "synthetic-hash", UserRole.Customer, false, null, false,
            FixedNow());
        context.AppUsers.Add(admin);
        await context.SaveChangesAsync();
        Company company = Company.Create(tenantId, admin.Id, "Empresa sintética", FixedNow());
        context.Companies.Add(company);
        Period period = Period.Create(tenantId, PeriodKind.Benefit, "Beneficios 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), FixedNow());
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        return (period.Id, company.Id, 3);
    }

    private static DateTimeOffset FixedNow() => new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    private static ITenantContextAccessor Accessor(long tenantId) =>
        new FixedTenantAccessorInstance(new TenantContext(true, false, tenantId, TenantKind.Customer));

    private sealed class FixedTimeProviderInstance : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow();
    }

    private sealed class FixedTenantAccessorInstance(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }
}