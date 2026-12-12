using System.Net;
using System.Text.Json;

using Bplaboral.Application.Benefits;
using Bplaboral.Application.Etl;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Etl;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// F7 staged imports as <c>/api/v1</c> multipart commands. The suite pins the four controls every
/// upload inherits — default-deny (401), the platform-admin policy (403), mandatory
/// <c>X-CSRF-TOKEN</c>, the A-003/D-06 fail-closed refusal of reference tenants — plus the report
/// contract and the missing-file rejection. Stub pipelines keep the run database-free; the real
/// staging/quarantine behaviour is covered by the PostgreSQL integration tests.
/// </summary>
public sealed class ApiV1ImportEndpointTests
{
    private static readonly Guid BatchId = Guid.Parse("8b1d3f52-4c7a-4a1e-9f60-2d5c8e7b1a34");

    public static TheoryData<string> ImportCommands => new()
    {
        { "/api/v1/imports/slice2" },
        { "/api/v1/imports/benefits" },
    };

    public static TheoryData<string> ReportReads => new()
    {
        { $"/api/v1/imports/slice2/{BatchId}" },
        { $"/api/v1/imports/benefits/{BatchId}" },
    };

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_require_a_session(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using var form = CsvForm();

        HttpResponseMessage response = await client.PostAsync(path, form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_are_default_denied_without_the_platform_policy(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-manager");
        string csrf = await GetCsrfTokenAsync(client);
        using var form = CsvForm();

        HttpResponseMessage response = await SendAsync(client, path, form, csrf);

        // A customer tenant administrator holds every customer policy but never PlatformManage.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_are_read_only_fail_closed_for_reference_tenants(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");
        string csrf = await GetCsrfTokenAsync(client);
        using var form = CsvForm();

        HttpResponseMessage response = await SendAsync(client, path, form, csrf);

        // The write guard runs before model binding, so even a platform administrator whose active
        // tenant is 83 cannot push staged rows into reference data.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("reference_tenant_read_only", problem.RootElement.GetProperty("code").GetString());
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_require_the_antiforgery_token(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        using var form = CsvForm();

        HttpResponseMessage response = await client.PostAsync(path, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_answer_with_the_report_the_pipeline_produced(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        string csrf = await GetCsrfTokenAsync(client);
        using var form = CsvForm();

        HttpResponseMessage response = await SendAsync(client, path, form, csrf);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"batchId\"", body, StringComparison.Ordinal);
        Assert.Contains("\"wasIdempotentReplay\":false", body, StringComparison.Ordinal);
        Assert.Contains("\"quarantinedRows\":1", body, StringComparison.Ordinal);
        Assert.Contains("\"inputSha256\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_reject_an_empty_submission(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        string csrf = await GetCsrfTokenAsync(client);
        // A parseable multipart body with no file part: the request reaches the action, which is
        // the path that must answer a sanitized "file required" problem.
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("synthetic"), "nota");

        HttpResponseMessage response = await SendAsync(client, path, form, csrf);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("import_file_required", problem.RootElement.GetProperty("code").GetString());
    }

    [Theory]
    [MemberData(nameof(ImportCommands))]
    public async Task Imports_fail_closed_without_the_pipeline(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withPipelines: false);
        using HttpClient client = CreateClient(factory, "customer-platform-admin");
        string csrf = await GetCsrfTokenAsync(client);
        using var form = CsvForm();

        HttpResponseMessage response = await SendAsync(client, path, form, csrf);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("service_unavailable", problem.RootElement.GetProperty("code").GetString());
    }

    [Theory]
    [MemberData(nameof(ReportReads))]
    public async Task Reports_require_a_session_and_the_platform_policy(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);

        using HttpClient customer = CreateClient(factory, "customer-manager");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync(path)).StatusCode);

        using HttpClient platform = CreateClient(factory, "customer-platform-admin");
        HttpResponseMessage ok = await platform.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains("\"batchId\"", await ok.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ReportReads))]
    public async Task A_missing_batch_answers_a_sanitized_not_found(string path)
    {
        using WebApplicationFactory<Program> factory = CreateFactory(missingBatch: true);
        using HttpClient client = CreateClient(factory, "customer-platform-admin");

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("import_batch_not_found", problem.RootElement.GetProperty("code").GetString());
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>A synthetic CSV body; the stub pipeline never parses it, and no real data is used.</summary>
    private static MultipartFormDataContent CsvForm()
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent("entity,rowId,name\nsynthetic,1,Fila sintética"), "file", "synthetic.csv");
        return form;
    }

    /// <summary>
    /// Posts the multipart command with the antiforgery header set as a client default, so the
    /// form content is owned and disposed by the client once the response headers arrive.
    /// </summary>
    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string path,
        MultipartFormDataContent form,
        string csrf)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        return client.PostAsync(path, form);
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

    private static WebApplicationFactory<Program> CreateFactory(
        bool withPipelines = true,
        bool missingBatch = false)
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

                    if (withPipelines)
                    {
                        services.AddSingleton<ISlice2ImportService>(new StubSlice2ImportService(missingBatch));
                        services.AddSingleton<IBenefitsImportService>(new StubBenefitsImportService(missingBatch));
                    }
                });
            });
    }

    private sealed class StubSlice2ImportService(bool missingBatch) : ISlice2ImportService
    {
        public Task<Slice2ImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default) =>
            Task.FromResult(new Slice2ImportResult(Slice2ImportOutcome.Success, Report()));

        public Task<Slice2ImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Slice2ImportReport?>(missingBatch ? null : Report());

        private static Slice2ImportReport Report() => new(
            BatchId,
            new string('a', 64),
            3,
            2,
            1,
            [new Slice2EntityCount("Department", 1, 0), new Slice2EntityCount("JobRole", 1, 1)],
            [new Slice2QuarantineSummary(Slice2QuarantineReason.MissingParent, 1)],
            false,
            DateTimeOffset.UnixEpoch);
    }

    private sealed class StubBenefitsImportService(bool missingBatch) : IBenefitsImportService
    {
        public Task<BenefitsImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BenefitsImportResult(BenefitsImportOutcome.Success, Report()));

        public Task<BenefitsImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BenefitsImportReport?>(missingBatch ? null : Report());

        private static BenefitsImportReport Report() => new(
            BatchId,
            new string('b', 64),
            4,
            2,
            1,
            1,
            [new BenefitsQuarantineSummary(BenefitsQuarantineReason.MissingRowId, 1)],
            false,
            DateTimeOffset.UnixEpoch);
    }
}