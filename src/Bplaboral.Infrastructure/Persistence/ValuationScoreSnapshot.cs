using Bplaboral.Domain.Valuation;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Canonical score snapshot approved by T2-08-PERSISTENCE-001. The legacy value is retained
/// for audit; direct and incomplete valuations never receive an invented factor breakdown.
/// </summary>
public sealed class ValuationScoreSnapshot
{
    public long Id { get; set; }

    public ValuationCategory Category { get; set; }

    public int? CanonicalScore { get; set; }

    public int? DirectScore { get; set; }

    public int? LegacyScore { get; set; }

    public string? FactorsJson { get; set; }

    public string Provenance { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ReasonCode { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}