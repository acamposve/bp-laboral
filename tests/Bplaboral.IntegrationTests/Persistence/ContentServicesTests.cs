using Bplaboral.Application.Content;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Content;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Content;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T1-13 PostgreSQL tests: glossary, links and document storage with strict tenant isolation.
/// Synthetic data only; each test creates an ephemeral database and a temporary storage root
/// that is deleted afterwards.
/// </summary>
public sealed class ContentServicesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Glossary_is_tenant_scoped_and_rejects_duplicates()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var tenantA = CreateGlossaryService(context, 10);
        var tenantB = CreateGlossaryService(context, 11);

        Assert.Equal(GlossaryOutcome.Success, (await tenantA.CreateAsync("Plazo fijo", "Definición A")).Outcome);
        Assert.Equal(GlossaryOutcome.Duplicate, (await tenantA.CreateAsync("  plazo fijo ", "Otra")).Outcome);
        Assert.Equal(GlossaryOutcome.InvalidTerm, (await tenantA.CreateAsync(" ", "Definición")).Outcome);
        Assert.Equal(GlossaryOutcome.InvalidDefinition, (await tenantA.CreateAsync("Válido", new string('a', 4001))).Outcome);

        // Tenant B cannot see or mutate tenant A's entry.
        Assert.Empty(await tenantB.ListAsync());
        GlossaryEntryView entry = (await tenantA.ListAsync()).Single();
        Assert.Equal(GlossaryOutcome.NotFound, (await tenantB.UpdateAsync(entry.Id, "Robado", "Robado")).Outcome);
        Assert.Equal(GlossaryOutcome.NotFound, await tenantB.DeactivateAsync(entry.Id));
        Assert.Equal(GlossaryOutcome.Success, (await tenantA.UpdateAsync(entry.Id, "Plazo renovado", "Nueva definición")).Outcome);
        Assert.Equal(GlossaryOutcome.Success, await tenantA.DeactivateAsync(entry.Id));
        Assert.Empty(await tenantA.ListAsync());
    }

    [SkippableFact]
    public async Task Interest_links_validate_urls_and_isolate_tenants()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await SeedAsync(context);
        var tenantA = CreateLinkService(context, 10);
        var tenantB = CreateLinkService(context, 11);

        Assert.Equal(InterestLinkOutcome.InvalidUrl, (await tenantA.CreateAsync("Título", "javascript:alert(1)")).Outcome);
        Assert.Equal(InterestLinkOutcome.InvalidUrl, (await tenantA.CreateAsync("Título", "https://user:pass@example.com")).Outcome);
        Assert.Equal(InterestLinkOutcome.Success, (await tenantA.CreateAsync("Portal interno", "https://portal.example.com")).Outcome);
        Assert.Equal(InterestLinkOutcome.Duplicate, (await tenantA.CreateAsync("portal interno", "https://otro.example.com")).Outcome);

        Assert.Single(await tenantA.ListAsync());
        Assert.Empty(await tenantB.ListAsync());
        InterestLinkView link = (await tenantA.ListAsync()).Single();
        Assert.Equal(InterestLinkOutcome.NotFound, await tenantB.DeactivateAsync(link.Id));
    }

    [SkippableFact]
    public async Task Documents_roundtrip_with_random_names_and_tenant_isolation()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        string storageRoot = CreateTempRoot();
        try
        {
            await using BplaboralDbContext context = database.CreateContext();
            await SeedAsync(context);
            var tenantA = CreateDocumentService(context, 10, storageRoot);
            var tenantB = CreateDocumentService(context, 11, storageRoot);

            byte[] payload = "%PDF-1.7 contenido sintetico"u8.ToArray();
            using var upload = new MemoryStream(payload);
            DocumentUploadResult uploaded = await tenantA.UploadAsync(
                upload, "informe.pdf", "application/pdf", actorUserId: 7);
            Assert.Equal(DocumentOutcome.Success, uploaded.Outcome);
            Assert.Equal(payload.Length, uploaded.Document!.SizeBytes);
            Assert.Equal(64, uploaded.Document.Sha256.Length);

            // The stored name is random hex, never the client name.
            await using BplaboralDbContext raw = database.CreateContext();
            StoredDocument stored = await raw.StoredDocuments.IgnoreQueryFilters().SingleAsync();
            Assert.NotEqual("informe.pdf", stored.StoredName);
            Assert.Matches("^[0-9a-f]{64}$", stored.StoredName);

            // Cross-tenant download and delete are not found.
            Assert.Equal(DocumentOutcome.NotFound, (await tenantB.OpenAsync(stored.Id)).Outcome);
            Assert.Equal(DocumentOutcome.NotFound, await tenantB.DeactivateAsync(stored.Id));

            // Owner downloads the exact bytes back.
            DocumentDownloadResult download = await tenantA.OpenAsync(stored.Id);
            Assert.Equal(DocumentOutcome.Success, download.Outcome);
            using var reader = new BinaryReader(download.Document!.Content);
            byte[] roundtrip = reader.ReadBytes((int)download.Document.SizeBytes);
            Assert.Equal(payload, roundtrip);
            await download.Document.Content.DisposeAsync();

            // Deactivation hides the document from list and download.
            Assert.Equal(DocumentOutcome.Success, await tenantA.DeactivateAsync(stored.Id));
            Assert.Empty(await tenantA.ListAsync());
            Assert.Equal(DocumentOutcome.NotFound, (await tenantA.OpenAsync(stored.Id)).Outcome);
        }
        finally
        {
            Directory.Delete(storageRoot, recursive: true);
        }
    }

    [SkippableFact]
    public async Task Document_upload_rejects_policy_violations()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        string storageRoot = CreateTempRoot();
        try
        {
            await using BplaboralDbContext context = database.CreateContext();
            await SeedAsync(context);
            var service = CreateDocumentService(context, 10, storageRoot);

            Assert.Equal(DocumentOutcome.InvalidName, (await service.UploadAsync(
                new MemoryStream("hola"u8.ToArray()), "../escape.pdf", "text/plain", 1)).Outcome);
            Assert.Equal(DocumentOutcome.InvalidContentType, (await service.UploadAsync(
                new MemoryStream("hola"u8.ToArray()), "ok.txt", "application/x-msdownload", 1)).Outcome);
            Assert.Equal(DocumentOutcome.EmptyOrTooLarge, (await service.UploadAsync(
                new MemoryStream([]), "vacio.txt", "text/plain", 1)).Outcome);
            Assert.Equal(DocumentOutcome.InvalidContentType, (await service.UploadAsync(
                new MemoryStream("<html>"u8.ToArray()), "falso.pdf", "application/pdf", 1)).Outcome);
            Assert.Empty(await service.ListAsync());
        }
        finally
        {
            Directory.Delete(storageRoot, recursive: true);
        }
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    private static GlossaryService CreateGlossaryService(BplaboralDbContext context, long tenantId)
    {
        return new GlossaryService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedTimeProvider(Now));
    }

    private static InterestLinkService CreateLinkService(BplaboralDbContext context, long tenantId)
    {
        return new InterestLinkService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FixedTimeProvider(Now));
    }

    private static DocumentService CreateDocumentService(BplaboralDbContext context, long tenantId, string storageRoot)
    {
        return new DocumentService(
            context,
            new FixedTenantContextAccessor(new TenantContext(true, false, tenantId, TenantKind.Customer)),
            new FileSystemDocumentStore(storageRoot),
            new FixedTimeProvider(Now),
            UploadPolicy.DefaultMaxFileSizeBytes);
    }

    private static async Task SeedAsync(BplaboralDbContext context)
    {
        context.Tenants.AddRange(
            Tenant.CreateCustomer(10, "Cliente A sintético"),
            Tenant.CreateCustomer(11, "Cliente B sintético"));
        await context.SaveChangesAsync();
    }

    private static string CreateTempRoot()
    {
        string path = Path.Combine(Path.GetTempPath(), "bplaboral-t113-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class FixedTenantContextAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}