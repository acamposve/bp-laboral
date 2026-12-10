using Bplaboral.Domain.Departments;

namespace Bplaboral.Application.Jobs;

/// <summary>Read model for one ordered description entry (T2-07).</summary>
public sealed record JobDescriptionItemView(JobDescriptionSection Section, int Position, string Text);

/// <summary>Read model for the description editor (T2-07).</summary>
public sealed record JobDescriptionView(
    long JobId,
    string JobName,
    DepartmentCategory Category,
    JobDescriptionStatus Status,
    IReadOnlyList<JobDescriptionItemView> Items);

/// <summary>Outcome of a description mutation (T2-07).</summary>
public enum JobDescriptionOutcome
{
    Success = 0,
    JobNotFound = 1,
    InvalidSection = 2,
    InvalidText = 3,
    TooManyItems = 4,
    MissingRequired = 5,
}

/// <summary>Result envelope for description mutations.</summary>
public sealed record JobDescriptionResult(JobDescriptionOutcome Outcome, JobDescriptionView? Description = null);

/// <summary>
/// T2-07: tenant- and category-authorized job-description save/load. Writes are transactional
/// (items replaced atomically) and the draft/complete state is explicit. No HTML is accepted:
/// all text is stored as plain text and encoded on render.
/// </summary>
public interface IJobDescriptionService
{
    Task<JobDescriptionView?> GetAsync(long jobId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the items of one section atomically (T2-07 transactional save).</summary>
    Task<JobDescriptionResult> SaveSectionAsync(
        long jobId,
        JobDescriptionSection section,
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);

    Task<JobDescriptionResult> MarkCompleteAsync(long jobId, CancellationToken cancellationToken = default);

    Task<JobDescriptionResult> MarkDraftAsync(long jobId, CancellationToken cancellationToken = default);
}