using System.Net;
using System.Net.Http;

using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Content;
using Bplaboral.Application.Users;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.WebTests;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace Bplaboral.WebTests;

/// <summary>
/// Slice 1 MVC screens (T1-14): policy-guarded access, Spanish content, and no mutation
/// surface for principals without the update permission.
/// </summary>
public sealed class Slice1ScreensTests
{
    private const string PrincipalHeader = "X-Test-Principal";

    private readonly WebApplicationFactory<Program> factory;

    public Slice1ScreensTests()
    {
        this.factory = CreateFactory();
    }

    private HttpClient CreateClient(string principal)
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                            TestAuthenticationHandler.SchemeName,
                            _ => { });

                    services.Configure<AuthenticationOptions>(options =>
                    {
                        options.DefaultScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
                    });

                    services.AddSingleton<IGlossaryService, StubGlossaryService>();
                    services.AddSingleton<IInterestLinkService, StubInterestLinkService>();
                    services.AddSingleton<IDocumentService, StubDocumentService>();
                    services.AddSingleton<ISharedCatalogService, StubSharedCatalogService>();
                    services.AddSingleton<IUserAdministrationService, StubUserAdministrationService>();
                    services.AddSingleton<IReferenceCatalogAdminService, StubReferenceCatalogAdminService>();
                });
            });
    }

    private sealed class StubGlossaryService : IGlossaryService
    {
        public Task<IReadOnlyList<GlossaryEntryView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GlossaryEntryView>>([new GlossaryEntryView(1, "Termino de prueba", "Definicion de prueba", true, DateTimeOffset.UtcNow)]);

        public Task<GlossaryResult> CreateAsync(string term, string definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GlossaryResult(GlossaryOutcome.Success, new GlossaryEntryView(1, term, definition, true, DateTimeOffset.UtcNow)));

        public Task<GlossaryResult> UpdateAsync(long entryId, string term, string definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GlossaryResult(GlossaryOutcome.Success, new GlossaryEntryView(entryId, term, definition, true, DateTimeOffset.UtcNow)));

        public Task<GlossaryOutcome> DeactivateAsync(long entryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(GlossaryOutcome.Success);
    }

    private sealed class StubInterestLinkService : IInterestLinkService
    {
        public Task<IReadOnlyList<InterestLinkView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<InterestLinkView>>([new InterestLinkView(1, "Enlace de prueba", "https://ejemplo.com", true, DateTimeOffset.UtcNow)]);

        public Task<InterestLinkResult> CreateAsync(string title, string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InterestLinkResult(InterestLinkOutcome.Success, new InterestLinkView(1, title, url, true, DateTimeOffset.UtcNow)));

        public Task<InterestLinkResult> UpdateAsync(long linkId, string title, string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InterestLinkResult(InterestLinkOutcome.Success, new InterestLinkView(linkId, title, url, true, DateTimeOffset.UtcNow)));

        public Task<InterestLinkOutcome> DeactivateAsync(long linkId, CancellationToken cancellationToken = default) =>
            Task.FromResult(InterestLinkOutcome.Success);
    }

    private sealed class StubDocumentService : IDocumentService
    {
        public Task<IReadOnlyList<DocumentView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DocumentView>>([new DocumentView(1, "documento.pdf", "application/pdf", 1024, "abc123", DateTimeOffset.UtcNow, true)]);

        public Task<DocumentUploadResult> UploadAsync(Stream content, string originalName, string contentType, long actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentUploadResult(DocumentOutcome.Success, new DocumentView(1, "documento.pdf", "application/pdf", 1024, "abc123", DateTimeOffset.UtcNow, true)));

        public Task<DocumentUploadResult> ReplaceAsync(long documentId, Stream content, string originalName, string contentType, long actorUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentUploadResult(DocumentOutcome.Success, new DocumentView(documentId, "documento.pdf", "application/pdf", 1024, "abc123", DateTimeOffset.UtcNow, true)));

        public Task<DocumentDownloadResult> OpenAsync(long documentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentDownloadResult(DocumentOutcome.Success, new StoredDocumentView(1, "documento.pdf", "storedname123", "application/pdf", 3, new MemoryStream([1, 2, 3]))));

        public Task<DocumentOutcome> DeactivateAsync(long documentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(DocumentOutcome.Success);
    }

    private sealed class StubSharedCatalogService : ISharedCatalogService
    {
        public Task<IReadOnlyList<SharedCatalogItemView>> GetAsync(CatalogType? catalogType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SharedCatalogItemView>>([new SharedCatalogItemView(1, CatalogType.Sector, "Sector de prueba")]);
    }

    private sealed class StubUserAdministrationService : IUserAdministrationService
    {
        public Task<IReadOnlyList<UserView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UserView>>([new UserView(1, "usuario@ejemplo.com", UserRole.Customer, UserStatus.Active, false, null)]);

        public Task<UserAdministrationResult> CreateAsync(long actorUserId, string email, UserRole role, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));

        public Task<UserAdministrationResult> UpdateAsync(long actorUserId, long targetUserId, string email, UserRole role, UserStatus status, string? newPassword, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));

        public Task<UserAdministrationResult> DeactivateAsync(long actorUserId, long targetUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));
    }

    private sealed class StubReferenceCatalogAdminService : IReferenceCatalogAdminService
    {
        public Task<IReadOnlyList<ReferenceCatalogItemView>> ListAsync(long referenceTenantId, CatalogType? catalogType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReferenceCatalogItemView>>([new ReferenceCatalogItemView(1, 83, CatalogType.Sector, "Sector de referencia", true, true)]);

        public Task<ReferenceCatalogResult> CreateAsync(long referenceTenantId, CatalogType catalogType, string name, bool isShared, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReferenceCatalogResult(ReferenceCatalogOutcome.Success));

        public Task<ReferenceCatalogResult> RenameAsync(long itemId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReferenceCatalogResult(ReferenceCatalogOutcome.Success));

        public Task<ReferenceCatalogResult> DeactivateAsync(long itemId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReferenceCatalogResult(ReferenceCatalogOutcome.Success));

        public Task<ReferenceCatalogResult> ActivateAsync(long itemId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReferenceCatalogResult(ReferenceCatalogOutcome.Success));
    }

    private static async Task<string> ReadBodyAsync(HttpResponseMessage response)
    {
        byte[] bytes = await response.Content.ReadAsByteArrayAsync();
        return System.Text.Encoding.UTF8.GetString(bytes);
    }

    [Fact]
    public async Task GlossaryScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/catalogos/glosario");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LinksScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/catalogos/enlaces");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DocumentsScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/catalogos/documentos");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UsersScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/administracion/usuarios");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReferenceDataScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/admin/referencia");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProfileScreen_RequiresAuthentication()
    {
        HttpClient client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        HttpResponseMessage response = await client.GetAsync("/cuenta/perfil");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GlossaryScreen_ForCustomerWithReadPermission_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/glosario");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Glosario", html);
        Assert.Contains("lang=\"es\"", html);
    }

    [Fact]
    public async Task LinksScreen_ForCustomerWithReadPermission_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/enlaces");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Enlaces de interés", html);
    }

    [Fact]
    public async Task DocumentsScreen_ForCustomerWithReadPermission_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/documentos");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Documentos", html);
    }

    [Fact]
    public async Task SharedCatalogsScreen_ForCustomerWithReadPermission_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/compartidos");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Catálogos compartidos", html);
    }

    [Fact]
    public async Task UsersScreen_ForCustomerWithReadPermission_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/administracion/usuarios");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Usuarios", html);
    }

    [Fact]
    public async Task ReferenceDataScreen_ForReferenceAdmin_RendersSpanishContent()
    {
        HttpClient client = this.CreateClient("reference-admin");
        HttpResponseMessage response = await client.GetAsync("/admin/referencia");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Datos de referencia", html);
    }

    [Fact]
    public async Task ProfileScreen_ForCustomer_RendersClaims()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/cuenta/perfil");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await ReadBodyAsync(response);
        Assert.Contains("Mi perfil", html);
    }

    [Fact]
    public async Task ReferenceDataScreen_ForCustomerWithoutPermission_IsForbidden()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/admin/referencia");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GlossaryScreen_ForReferenceUserWithoutPermission_IsForbidden()
    {
        HttpClient client = this.CreateClient("reference-user");
        HttpResponseMessage response = await client.GetAsync("/catalogos/glosario");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GlossaryScreen_HidesCreateFormWithoutUpdatePermission()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/glosario");
        string html = await ReadBodyAsync(response);
        Assert.DoesNotContain("Agregar término", html);
    }

    [Fact]
    public async Task DocumentsScreen_HidesUploadFormWithoutUpdatePermission()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/catalogos/documentos");
        string html = await ReadBodyAsync(response);
        Assert.DoesNotContain("Subir documento", html);
    }

    [Fact]
    public async Task Layout_HasSkipLinkAndSpanishLanguage()
    {
        HttpClient client = this.CreateClient("customer-a");
        HttpResponseMessage response = await client.GetAsync("/cuenta/perfil");
        string html = await ReadBodyAsync(response);
        Assert.Contains("Saltar al contenido principal", html);
        Assert.Contains("lang=\"es\"", html);
    }
}