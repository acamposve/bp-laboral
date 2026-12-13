using System.Text.Json;

using Bplaboral.Application.Payroll;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Payroll;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.SeedTool;

/// <summary>
/// T3-13 / G-08 B: local synthetic backfill path. It seeds a fixed synthetic tenant, a small
/// explicit month-code mapping and deterministic rows, then runs the same service the tests
/// exercise. No HTTP endpoint exists, no production tenant is accepted and no real data is read.
/// </summary>
internal static class BackfillCommand
{
    private const long SyntheticTenantId = 9_001;
    private const string SyntheticTenantName = "Synthetic backfill tenant (local/CI-only, synthetic)";

    private static readonly DateTimeOffset FixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly (int Code, int Year, int Month, string Label)[] SyntheticMappings =
    [
        (202601, 2026, 1, "2026-01"),
        (202602, 2026, 2, "2026-02"),
        (202603, 2026, 3, "2026-03"),
    ];

    private static readonly LegacyPayrollPeriodRow[] SyntheticRows =
    [
        new(1, "SYNTH-BACKFILL-001", 202601),
        new(2, "SYNTH-BACKFILL-002", 202601),
        new(3, "SYNTH-BACKFILL-003", 202602),
        new(4, "SYNTH-BACKFILL-004", 202602),
        new(5, "SYNTH-BACKFILL-005", 202602),
        new(6, "SYNTH-BACKFILL-006", 202603),
        new(7, "SYNTH-BACKFILL-007", 999999),
        new(8, "SYNTH-BACKFILL-008", 0),
        new(9, "SYNTH-BACKFILL-009", null),
    ];

    internal static async Task<int> RunAsync(string[] args)
    {
        string? connection = GetOption(args, "--connection");
        string? reportPath = GetOption(args, "--report");
        if (string.IsNullOrWhiteSpace(connection))
        {
            Console.Error.WriteLine("backfill-periods requires --connection <cs> [--report <path>].");
            return 2;
        }

        DbContextOptions<BplaboralDbContext> options = new DbContextOptionsBuilder<BplaboralDbContext>()
            .UseNpgsql(connection)
            .Options;

        await using var dbContext = new BplaboralDbContext(options);

        Tenant? tenant = await dbContext.Tenants
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == SyntheticTenantId);
        if (tenant is null)
        {
            tenant = Tenant.CreateCustomer(SyntheticTenantId, SyntheticTenantName, FixedNow);
            dbContext.Tenants.Add(tenant);
            await dbContext.SaveChangesAsync();
        }
        else if (tenant.Kind != TenantKind.Customer
            || !tenant.IsActive
            || !tenant.Name.Contains("synthetic", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("backfill-periods: the fixed tenant 9001 is not the active synthetic tenant; refusing.");
            return 1;
        }

        int[] codes = SyntheticMappings.Select(mapping => mapping.Code).ToArray();
        List<int> existingCodes = await dbContext.LegacyMonthCodes
            .IgnoreQueryFilters()
            .Where(mapping => mapping.TenantId == SyntheticTenantId && codes.Contains(mapping.Code))
            .Select(mapping => mapping.Code)
            .ToListAsync();
        foreach ((int code, int year, int month, string label) in SyntheticMappings)
        {
            if (existingCodes.Contains(code))
            {
                continue;
            }

            dbContext.LegacyMonthCodes.Add(
                LegacyMonthCode.Create(SyntheticTenantId, code, year, month, label, FixedNow));
        }

        await dbContext.SaveChangesAsync();

        var service = new PeriodBackfillService(
            dbContext,
            new FixedTenantAccessor(new TenantContext(true, false, SyntheticTenantId, TenantKind.Customer)),
            new FixedTimeProvider(FixedNow));
        PeriodBackfillResult result = await service.BackfillAsync(SyntheticRows);
        if (result.Outcome != PeriodBackfillOutcome.Success || result.Report is null)
        {
            Console.Error.WriteLine($"backfill-periods: {result.Outcome}.");
            return 1;
        }

        var serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true,
        };
        string report = JsonSerializer.Serialize(result.Report, serializerOptions);
        Console.WriteLine(report);
        if (!string.IsNullOrWhiteSpace(reportPath))
        {
            await File.WriteAllTextAsync(reportPath, report + "\n");
        }

        return 0;
    }

    private static string? GetOption(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}