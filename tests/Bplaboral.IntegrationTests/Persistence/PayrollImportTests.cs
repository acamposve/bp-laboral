using System.Text;

using Bplaboral.Application.Payroll;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// Staged legacy payroll/period import (PER-4/PER-5, NOM-3/4/5) against PostgreSQL 18.6.
/// Synthetic fixtures only (A-002); nothing is written to live payroll/period tables.
/// </summary>
public sealed class PayrollImportTests
{
    [SkippableFact]
    public async Task Import_stages_valid_rows_and_quarantines_rule_violations()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long departmentId, long jobRoleId) = await SeedAsync(context, tenantId);
        context.Tenants.Add(Tenant.CreateCustomer(11, "Otro cliente sintético"));
        await context.SaveChangesAsync();
        var service = new PayrollImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,departmentId,jobRoleId,baseSalary,monthlySalary,annualPackage,foreignCurrencyMonthly",
            $"n-1,{tenantId},{periodId},{departmentId},{jobRoleId},1500,1500,18000,0",
            $"n-2,{tenantId},0,{departmentId},{jobRoleId},0,0,0,0",
            $"n-3,{tenantId},99999,{departmentId},{jobRoleId},500,500,6000,0",
            $"n-4,{tenantId},{periodId},{departmentId},{jobRoleId},2000,2000,1000,0",
            $"n-5,999,{periodId},{departmentId},{jobRoleId},500,500,6000,0",
            $"n-6,{tenantId},{periodId},{departmentId},99999,500,500,6000,0",
            "n-6,10,1,1,1,100,100,1200,0",
            ",10,1,1,100,100,1200,0",
            $"n-1,{tenantId},{periodId},{departmentId},{jobRoleId},100,100,1200,0",
            $"n-7,{tenantId},{periodId},{departmentId},{jobRoleId},3000,2000,6000,0");
        PayrollImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));
        Assert.Equal(PayrollImportOutcome.Success, result.Outcome);
        Assert.NotNull(result.Report);
        Assert.Equal(10, result.Report!.InputRows);
        Assert.Equal(2, result.Report.StagedRows);
        Assert.Equal(8, result.Report.QuarantinedRows);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PayrollQuarantineReason.MissingRowId);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PayrollQuarantineReason.DuplicateRowId);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PayrollQuarantineReason.UnknownTenant);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PayrollQuarantineReason.MissingPeriod);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == PayrollQuarantineReason.SalaryRangeViolation);

        // The import never writes live payroll rows.
        Assert.Equal(0, await context.PayrollEntries.IgnoreQueryFilters().CountAsync());
    }

    [SkippableFact]
    public async Task Import_is_idempotent_by_checksum()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long departmentId, long jobRoleId) = await SeedAsync(context, tenantId);
        var service = new PayrollImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,departmentId,jobRoleId,baseSalary,monthlySalary,annualPackage,foreignCurrencyMonthly",
            $"n-1,{tenantId},{periodId},{departmentId},{jobRoleId},1500,1500,18000,0");
        PayrollImportReport first = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        PayrollImportReport second = (await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)))).Report!;
        Assert.True(second.WasIdempotentReplay);
        Assert.Equal(first.BatchId, second.BatchId);
        Assert.Equal(first.StagedRows, second.StagedRows);

        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Equal(1, await verify.PayrollImportStagingRows.IgnoreQueryFilters().CountAsync());
        Assert.Single(await verify.LegacyImportBatches.IgnoreQueryFilters().ToListAsync());
    }

    [SkippableFact]
    public async Task Nom3_zero_salary_is_staged_incomplete_and_nom5_precision_is_flagged()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        long tenantId = 10;
        (long periodId, long departmentId, long jobRoleId) = await SeedAsync(context, tenantId);
        var service = new PayrollImportService(context, FixedTime());
        string csv = string.Join('\n',
            "rowId,tenantId,periodId,departmentId,jobRoleId,baseSalary,monthlySalary,annualPackage,foreignCurrencyMonthly",
            $"n-1,{tenantId},0,{departmentId},{jobRoleId},0,0,0,0",
            $"n-2,{tenantId},{periodId},{departmentId},{jobRoleId},1500.555,1500.555,18000,0");
        PayrollImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));
        Assert.Equal(PayrollImportOutcome.Success, result.Outcome);
        Assert.Equal(2, result.Report!.StagedRows);

        await using BplaboralDbContext verify = database.CreateContext();
        PayrollImportStagingRow zero = await verify.PayrollImportStagingRows.IgnoreQueryFilters()
            .SingleAsync(row => row.LegacyRowId == "n-1");
        Assert.True(zero.Incomplete);
        Assert.Equal(0m, zero.MonthlySalary);
        Assert.False(zero.PrecisionLost);

        PayrollImportStagingRow truncated = await verify.PayrollImportStagingRows.IgnoreQueryFilters()
            .SingleAsync(row => row.LegacyRowId == "n-2");
        Assert.True(truncated.PrecisionLost);
        Assert.Equal(1500.56m, truncated.MonthlySalary);
        Assert.Equal(1500.56m, truncated.BaseSalary);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static async Task<(long PeriodId, long DepartmentId, long JobRoleId)> SeedAsync(BplaboralDbContext context, long tenantId)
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
        Period period = Period.Create(tenantId, PeriodKind.Payroll, "Nómina 2026-12", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), FixedNow());
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        return (period.Id, department.Id, job.Id);
    }

    private static DateTimeOffset FixedNow() => new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    private static TimeProvider FixedTime() => new FixedTimeProviderInstance();

    private sealed class FixedTimeProviderInstance : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow();
    }
}