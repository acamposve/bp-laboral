using System.Text.Json;

using Bplaboral.Domain.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Persists the approved T2-08 score states: calculated canonical, direct reference, and
/// incomplete/missing-detail. No grade derivation or alternate formula is implemented.
/// </summary>
public sealed class ValuationScoreSnapshotStore
{
    private readonly BplaboralDbContext _context;

    public ValuationScoreSnapshotStore(BplaboralDbContext context)
    {
        _context = context;
    }

    public async Task<long> SaveCalculatedAsync(
        ValuationCategory category,
        IReadOnlyDictionary<string, int?> factors,
        int? legacyScore,
        CancellationToken cancellationToken = default)
    {
        ValuationScoreResult result = ValuationScoreService.Calculate(category, factors);
        if (!result.IsValid)
        {
            throw new ArgumentException("Valuation factors are invalid.", nameof(factors));
        }

        var ordered = factors.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        var snapshot = new ValuationScoreSnapshot
        {
            Category = category,
            CanonicalScore = result.Score,
            LegacyScore = legacyScore,
            FactorsJson = JsonSerializer.Serialize(ordered),
            Provenance = "calculated",
            Status = "canonical",
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.ValuationScoreSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
        return snapshot.Id;
    }

    public async Task<long> SaveDirectAsync(
        ValuationCategory category,
        int directScore,
        int? legacyScore,
        CancellationToken cancellationToken = default)
    {
        if (directScore is < 0 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(directScore));
        }

        var snapshot = new ValuationScoreSnapshot
        {
            Category = category,
            DirectScore = directScore,
            LegacyScore = legacyScore,
            Provenance = "direct",
            Status = "reference",
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.ValuationScoreSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
        return snapshot.Id;
    }

    public async Task<long> SaveIncompleteAsync(
        ValuationCategory category,
        string reasonCode,
        int? legacyScore,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);
        var snapshot = new ValuationScoreSnapshot
        {
            Category = category,
            LegacyScore = legacyScore,
            Provenance = "incomplete",
            Status = "incomplete",
            ReasonCode = reasonCode,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.ValuationScoreSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
        return snapshot.Id;
    }
}