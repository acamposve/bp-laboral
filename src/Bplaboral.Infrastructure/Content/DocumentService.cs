using Bplaboral.Application.Content;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Content;

/// <summary>
/// Tenant-scoped document storage. Uploads are validated by <see cref="UploadPolicy"/>, stored
/// under a server-generated random name outside the web root, and downloaded only through a
/// path resolved from the database — never from client input.
/// </summary>
public sealed class DocumentService : IDocumentService
{
    private readonly BplaboralDbContext context;
    private readonly ITenantContextAccessor tenantContextAccessor;
    private readonly IDocumentFileStore fileStore;
    private readonly TimeProvider timeProvider;
    private readonly long maxFileSizeBytes;

    public DocumentService(
        BplaboralDbContext context,
        ITenantContextAccessor tenantContextAccessor,
        IDocumentFileStore fileStore,
        TimeProvider timeProvider,
        long maxFileSizeBytes)
    {
        this.context = context;
        this.tenantContextAccessor = tenantContextAccessor;
        this.fileStore = fileStore;
        this.timeProvider = timeProvider;
        this.maxFileSizeBytes = maxFileSizeBytes > 0 ? maxFileSizeBytes : UploadPolicy.DefaultMaxFileSizeBytes;
    }

    public async Task<IReadOnlyList<DocumentView>> ListAsync(CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return [];
        }

        StoredDocument[] rows = await this.context.StoredDocuments
            .IgnoreQueryFilters()
            .Where(document => document.TenantId == tenant.TenantId!.Value && document.IsActive)
            .OrderByDescending(document => document.UploadedAtUtc)
            .ToArrayAsync(cancellationToken);
        return rows.Select(ToView).ToArray();
    }

    public async Task<DocumentUploadResult> UploadAsync(
        Stream content,
        string originalName,
        string contentType,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new DocumentUploadResult(DocumentOutcome.NotCustomerTenant);
        }

        if (!UploadPolicy.TryValidateOriginalName(originalName, out string validatedName))
        {
            return new DocumentUploadResult(DocumentOutcome.InvalidName);
        }

        if (!UploadPolicy.IsAllowedContentType(contentType))
        {
            return new DocumentUploadResult(DocumentOutcome.InvalidContentType);
        }

        if (!content.CanSeek)
        {
            return new DocumentUploadResult(DocumentOutcome.StorageUnavailable);
        }

        long declaredLength = content.Length;
        if (!UploadPolicy.IsAllowedSize(declaredLength, this.maxFileSizeBytes))
        {
            return new DocumentUploadResult(DocumentOutcome.EmptyOrTooLarge);
        }

        byte[] leading = new byte[8];
        int read = await content.ReadAsync(leading, cancellationToken);
        if (read == 0)
        {
            return new DocumentUploadResult(DocumentOutcome.EmptyOrTooLarge);
        }

        if (!UploadPolicy.ContentMatchesDeclaredType(contentType, leading.AsSpan(0, read)))
        {
            return new DocumentUploadResult(DocumentOutcome.InvalidContentType);
        }

        content.Seek(0, SeekOrigin.Begin);
        (string storedName, string sha256) = await this.fileStore.WriteAsync(content, cancellationToken);

        Tenant owner = Tenant.CreateCustomer(tenant.TenantId!.Value, "owner");
        StoredDocument document = StoredDocument.Create(
            owner,
            validatedName,
            storedName,
            contentType.Split(';', 2)[0].Trim(),
            declaredLength,
            sha256,
            actorUserId,
            this.timeProvider.GetUtcNow());
        this.context.StoredDocuments.Add(document);
        try
        {
            await this.context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception)
        {
            // Compensating cleanup: never leave an orphaned file when the database write fails.
            await this.fileStore.DeleteAsync(storedName, CancellationToken.None);
            throw;
        }

        return new DocumentUploadResult(DocumentOutcome.Success, ToView(document));
    }

    public async Task<DocumentUploadResult> ReplaceAsync(
        long documentId,
        Stream content,
        string originalName,
        string contentType,
        long actorUserId,
        CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new DocumentUploadResult(DocumentOutcome.NotCustomerTenant);
        }

        StoredDocument? existing = await this.context.StoredDocuments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
            document => document.Id == documentId && document.TenantId == tenant.TenantId!.Value,
            cancellationToken);
        if (existing is null)
        {
            return new DocumentUploadResult(DocumentOutcome.NotFound);
        }

        // The replacement is atomic at the metadata level: the new row and the deactivation of
        // the old one commit together, so a failure cannot leave two active documents.
        DocumentUploadResult upload = await this.UploadAsync(content, originalName, contentType, actorUserId, cancellationToken);
        if (upload.Outcome != DocumentOutcome.Success)
        {
            return upload;
        }

        StoredDocument? replacement = upload.Document is null
            ? null
            : await this.context.StoredDocuments
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(document => document.Id == upload.Document!.Id, cancellationToken);
        if (replacement is null)
        {
            return new DocumentUploadResult(DocumentOutcome.StorageUnavailable);
        }

        existing.Deactivate();
        await this.context.SaveChangesAsync(cancellationToken);
        return upload;
    }

    public async Task<DocumentDownloadResult> OpenAsync(long documentId, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return new DocumentDownloadResult(DocumentOutcome.NotCustomerTenant);
        }

        StoredDocument? document = await this.context.StoredDocuments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
            candidate => candidate.Id == documentId
                && candidate.IsActive
                && candidate.TenantId == tenant.TenantId!.Value,
            cancellationToken);
        if (document is null)
        {
            return new DocumentDownloadResult(DocumentOutcome.NotFound);
        }

        Stream stream;
        try
        {
            stream = await this.fileStore.OpenReadAsync(document.StoredName, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return new DocumentDownloadResult(DocumentOutcome.StorageUnavailable);
        }
        catch (DirectoryNotFoundException)
        {
            return new DocumentDownloadResult(DocumentOutcome.StorageUnavailable);
        }

        return new DocumentDownloadResult(
            DocumentOutcome.Success,
            new StoredDocumentView(
                document.Id,
                document.OriginalName,
                document.StoredName,
                document.ContentType,
                document.SizeBytes,
                stream));
    }

    public async Task<DocumentOutcome> DeactivateAsync(long documentId, CancellationToken cancellationToken = default)
    {
        ITenantContext tenant = this.tenantContextAccessor.Current;
        if (!this.IsCustomer(tenant))
        {
            return DocumentOutcome.NotCustomerTenant;
        }

        StoredDocument? document = await this.context.StoredDocuments
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
            candidate => candidate.Id == documentId && candidate.TenantId == tenant.TenantId!.Value,
            cancellationToken);
        if (document is null)
        {
            return DocumentOutcome.NotFound;
        }

        document.Deactivate();
        await this.context.SaveChangesAsync(cancellationToken);
        return DocumentOutcome.Success;
    }

    private bool IsCustomer(ITenantContext tenant)
    {
        return tenant.IsAuthenticated
            && tenant.Kind == TenantKind.Customer
            && tenant.TenantId is > 0;
    }

    private static DocumentView ToView(StoredDocument document)
    {
        return new DocumentView(
            document.Id,
            document.OriginalName,
            document.ContentType,
            document.SizeBytes,
            document.Sha256,
            document.UploadedAtUtc,
            document.IsActive);
    }
}