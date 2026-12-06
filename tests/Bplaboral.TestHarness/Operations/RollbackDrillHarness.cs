namespace Bplaboral.TestHarness.Operations;

/// <summary>Opaque writer lease used to rehearse single-writer rollback (T0-14).</summary>
public sealed record WriterLease(string Resource, string Writer, long Epoch, DateTimeOffset ExpiresAt);

/// <summary>Test-only lease gate; no production writer or database is involved.</summary>
public static class WriterLeaseGuard
{
    public static bool TryAcquire(WriterLease? active, WriterLease candidate, DateTimeOffset now)
    {
        return active is null || active.ExpiresAt <= now;
    }
}

/// <summary>Manifest entry for synthetic file reconciliation.</summary>
public sealed record FileManifestEntry(string FileId, long Size, string Sha256);

/// <summary>Test-only comparison of expected and restored synthetic file manifests.</summary>
public static class FileManifestReconciler
{
    public static IReadOnlyList<string> Compare(
        IReadOnlyDictionary<string, FileManifestEntry> expected,
        IReadOnlyDictionary<string, FileManifestEntry> actual)
    {
        var issues = new List<string>();
        foreach ((string id, FileManifestEntry expectedEntry) in expected)
        {
            if (!actual.TryGetValue(id, out FileManifestEntry? actualEntry))
            {
                issues.Add($"missing:{id}");
            }
            else if (actualEntry.Size != expectedEntry.Size
                || !string.Equals(actualEntry.Sha256, expectedEntry.Sha256, StringComparison.Ordinal))
            {
                issues.Add($"changed:{id}");
            }
        }

        foreach (string id in actual.Keys.Except(expected.Keys, StringComparer.Ordinal))
        {
            issues.Add($"orphan:{id}");
        }

        return issues.Order(StringComparer.Ordinal).ToArray();
    }
}

/// <summary>Test-only post-switch delta detector for synthetic rows.</summary>
public static class PostSwitchDelta
{
    public static int CountAfter(IEnumerable<DateTimeOffset> timestamps, DateTimeOffset cutover)
    {
        return timestamps.Count(timestamp => timestamp > cutover);
    }
}