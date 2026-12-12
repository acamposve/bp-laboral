using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Bplaboral.Application.Content;
using Bplaboral.Application.Users;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F6 positive cases for the catalog and user commands, exercised through the real HTTP pipeline
/// with stub use cases. They pin the decision that a catalog deactivation answers <c>204</c> with
/// no body — the link and glossary read models are active-only, so a deactivated row is not a
/// member of the collection the matching <c>GET</c> returns. That is exactly the case an
/// end-to-end run caught when the controller tried to echo the row: the row was already gone from
/// the list and the answer was a spurious 404 after a successful write.
/// </summary>
public sealed class ApiV1CatalogCommandTests
{
    [Theory]
    [InlineData("/api/v1/catalogs/links/1/deactivate")]
    [InlineData("/api/v1/catalogs/glossary/1/deactivate")]
    public async Task Deactivating_a_catalog_row_answers_no_content(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Deactivating_a_missing_catalog_row_answers_a_sanitized_not_found()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(missing: true);
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/catalogs/links/99/deactivate");
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("link_notfound", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Creating_a_link_answers_with_the_stored_row()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/catalogs/links")
        {
            Content = JsonContent.Create(new { title = "Enlace sintético", url = "https://example.invalid/f6" }),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Enlace sintético", body, StringComparison.Ordinal);
        Assert.Contains("https://example.invalid/f6", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Deactivating_a_user_answers_with_the_deactivated_row()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users/2/deactivate");
        request.Headers.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();

        // The user list keeps inactive users, so this command can — and does — answer with the row.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Inactive", body, StringComparison.Ordinal);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }

    /// <summary>
    /// Registers stub use cases so the actions run end to end without PostgreSQL; the web tests
    /// deliberately run without a database, so the fail-closed 503 paths stay covered elsewhere.
    /// </summary>
    private static WebApplicationFactory<Program> CreateFactory(bool missing = false)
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

                    services.AddSingleton<IInterestLinkService>(new StubInterestLinkService(missing));
                    services.AddSingleton<IGlossaryService>(new StubGlossaryService(missing));
                    services.AddSingleton<IUserAdministrationService>(new StubUserAdministrationService());
                    services.AddSingleton<IDocumentService>(new StubDocumentService());
                });
            });
    }

    private sealed class StubInterestLinkService(bool missing) : IInterestLinkService
    {
        public Task<IReadOnlyList<InterestLinkView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<InterestLinkView>>([]);

        public Task<InterestLinkResult> CreateAsync(string title, string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InterestLinkResult(
                InterestLinkOutcome.Success,
                new InterestLinkView(1, title, url, true, DateTimeOffset.UnixEpoch)));

        public Task<InterestLinkResult> UpdateAsync(long linkId, string title, string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new InterestLinkResult(
                InterestLinkOutcome.Success,
                new InterestLinkView(linkId, title, url, true, DateTimeOffset.UnixEpoch)));

        public Task<InterestLinkOutcome> DeactivateAsync(long linkId, CancellationToken cancellationToken = default) =>
            Task.FromResult(missing ? InterestLinkOutcome.NotFound : InterestLinkOutcome.Success);
    }

    private sealed class StubGlossaryService(bool missing) : IGlossaryService
    {
        public Task<IReadOnlyList<GlossaryEntryView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GlossaryEntryView>>([]);

        public Task<GlossaryResult> CreateAsync(string term, string definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GlossaryResult(
                GlossaryOutcome.Success,
                new GlossaryEntryView(1, term, definition, true, DateTimeOffset.UnixEpoch)));

        public Task<GlossaryResult> UpdateAsync(long entryId, string term, string definition, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GlossaryResult(
                GlossaryOutcome.Success,
                new GlossaryEntryView(entryId, term, definition, true, DateTimeOffset.UnixEpoch)));

        public Task<GlossaryOutcome> DeactivateAsync(long entryId, CancellationToken cancellationToken = default) =>
            Task.FromResult(missing ? GlossaryOutcome.NotFound : GlossaryOutcome.Success);
    }

    // ---------------------------------------------------------------- documents

    [Fact]
    public async Task Uploading_a_document_answers_with_the_stored_metadata()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        using var form = new MultipartFormDataContent();
        var part = new ByteArrayContent("%PDF-1.4 synthetic"u8.ToArray());
        part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        form.Add(part, "file", "documento-sintetico.pdf");

        HttpResponseMessage response = await client.PostAsync("/api/v1/catalogs/documents", form);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("documento-sintetico.pdf", body, StringComparison.Ordinal);
        Assert.Contains("application/pdf", body, StringComparison.Ordinal);
        // The stored name and the digest never leave the server.
        Assert.DoesNotContain("sha256", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Uploading_without_a_file_answers_a_sanitized_bad_request()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager-numeric");
        string csrf = await GetCsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("synthetic"), "nota");

        HttpResponseMessage response = await client.PostAsync("/api/v1/catalogs/documents", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("document_emptyortoolarge", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Downloading_a_document_streams_it_with_the_recorded_type()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");

        HttpResponseMessage response = await client.GetAsync("/api/v1/catalogs/documents/7/content");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Deactivating_a_document_answers_no_content()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);

        HttpResponseMessage response = await client.PostAsync("/api/v1/catalogs/documents/7/deactivate", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>
    /// A stub document service: the real store needs an absolute root outside the web root, and
    /// the policy/stream behaviour it enforces is covered by the PostgreSQL integration tests.
    /// </summary>
    private sealed class StubDocumentService : IDocumentService
    {
        public Task<IReadOnlyList<DocumentView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DocumentView>>([]);

        public Task<DocumentUploadResult> UploadAsync(
            Stream content,
            string originalName,
            string contentType,
            long actorUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentUploadResult(
                DocumentOutcome.Success,
                new DocumentView(7, originalName, contentType, 18, "synthetic-digest", DateTimeOffset.UnixEpoch, true)));

        public Task<DocumentUploadResult> ReplaceAsync(
            long documentId,
            Stream content,
            string originalName,
            string contentType,
            long actorUserId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentUploadResult(
                DocumentOutcome.Success,
                new DocumentView(documentId, originalName, contentType, 18, "synthetic-digest", DateTimeOffset.UnixEpoch, true)));

        public Task<DocumentDownloadResult> OpenAsync(long documentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DocumentDownloadResult(
                DocumentOutcome.Success,
                new StoredDocumentView(
                    documentId,
                    "documento-sintetico.pdf",
                    "stored-synthetic-name",
                    "application/pdf",
                    18,
                    new MemoryStream("%PDF-1.4 synthetic"u8.ToArray()))));

        public Task<DocumentOutcome> DeactivateAsync(long documentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(DocumentOutcome.Success);
    }

    private sealed class StubUserAdministrationService : IUserAdministrationService
    {
        public Task<IReadOnlyList<UserView>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UserView>>(
                [new UserView(2, "synthetic@example.invalid", Domain.Identity.UserRole.Customer, Domain.Identity.UserStatus.Inactive, false, null)]);

        public Task<UserAdministrationResult> CreateAsync(long actorUserId, string email, Domain.Identity.UserRole role, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));

        public Task<UserAdministrationResult> UpdateAsync(long actorUserId, long targetUserId, string email, Domain.Identity.UserRole role, Domain.Identity.UserStatus status, string? newPassword, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));

        public Task<UserAdministrationResult> DeactivateAsync(long actorUserId, long targetUserId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserAdministrationResult(UserAdministrationOutcome.Success));
    }
}