using System.Text.Json;

using Bplaboral.Application.Benefits;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Benefits;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.TestHarness.GoldenMaster;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T4-08: the synthetic benefit golden-master cases persisted in PostgreSQL and read back through
/// the production benefit service. The fixture is the same one used by the domain campaign, so the
/// stored numeric(18,2) values and the derived total/difference must reproduce it exactly. No real
/// company, worker or production data is involved.
/// </summary>
public sealed class BenefitGoldenMasterPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Persisted_benefits_match_the_synthetic_golden_master()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        using JsonDocument fixture = ReadFixture();
        JsonElement cases = fixture.RootElement.GetProperty("cases");

        long tenantId;
        long periodId;
        await using (BplaboralDbContext seed = database.CreateContext())
        {
            seed.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético T4-08"));
            Period period = Period.Create(
                10,
                PeriodKind.Benefit,
                "2026-BEN",
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 12, 31),
                Now);
            seed.Periods.Add(period);
            await seed.SaveChangesAsync();
            tenantId = period.TenantId;
            periodId = period.Id;

            foreach (JsonProperty property in cases.EnumerateObject())
            {
                JsonElement input = property.Value.GetProperty("input");
                seed.Benefits.Add(BenefitItem.Create(
                    tenantId,
                    periodId,
                    input.GetProperty("name").GetString()!,
                    input.GetProperty("amount").GetDecimal(),
                    input.GetProperty("headcount").GetInt32(),
                    (BenefitFrequency)input.GetProperty("frequency").GetInt32(),
                    (BenefitKind)input.GetProperty("kind").GetInt32(),
                    input.GetProperty("budget").GetDecimal(),
                    Now));
            }

            await seed.SaveChangesAsync();
        }

        await using BplaboralDbContext context = database.CreateContext();
        var service = new BenefitService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedCurrentUserAccessor(7),
            new FixedTimeProvider(Now));
        IReadOnlyList<BenefitView> rows = await service.ListAsync(periodId);

        Assert.Equal(cases.EnumerateObject().Count(), rows.Count);
        var actual = new Dictionary<string, object?>(StringComparer.Ordinal);
        var expected = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in cases.EnumerateObject())
        {
            JsonElement input = property.Value.GetProperty("input");
            JsonElement expectedCase = property.Value.GetProperty("expected");
            string name = input.GetProperty("name").GetString()!;

            BenefitView row = rows.Single(candidate => candidate.Name == name);
            actual[property.Name] = new
            {
                amount = row.Amount,
                headcount = row.Headcount,
                budget = row.Budget,
                total = row.Total,
                difference = row.Difference,
                frequency = row.Frequency.ToString(),
                kind = row.Kind.ToString(),
            };
            expected[property.Name] = new
            {
                amount = input.GetProperty("amount").GetDecimal(),
                headcount = input.GetProperty("headcount").GetInt32(),
                budget = input.GetProperty("budget").GetDecimal(),
                total = expectedCase.GetProperty("total").GetDecimal(),
                difference = expectedCase.GetProperty("difference").GetDecimal(),
                frequency = expectedCase.GetProperty("frequency").GetString(),
                kind = expectedCase.GetProperty("kind").GetString(),
            };
        }

        string expectedJson = JsonSerializer.Serialize(expected);
        string actualJson = JsonSerializer.Serialize(actual);
        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expectedJson, actualJson);
        Assert.True(
            differences.Count == 0,
            string.Join(
                Environment.NewLine,
                differences.Select(difference =>
                    $"{difference.Path}: expected {difference.Expected}, actual {difference.Actual}")));
    }

    private static JsonDocument ReadFixture()
    {
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "TestData",
                "GoldenMaster",
                "t4-08-benefits.json")));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedCurrentUserAccessor(long userId)
        : Bplaboral.Application.Departments.ICurrentUserAccessor
    {
        public long? UserId { get; } = userId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}