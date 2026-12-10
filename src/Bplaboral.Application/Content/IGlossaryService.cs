namespace Bplaboral.Application.Content;

public sealed record GlossaryEntryView(
    long Id,
    string Term,
    string Definition,
    bool IsActive,
    DateTimeOffset UpdatedAt);

public enum GlossaryOutcome
{
    Success = 0,
    NotCustomerTenant = 1,
    InvalidTerm = 2,
    InvalidDefinition = 3,
    Duplicate = 4,
    NotFound = 5,
}

public sealed record GlossaryResult(
    GlossaryOutcome Outcome,
    GlossaryEntryView? Entry = null);

public interface IGlossaryService
{
    Task<IReadOnlyList<GlossaryEntryView>> ListAsync(CancellationToken cancellationToken = default);

    Task<GlossaryResult> CreateAsync(string term, string definition, CancellationToken cancellationToken = default);

    Task<GlossaryResult> UpdateAsync(long entryId, string term, string definition, CancellationToken cancellationToken = default);

    Task<GlossaryOutcome> DeactivateAsync(long entryId, CancellationToken cancellationToken = default);
}