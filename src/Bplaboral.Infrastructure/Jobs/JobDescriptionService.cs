using Bplaboral.Application.Jobs;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Departments;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Jobs;

/// <summary>
/// T2-07: tenant-scoped job-description service. Every query carries an explicit
/// <c>TenantId ==</c> predicate; the description's category mirrors the job's category;
/// section saves replace the section's items inside one transaction; marking complete
/// enforces the category's required sections.
/// </summary>
public sealed class JobDescriptionService(
    BplaboralDbContext context,
    ITenantContextAccessor tenantContextAccessor,
    TimeProvider timeProvider) : IJobDescriptionService
{
    public async Task<JobDescriptionView?> GetAsync(long jobId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        (JobDescription? description, string jobName) = await LoadAsync(tenantId, jobId, cancellationToken);
        return description is null ? null : ToView(description, jobName);
    }

    public async Task<JobDescriptionResult> SaveSectionAsync(
        long jobId,
        JobDescriptionSection section,
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        if (!Enum.IsDefined(section))
        {
            return new JobDescriptionResult(JobDescriptionOutcome.InvalidSection);
        }

        (JobDescription? description, string jobName) = await LoadAsync(tenantId, jobId, cancellationToken);
        if (description is null)
        {
            return new JobDescriptionResult(JobDescriptionOutcome.JobNotFound);
        }

        if (!JobDescription.RelevantSections(description.Category).Contains(section))
        {
            return new JobDescriptionResult(JobDescriptionOutcome.InvalidSection);
        }

        List<string> cleaned = [.. texts.Select(text => text?.Trim() ?? string.Empty).Where(text => text.Length > 0)];
        int maxItems = JobDescription.MaxItems(section);
        if (cleaned.Count > maxItems)
        {
            return new JobDescriptionResult(JobDescriptionOutcome.TooManyItems);
        }

        if (cleaned.Any(text => text.Length > JobDescriptionItem.MaxTextLength))
        {
            return new JobDescriptionResult(JobDescriptionOutcome.InvalidText);
        }

        // T2-07: transactional save — replace the section's items atomically.
        List<JobDescriptionItem> existing = await context.JobDescriptionItems
            .IgnoreQueryFilters()
            .Where(item => item.TenantId == tenantId
                && item.DescriptionId == description.Id
                && item.Section == section)
            .OrderBy(item => item.Position)
            .ToListAsync(cancellationToken);
        context.JobDescriptionItems.RemoveRange(existing);
        for (int index = 0; index < cleaned.Count; index++)
        {
            description.AddItem(JobDescriptionItem.Create(tenantId, description.Id, section, index, cleaned[index]));
        }

        description.NoteSaved(timeProvider.GetUtcNow());
        await context.SaveChangesAsync(cancellationToken);
        return new JobDescriptionResult(JobDescriptionOutcome.Success, ToView(description, jobName));
    }

    public async Task<JobDescriptionResult> MarkCompleteAsync(long jobId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        (JobDescription? description, string jobName) = await LoadAsync(tenantId, jobId, cancellationToken);
        if (description is null)
        {
            return new JobDescriptionResult(JobDescriptionOutcome.JobNotFound);
        }

        // T2-07: required fields per category are enforced server-side on completion.
        var filled = description.Items.Select(item => item.Section).ToHashSet();
        if (JobDescription.RequiredSections(description.Category).Any(section => !filled.Contains(section)))
        {
            return new JobDescriptionResult(JobDescriptionOutcome.MissingRequired);
        }

        description.MarkComplete();
        await context.SaveChangesAsync(cancellationToken);
        return new JobDescriptionResult(JobDescriptionOutcome.Success, ToView(description, jobName));
    }

    public async Task<JobDescriptionResult> MarkDraftAsync(long jobId, CancellationToken cancellationToken = default)
    {
        long tenantId = tenantContextAccessor.Current.TenantId!.Value;
        (JobDescription? description, string jobName) = await LoadAsync(tenantId, jobId, cancellationToken);
        if (description is null)
        {
            return new JobDescriptionResult(JobDescriptionOutcome.JobNotFound);
        }

        description.MarkDraft();
        await context.SaveChangesAsync(cancellationToken);
        return new JobDescriptionResult(JobDescriptionOutcome.Success, ToView(description, jobName));
    }

    private async Task<(JobDescription? Description, string JobName)> LoadAsync(long tenantId, long jobId, CancellationToken cancellationToken)
    {
        JobDescription? description = await context.JobDescriptions
            .IgnoreQueryFilters()
            .Include(description => description.Items)
            .SingleOrDefaultAsync(candidate => candidate.JobRoleId == jobId && candidate.TenantId == tenantId, cancellationToken);
        if (description is not null)
        {
            string? existingName = await context.JobRoles
                .IgnoreQueryFilters()
                .Where(job => job.Id == jobId && job.TenantId == tenantId)
                .Select(job => job.Name)
                .FirstOrDefaultAsync(cancellationToken);
            return (description, existingName ?? string.Empty);
        }

        // No description yet: verify the job exists in this tenant, then create one lazily.
        JobRole? job = await context.JobRoles
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == jobId && candidate.TenantId == tenantId, cancellationToken);
        if (job is null)
        {
            return (null, string.Empty);
        }

        JobDescription created = JobDescription.Create(tenantId, jobId, job.Category, timeProvider.GetUtcNow());
        context.JobDescriptions.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        return (created, job.Name);
    }

    private static JobDescriptionView ToView(JobDescription description, string jobName) =>
        new(
            description.JobRoleId,
            jobName,
            description.Category,
            description.Status,
            [.. description.Items
                .OrderBy(item => item.Section)
                .ThenBy(item => item.Position)
                .Select(item => new JobDescriptionItemView(item.Section, item.Position, item.Text))]);
}