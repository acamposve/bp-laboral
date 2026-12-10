using System.Text;

using Bplaboral.Application.Etl;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Etl;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T2-13 PostgreSQL staging/quarantine coverage. All rows are synthetic; no Legacy tree or
/// production data is touched.
/// </summary>
public sealed class Slice2ImportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 21, 0, 0, TimeSpan.Zero);
    private const string Header = "entity,rowId,tenantId,parentId,name,category,score,grade,acreditacion\n";

    [SkippableFact]
    public async Task Valid_rows_are_staged_and_merged_with_valuation_reference()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new Slice2ImportService(context, new FixedTimeProvider(Now));
        string csv = Header +
            "departamento,d1,10,,Administración,1,,,\n" +
            "cargo,c1,10,d1,Analista,1,,,\n" +
            "valoracion,v1,10,c1,,1,500,G2,1\n";

        Slice2ImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(Slice2ImportOutcome.Success, result.Outcome);
        Assert.Equal(3, result.Report!.AcceptedRows);
        Assert.Equal(0, result.Report.QuarantinedRows);
        Assert.Single(await context.Departments.IgnoreQueryFilters().ToArrayAsync());
        Assert.Single(await context.JobRoles.IgnoreQueryFilters().ToArrayAsync());
        Assert.Single(await context.ImportedValuations.IgnoreQueryFilters().ToArrayAsync());
        Assert.Equal(500, (await context.ImportedValuations.IgnoreQueryFilters().SingleAsync()).LegacyScore);
    }

    [SkippableFact]
    public async Task Orphans_duplicates_references_and_category_mismatches_are_quarantined()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new Slice2ImportService(context, new FixedTimeProvider(Now));
        string csv = Header +
            "departamento,d1,10,,Administración,1,,,\n" +
            "departamento,d1,10,,Duplicado,1,,,\n" +
            "departamento,d2,83,,Referencia,1,,,\n" +
            "cargo,c1,10,,Sin padre,1,,,\n" +
            "cargo,c2,10,d1,Taller,2,,,\n" +
            "valoracion,v1,10,,,1,100,,0\n";

        Slice2ImportResult result = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(Slice2ImportOutcome.Success, result.Outcome);
        Assert.Equal(1, result.Report!.AcceptedRows);
        Assert.Equal(5, result.Report.QuarantinedRows);
        Assert.Contains(result.Report.QuarantineReasons, reason => reason.Reason == Slice2QuarantineReason.DuplicateRowId);
        Assert.Contains(result.Report.QuarantineReasons, reason => reason.Reason == Slice2QuarantineReason.ReferenceTenant);
        Assert.Contains(result.Report.QuarantineReasons, reason => reason.Reason == Slice2QuarantineReason.MissingParent);
        Assert.Contains(result.Report.QuarantineReasons, reason => reason.Reason == Slice2QuarantineReason.CategoryMismatch);
    }

    [SkippableFact]
    public async Task Same_checksum_is_idempotent_and_does_not_duplicate_entities()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético"));
        await context.SaveChangesAsync();
        var service = new Slice2ImportService(context, new FixedTimeProvider(Now));
        string csv = Header + "departamento,d1,10,,Administración,1,,,\n";

        Slice2ImportResult first = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));
        Slice2ImportResult second = await service.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(csv)));

        Assert.Equal(Slice2ImportOutcome.Success, first.Outcome);
        Assert.Equal(Slice2ImportOutcome.Success, second.Outcome);
        Assert.True(second.Report!.WasIdempotentReplay);
        Assert.Single(await context.Departments.IgnoreQueryFilters().ToArrayAsync());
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