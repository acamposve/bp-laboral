using System.Text;

using Bplaboral.Application.Benefits;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// BEN-7/BEN-8 PostgreSQL tests: orphan rows are quarantined, old-model rows are archived
/// without activation, and replay of the same input is idempotent.
/// </summary>
public sealed class BenefitsImportTests
{
    private const string Header = "source,rowId,tenantId,periodId,periodName,name,amount,headcount,frequency,kind,budget";

    private static readonly DateTimeOffset Now = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Orphan_rows_are_quarantined_and_old_model_rows_are_archived()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new BenefitsImportService(context, new FixedTimeProvider(Now));

        string csv = string.Join('\n',
            "source,rowId,tenantId,periodId,periodName,name,amount,headcount,frequency,kind,budget",
            "nuevo,r-1,10,P-1,Periodo 2026,Seguro sintético,100.50,3,12,1,5000",
            "nuevo,r-2,10,,,Huérfana sintética,50,1,12,1,100",
            "antiguo,r-3,10,P-9,Matriz antigua,Fila antigua,1.234,2,12,1,999",
            "nuevo,r-1,10,P-1,Periodo 2026,Seguro duplicado,100.50,3,12,1,5000");
        BenefitsImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(BenefitsImportOutcome.Success, result.Outcome);
        BenefitsImportReport report = result.Report!;
        Assert.Equal(4, report.InputRows);
        Assert.Equal(1, report.StagedRows);
        Assert.Equal(1, report.ArchivedRows);
        Assert.Equal(2, report.QuarantinedRows);
        Assert.Contains(report.QuarantineByReason, summary => summary.Reason == BenefitsQuarantineReason.MissingPeriod);
        Assert.Contains(report.QuarantineByReason, summary => summary.Reason == BenefitsQuarantineReason.DuplicateRowId);
    }

    [SkippableFact]
    public async Task Old_model_rows_are_never_activated_into_live_benefits()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new BenefitsImportService(context, new FixedTimeProvider(Now));

        string csv = string.Join('\n',
            Header,
            "antiguo,r-1,10,P-1,Matriz antigua,Fila antigua,1.234,2,12,1,500");
        BenefitsImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(BenefitsImportOutcome.Success, result.Outcome);
        Assert.Equal(1, result.Report!.ArchivedRows);
        Assert.Equal(0, result.Report.StagedRows);
        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Empty(await verify.Benefits.IgnoreQueryFilters().ToArrayAsync());
        LegacyBenefitArchiveRow[] archived = await verify.LegacyBenefitArchiveRows.IgnoreQueryFilters().ToArrayAsync();
        Assert.Single(archived);
        Assert.Equal("1.234", archived[0].RawAmount);
    }

    [SkippableFact]
    public async Task Replay_of_same_input_is_idempotent()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new BenefitsImportService(context, new FixedTimeProvider(Now));

        string csv = string.Join('\n',
            Header,
            "nuevo,r-1,10,P-1,Periodo 2026,Seguro sintético,100.50,3,12,1,5000");
        BenefitsImportResult first = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));
        BenefitsImportResult second = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(BenefitsImportOutcome.Success, first.Outcome);
        Assert.Equal(BenefitsImportOutcome.Success, second.Outcome);
        Assert.True(second.Report!.WasIdempotentReplay);
        Assert.Equal(first.Report!.BatchId, second.Report.BatchId);
        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Single(await verify.BenefitsImportStagingRows.IgnoreQueryFilters().ToArrayAsync());
    }

    [SkippableFact]
    public async Task Invalid_frequency_and_reference_tenant_are_quarantined()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new BenefitsImportService(context, new FixedTimeProvider(Now));

        string csv = string.Join('\n',
            Header,
            "nuevo,r-1,10,P-1,Periodo,Seguro,100,1,7,1,500",
            "nuevo,r-2,83,P-1,Periodo,Compartido,100,1,12,1,500");
        BenefitsImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(2, result.Report!.QuarantinedRows);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == BenefitsQuarantineReason.InvalidFrequency);
        Assert.Contains(result.Report.QuarantineByReason, summary => summary.Reason == BenefitsQuarantineReason.ReferenceTenant);
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}