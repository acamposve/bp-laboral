using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Domain.Content;

/// <summary>
/// A link of interest owned by exactly one customer tenant. The URL is validated at creation:
/// only absolute http/https URLs without embedded credentials are accepted.
/// </summary>
public sealed class InterestLink
{
    private InterestLink()
    {
    }

    private InterestLink(
        long tenantId,
        string title,
        string url,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Title = title;
        this.NormalizedTitle = title.ToLowerInvariant();
        this.Url = url;
        this.IsActive = true;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string NormalizedTitle { get; private set; } = string.Empty;

    public string Url { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public const int MaxTitleLength = 200;

    public const int MaxUrlLength = 2048;

    /// <summary>
    /// Validates and normalizes a client-supplied URL. Only absolute http/https URLs are
    /// accepted; userinfo credentials, whitespace control characters and non-http schemes are
    /// rejected so a stored link can never become an injection or exfiltration vector.
    /// </summary>
    public static bool TryNormalizeUrl(string? candidate, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(candidate) || candidate.Length > MaxTitleLength * 10)
        {
            return false;
        }

        string trimmed = candidate.Trim();
        if (trimmed.Any(char.IsControl))
        {
            return false;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? parsed))
        {
            return false;
        }

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.UserInfo))
        {
            return false;
        }

        normalized = parsed.ToString();
        return normalized.Length <= MaxUrlLength;
    }

    public static InterestLink Create(
        Tenant owner,
        string title,
        string url,
        DateTimeOffset? createdAt = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.Kind != TenantKind.Customer)
        {
            throw new InvalidOperationException("Interest links must belong to a customer tenant.");
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > MaxTitleLength)
        {
            throw new ArgumentException("A link title is required and must be at most 200 characters.", nameof(title));
        }

        if (!TryNormalizeUrl(url, out string normalizedUrl))
        {
            throw new ArgumentException("A link URL must be an absolute http/https URL without credentials.", nameof(url));
        }

        DateTimeOffset moment = createdAt ?? DateTimeOffset.UtcNow;
        return new InterestLink(owner.Id, title.Trim(), normalizedUrl, moment);
    }

    public void Update(string title, string url, DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > MaxTitleLength)
        {
            throw new ArgumentException("A link title is required and must be at most 200 characters.", nameof(title));
        }

        if (!TryNormalizeUrl(url, out string normalizedUrl))
        {
            throw new ArgumentException("A link URL must be an absolute http/https URL without credentials.", nameof(url));
        }

        this.Title = title.Trim();
        this.NormalizedTitle = title.Trim().ToLowerInvariant();
        this.Url = normalizedUrl;
        this.UpdatedAt = updatedAt;
    }

    public void Deactivate(DateTimeOffset updatedAt)
    {
        this.IsActive = false;
        this.UpdatedAt = updatedAt;
    }
}