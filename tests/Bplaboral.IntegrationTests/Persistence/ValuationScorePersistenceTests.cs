using System.Text.Json;

using Bplaboral.Domain.Valuation;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

public sealed class ValuationScorePersistenceTests
{
    [SkippableFact]
    public async Task CalculatedDirectAndIncompleteSnapshots_PreserveApprovedProvenance()
    {
        PostgresTestDatabase.EnsureAvailable();
        await using PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        var store = new ValuationScoreSnapshotStore(context);

        var factors = ValuationFactorCatalog.For(ValuationCategory.Administrative)
            .ToDictionary(factor => factor, _ => (int?)0, StringComparer.Ordinal);
        factors["educacion"] = 10;
        factors["experiencia"] = 5;

        long calculatedId = await store.SaveCalculatedAsync(
            ValuationCategory.Administrative,
            factors,
            legacyScore: 777);
        long directId = await store.SaveDirectAsync(
            ValuationCategory.Workshop,
            directScore: 500,
            legacyScore: 400);
        long incompleteId = await store.SaveIncompleteAsync(
            ValuationCategory.Administrative,
            reasonCode: "missing-detail",
            legacyScore: 123);

        List<ValuationScoreSnapshot> rows = await context.ValuationScoreSnapshots
            .OrderBy(row => row.Id)
            .ToListAsync();

        Assert.Equal(3, rows.Count);

        ValuationScoreSnapshot calculated = rows.Single(row => row.Id == calculatedId);
        Assert.Equal(15, calculated.CanonicalScore);
        Assert.Null(calculated.DirectScore);
        Assert.Equal(777, calculated.LegacyScore);
        Assert.Equal("calculated", calculated.Provenance);
        Assert.Equal("canonical", calculated.Status);
        Assert.NotNull(calculated.FactorsJson);
        using (JsonDocument factorsJson = JsonDocument.Parse(calculated.FactorsJson))
        {
            Assert.Equal(14, factorsJson.RootElement.EnumerateObject().Count());
        }

        ValuationScoreSnapshot direct = rows.Single(row => row.Id == directId);
        Assert.Null(direct.CanonicalScore);
        Assert.Equal(500, direct.DirectScore);
        Assert.Equal(400, direct.LegacyScore);
        Assert.Null(direct.FactorsJson);
        Assert.Equal("direct", direct.Provenance);
        Assert.Equal("reference", direct.Status);

        ValuationScoreSnapshot incomplete = rows.Single(row => row.Id == incompleteId);
        Assert.Null(incomplete.CanonicalScore);
        Assert.Null(incomplete.FactorsJson);
        Assert.Equal("incomplete", incomplete.Provenance);
        Assert.Equal("incomplete", incomplete.Status);
        Assert.Equal("missing-detail", incomplete.ReasonCode);
    }
}