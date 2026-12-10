using System.Text;

using Bplaboral.Application.Etl;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Etl;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-15 PostgreSQL tests: staged legacy import with explicit quarantine. Synthetic data
/// only (FIX-ETL-DIRTY shape); each test creates an ephemeral migrated database. Reference
/// rows are seeded first because a legacy row may only reference an already-imported record.
/// </summary>
public sealed class LegacyImportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Dirty_input_quarantines_every_invalid_row_and_merges_valid_ones()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        await SeedTargetsAsync(context, 10, "SYNTH-REF-001", "SYNTH-REF-002");
        var service = CreateService(context);

        LegacyImportResult result = await service.ImportAsync(Csv(
            "row_id,tenant_id,reference_id,record_date,amount,category,label",
            "SYNTH-ETL-001,10,SYNTH-REF-001,2026-01-15,10.00,1,Departamento Sintético 10-001",
            "SYNTH-ETL-DUP,10,SYNTH-REF-002,2026-01-15,11.00,1,Departamento Sintético 10-002",
            "SYNTH-ETL-DUP,10,SYNTH-REF-003,2026-01-15,12.00,1,Departamento Sintético 10-003",
            "SYNTH-ETL-ZERO,10,SYNTH-REF-004,0000-00-00,14.00,1,Departamento Sintético 10-004",
            "SYNTH-ETL-BAD,10,SYNTH-REF-005,2026-01-15,not-a-number,1,Departamento Sintético 10-005",
            "SYNTH-ETL-UNKNOWN,10,SYNTH-REF-006,2026-01-15,15.00,99,Categoría desconocida 10-006",
            "SYNTH-ETL-TENANT,99999,SYNTH-REF-007,2026-01-15,16.00,1,Tenant desconocido 99999",
            "SYNTH-ETL-REF,83,SYNTH-REF-008,2026-01-15,17.00,1,Tenant de referencia 83",
            ",10,SYNTH-REF-008,2026-01-15,17.00,1,Sin identificador"), "departamentos");

        Assert.Equal(LegacyImportOutcome.Success, result.Outcome);
        LegacyImportReport report = result.Report!;
        Assert.Equal(9, report.InputRows);
        Assert.Equal(2, report.AcceptedRows);
        Assert.Equal(7, report.QuarantinedRows);
        Assert.False(report.WasIdempotentReplay);

        // Every rejection reason is explicit and machine-readable.
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.DuplicateRowId && summary.Count == 1);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.ZeroDate);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.MalformedNumber);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.UnknownCategory);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.UnknownTenant);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.ReferenceTenant);
        Assert.Contains(report.QuarantineReasons, summary => summary.Reason == LegacyQuarantineReasonCode.MissingRowId);

        // Only rows scoped to customer tenants were staged; the reference tenant 83 row is quarantined.
        Assert.All(
            await context.LegacyImportStagingRows.IgnoreQueryFilters().ToListAsync(),
            row => Assert.True(row.TenantId is 10 or 11, "Only customer tenants may be staged."));
    }

    [SkippableFact]
    public async Task Same_file_imported_twice_is_idempotent_and_produces_identical_state()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        await SeedTargetsAsync(context, 10, "SYNTH-REF-001", "SYNTH-REF-002");
        var service = CreateService(context);

        const string csv = """
            row_id,tenant_id,reference_id,record_date,amount,category,label
            SYNTH-IDEM-001,10,SYNTH-REF-001,2026-01-15,10.00,1,Departamento Sintético 10-001
            SYNTH-IDEM-002,10,SYNTH-REF-002,2026-01-15,11.00,2,Departamento Sintético 10-002
            """;

        LegacyImportReport first = (await service.ImportAsync(Csv(csv), "departamentos")).Report!;
        LegacyImportReport second = (await service.ImportAsync(Csv(csv), "departamentos")).Report!;

        Assert.False(first.WasIdempotentReplay);
        Assert.True(second.WasIdempotentReplay);
        Assert.Equal(first.BatchId, second.BatchId);
        Assert.Equal(first.InputSha256, second.InputSha256);
        Assert.Equal(first.AcceptedRows, second.AcceptedRows);
        Assert.Equal(first.QuarantinedRows, second.QuarantinedRows);

        // Deterministic rerun: identical target state, no duplicated rows or batches.
        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Equal(2, await verify.LegacyImportTargets.IgnoreQueryFilters().CountAsync());
        Assert.Equal(2, await verify.LegacyImportStagingRows.IgnoreQueryFilters().CountAsync());
        Assert.Single(await verify.LegacyImportBatches.IgnoreQueryFilters().ToListAsync());
    }

    [SkippableFact]
    public async Task Quarantine_records_preserve_row_keys_and_reasons_without_pii()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        await SeedTargetsAsync(context, 10, "SYNTH-REF-001");
        var service = CreateService(context);

        LegacyImportResult result = await service.ImportAsync(Csv(
            "row_id,tenant_id,reference_id,record_date,amount,category,label",
            "SYNTH-Q-001,10,SYNTH-REF-001,2026-01-15,10.00,1,Válido",
            "SYNTH-Q-002,10,SYNTH-REF-MISSING,2026-01-15,11.00,1,Huérfano"), "departamentos");

        Assert.Equal(1, result.Report!.QuarantinedRows);
        await using BplaboralDbContext verify = database.CreateContext();
        LegacyQuarantineRecord record = await verify.LegacyQuarantineRecords
            .IgnoreQueryFilters()
            .SingleAsync(record => record.Reason == LegacyQuarantineReason.OrphanReference);
        Assert.Equal("SYNTH-Q-002", record.RowId);
        Assert.Equal(2, record.RowNumber);
        Assert.Contains("SYNTH-REF-MISSING", record.RawPayload, StringComparison.Ordinal);
    }

    [SkippableFact]
    public async Task Report_is_retrievable_by_batch_id()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        await SeedTargetsAsync(context, 10, "SYNTH-REF-001");
        var service = CreateService(context);

        LegacyImportReport imported = (await service.ImportAsync(Csv(
            "row_id,tenant_id,reference_id,record_date,amount,category,label",
            "SYNTH-RPT-001,10,SYNTH-REF-001,2026-01-15,10.00,1,Etiqueta sintética"), "glosario")).Report!;

        LegacyImportReport? stored = await service.GetReportAsync(imported.BatchId);
        Assert.NotNull(stored);
        Assert.Equal(imported.BatchId, stored.BatchId);
        Assert.Equal(imported.AcceptedRows, stored.AcceptedRows);
        Assert.Equal(imported.InputSha256, stored.InputSha256);
        Assert.Null(await service.GetReportAsync(Guid.NewGuid()));
    }

    [SkippableFact]
    public async Task Invalid_inputs_are_rejected_without_writing_batches()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var service = CreateService(context);

        Assert.Equal(LegacyImportOutcome.InvalidSourceTable, (await service.ImportAsync(Csv("h"), " ")).Outcome);
        Assert.Equal(LegacyImportOutcome.EmptyInput, (await service.ImportAsync(Csv(string.Empty), "departamentos")).Outcome);

        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Empty(await verify.LegacyImportBatches.IgnoreQueryFilters().ToListAsync());
    }

    [SkippableFact]
    public async Task Duplicate_merge_keys_within_batch_are_deduplicated()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        await SeedTargetsAsync(context, 10, "SYNTH-REF-001");
        var service = CreateService(context);

        // Both rows reference the same existing key: both are accepted into staging, but the
        // merge deduplicates on (tenant, reference) so only the pre-seeded target remains.
        LegacyImportReport report = (await service.ImportAsync(Csv(
            "row_id,tenant_id,reference_id,record_date,amount,category,label",
            "SYNTH-DD-001,10,SYNTH-REF-001,2026-01-15,10.00,1,Primera",
            "SYNTH-DD-002,10,SYNTH-REF-001,2026-01-15,20.00,1,Segunda"), "departamentos")).Report!;

        Assert.Equal(2, report.AcceptedRows);
        await using BplaboralDbContext verify = database.CreateContext();
        Assert.Equal(2, await verify.LegacyImportStagingRows.IgnoreQueryFilters().CountAsync());
        Assert.Equal(1, await verify.LegacyImportTargets.IgnoreQueryFilters().CountAsync());
    }

    private static LegacyImportService CreateService(BplaboralDbContext context) =>
        new(context, new FixedTimeProvider(Now));

    private static MemoryStream Csv(params string[] lines) =>
        new(Encoding.UTF8.GetBytes(string.Join('\n', lines)), writable: false);

    private static async Task SeedAsync(BplaboralDbContext context)
    {
        context.Tenants.AddRange(
            Tenant.CreateCustomer(10, "Cliente A sintético"),
            Tenant.CreateCustomer(11, "Cliente B sintético"));
        await context.SaveChangesAsync();
    }

    private static async Task SeedTargetsAsync(BplaboralDbContext context, long tenantId, params string[] referenceIds)
    {
        foreach (string referenceId in referenceIds)
        {
            context.LegacyImportTargets.Add(LegacyImportTarget.FromStaging(
                LegacyImportStagingRow.Create($"SEED-{referenceId}", tenantId, referenceId, new DateOnly(2026, 1, 1), 0m, 1, "Referencia sembrada"),
                batchId: 0,
                mergedAtUtc: Now));
        }

        await context.SaveChangesAsync();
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