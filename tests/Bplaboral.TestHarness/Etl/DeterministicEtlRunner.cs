using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Bplaboral.TestHarness.Etl;

/// <summary>A synthetic staging row. Replace with the real import model in T0-08.</summary>
public sealed record EtlRow(string? Key, string? Value, decimal Amount, DateTimeOffset Timestamp);

/// <summary>Deterministic result of one ETL rerun.</summary>
public sealed record EtlRunResult(
    int Accepted,
    int Quarantined,
    string Checksum,
    IReadOnlyList<string> QuarantineReasons);

/// <summary>Result of executing the same source twice, including a reversed input order.</summary>
public sealed record EtlReplayResult(bool Deterministic, EtlRunResult First, EtlRunResult Second);

/// <summary>
/// Minimal deterministic ETL rerun harness for T0-07. It sorts by key before hashing,
/// quarantines zero dates, null/blank keys and duplicate keys, and never depends on
/// wall-clock time or input ordering.
/// </summary>
public static class DeterministicEtlRunner
{
    public static EtlReplayResult Replay(IEnumerable<EtlRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        EtlRow[] materialized = rows.ToArray();
        EtlRunResult first = Run(materialized);
        EtlRunResult second = Run(materialized.Reverse());
        bool deterministic = first.Accepted == second.Accepted
            && first.Quarantined == second.Quarantined
            && string.Equals(first.Checksum, second.Checksum, StringComparison.Ordinal);

        return new EtlReplayResult(deterministic, first, second);
    }

    public static EtlRunResult Run(IEnumerable<EtlRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var accepted = new List<EtlRow>();
        var reasons = new List<string>();
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (EtlRow row in rows.OrderBy(row => row.Key, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(row.Key))
            {
                reasons.Add("missing_key");
                continue;
            }

            if (row.Timestamp == DateTimeOffset.MinValue)
            {
                reasons.Add($"zero_date:{row.Key}");
                continue;
            }

            if (!seenKeys.Add(row.Key))
            {
                reasons.Add($"duplicate_key:{row.Key}");
                continue;
            }

            accepted.Add(row);
        }

        string canonical = string.Join(
            "\n",
            accepted.Select(row => string.Join(
                "|",
                row.Key,
                row.Value ?? string.Empty,
                row.Amount.ToString("0.00################", CultureInfo.InvariantCulture),
                row.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture))));

        string checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        return new EtlRunResult(
            accepted.Count,
            reasons.Count,
            checksum,
            reasons.Order(StringComparer.Ordinal).ToArray());
    }
}