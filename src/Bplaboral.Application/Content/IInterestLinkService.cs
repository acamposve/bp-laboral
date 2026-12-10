namespace Bplaboral.Application.Content;

public sealed record InterestLinkView(
    long Id,
    string Title,
    string Url,
    bool IsActive,
    DateTimeOffset UpdatedAt);

public enum InterestLinkOutcome
{
    Success = 0,
    NotCustomerTenant = 1,
    InvalidTitle = 2,
    InvalidUrl = 3,
    Duplicate = 4,
    NotFound = 5,
}

public sealed record InterestLinkResult(
    InterestLinkOutcome Outcome,
    InterestLinkView? Link = null);

public interface IInterestLinkService
{
    Task<IReadOnlyList<InterestLinkView>> ListAsync(CancellationToken cancellationToken = default);

    Task<InterestLinkResult> CreateAsync(string title, string url, CancellationToken cancellationToken = default);

    Task<InterestLinkResult> UpdateAsync(long linkId, string title, string url, CancellationToken cancellationToken = default);

    Task<InterestLinkOutcome> DeactivateAsync(long linkId, CancellationToken cancellationToken = default);
}