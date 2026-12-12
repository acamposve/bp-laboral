namespace Bplaboral.Web.Models;

/// <summary>
/// F5 read contracts for the screens that were still Razor-only: company, users and the four
/// content/shared-catalog sections. Every shape is a projection of an application use case, so the
/// SPA holds no business rule and no derived value is computed on the client (A-004 rule 2).
/// </summary>
public sealed record ApiCompanyProfileView(
    long CompanyId,
    string Name,
    IReadOnlyList<string> Sectors,
    IReadOnlyList<string> ProductServices,
    IReadOnlyList<ApiSalaryScaleSummaryView> Scales);

/// <summary>
/// One company/category salary scale. <c>FromPoints</c>/<c>ToPoints</c> are the score range the
/// scale covers, so the screen can show its span without deriving it.
/// </summary>
public sealed record ApiSalaryScaleSummaryView(
    string Category,
    int BandCount,
    int FromPoints,
    int ToPoints);

/// <summary>
/// A tenant user. The email is the tenant's own account data returned to a principal that holds
/// <c>Users.Read</c>; no password, hash, security stamp or trial secret is ever projected.
/// </summary>
public sealed record ApiUserView(
    long Id,
    string Email,
    string Role,
    string Status,
    bool IsTrial,
    DateTimeOffset? TrialEndsAtUtc);

/// <summary>
/// One shared reference-catalog entry (read-only for customers, A-003). <c>CatalogType</c> is the
/// closed server enum rendered as a name so the client never maps magic numbers.
/// </summary>
public sealed record ApiSharedCatalogItemView(long Id, string CatalogType, string Name);

/// <summary>
/// A stored document's metadata. The stored name and the SHA-256 digest are deliberately not
/// projected: the screen never needs them and they stay server-side evidence.
/// </summary>
public sealed record ApiDocumentView(
    long Id,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAtUtc,
    bool IsActive);

/// <summary>An interest link of the tenant.</summary>
public sealed record ApiInterestLinkView(
    long Id,
    string Title,
    string Url,
    bool IsActive,
    DateTimeOffset UpdatedAt);

/// <summary>A glossary entry of the tenant.</summary>
public sealed record ApiGlossaryEntryView(
    long Id,
    string Term,
    string Definition,
    bool IsActive,
    DateTimeOffset UpdatedAt);