using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Exports;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T3-15: CSV export over the real HTTP pipeline. The positive path signs in a synthetic user,
/// streams a real payroll/results CSV and reads the audit rows back from PostgreSQL; the negative
/// matrix pins default-deny, CSRF and the reference-tenant fail-closed guard.
/// </summary>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class ExportEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";
    private const string ExportEmail = "export-f15@example.invalid";
    private const string ExportPassword = "Sintetica-F15-Export-2026!";

    [SkippableFact]
    public async Task Export_downloads_are_authorized_csrf_protected_and_audited()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        (AppUser actor, Period period) = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        string csrf = await SignInAsync(client);

        HttpResponseMessage payroll = await PostExportAsync(client, $"/api/v1/exports/payroll/{period.Id}", csrf);

        Assert.Equal(HttpStatusCode.OK, payroll.StatusCode);
        Assert.Equal("text/csv", payroll.Content.Headers.ContentType?.MediaType);
        Assert.Contains($"nomina-{period.Id}.csv", payroll.Content.Headers.ContentDisposition?.ToString() ?? string.Empty);
        Assert.Equal("no-store", payroll.Headers.CacheControl?.ToString() ?? string.Empty);
        string payrollCsv = await payroll.Content.ReadAsStringAsync();
        string[] payrollLines = payrollCsv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            "\"periodo\",\"cargo\",\"departamento\",\"sueldo_base\",\"salario_mensual\",\"paquete_anual\",\"divisa_mensual\",\"factor\",\"factor_fuera_rango\",\"antiguedad\"",
            payrollLines[0]);
        Assert.Contains("\"Analista sintético\"", payrollLines[1], StringComparison.Ordinal);
        Assert.Contains("\"1000.00\",\"1000.00\",\"15000.00\",\"0.00\",\"15.00\",\"false\",\"4\"", payrollLines[1], StringComparison.Ordinal);

        HttpResponseMessage results = await PostExportAsync(client, $"/api/v1/exports/results/{period.Id}", csrf);

        Assert.Equal(HttpStatusCode.OK, results.StatusCode);
        Assert.Equal("text/csv", results.Content.Headers.ContentType?.MediaType);
        Assert.Contains($"resultados-{period.Id}.csv", results.Content.Headers.ContentDisposition?.ToString() ?? string.Empty);
        string resultsCsv = await results.Content.ReadAsStringAsync();
        string[] resultsLines = resultsCsv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            "\"periodo\",\"cargo\",\"departamento\",\"costo_anual\",\"grado\",\"rango\",\"compa_ratio\",\"diferencia_absoluta\",\"antiguedad\",\"diferencia_presupuesto\",\"diferencia_ventas\",\"ratio_ventas\"",
            resultsLines[0]);
        Assert.Contains("\"Analista sintético\"", resultsLines[1], StringComparison.Ordinal);

        await using BplaboralDbContext fresh = database.CreateContext();
        ExportAudit[] audits = await fresh.ExportAudits
            .IgnoreQueryFilters()
            .OrderBy(audit => audit.Id)
            .ToArrayAsync();
        Assert.Equal(2, audits.Length);
        Assert.Equal(ExportKind.Payroll, audits[0].Kind);
        Assert.Equal(ExportKind.Results, audits[1].Kind);
        Assert.All(audits, audit =>
        {
            Assert.Equal(10, audit.TenantId);
            Assert.Equal(actor.Id, audit.ActorUserId);
            Assert.Equal(period.Id, audit.PeriodId);
            Assert.Equal(1, audit.RowCount);
        });
    }

    [Fact]
    public async Task Export_requires_session_policy_and_antiforgery()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);

        using HttpClient anonymous = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await PostExportAsync(anonymous, "/api/v1/exports/results/1", csrf: null)).StatusCode);

        using HttpClient noExports = factory.CreateClient();
        noExports.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-noexports");
        string noExportCsrf = await GetCsrfTokenAsync(noExports);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await PostExportAsync(noExports, "/api/v1/exports/results/1", noExportCsrf)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await PostExportAsync(noExports, "/api/v1/exports/payroll/1", noExportCsrf)).StatusCode);

        using HttpClient manager = factory.CreateClient();
        manager.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-manager");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await PostExportAsync(manager, "/api/v1/exports/results/1", csrf: null)).StatusCode);

        using HttpClient reference = factory.CreateClient();
        reference.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "reference-admin");
        string referenceCsrf = await GetCsrfTokenAsync(reference);
        HttpResponseMessage denied = await PostExportAsync(
            reference,
            "/api/v1/exports/results/1",
            referenceCsrf);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using JsonDocument problem = await JsonDocument.ParseAsync(await denied.Content.ReadAsStreamAsync());
        Assert.Equal("reference_tenant_read_only", problem.RootElement.GetProperty("code").GetString());
    }

    private static async Task<(AppUser Actor, Period Period)> SeedAsync(PostgresWebDatabase database)
    {
        DateTimeOffset now = new(2026, 12, 13, 15, 0, 0, TimeSpan.Zero);
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético F15", now));
        var hasher = new Pbkdf2PasswordHasher();
        AppUser actor = AppUser.Create(
            10,
            ExportEmail,
            ExportEmail.ToUpperInvariant(),
            hasher.Hash(ExportPassword),
            UserRole.TenantAdmin,
            isTrial: false,
            trialEndsAtUtc: null,
            requiresPasswordReset: false,
            now);
        context.AppUsers.Add(actor);
        await context.SaveChangesAsync();

        Department department = Department.Create(10, "Ventas sintéticas", DepartmentCategory.Administrative, now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista sintético", null, null, now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();
        Period period = Period.Create(
            10,
            PeriodKind.Payroll,
            "2026-01",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 31),
            now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        context.PayrollEntries.Add(
            PayrollEntry.Create(10, period.Id, department.Id, job.Id, 1000m, 1000m, 15000m, 0m, now, 4));
        await context.SaveChangesAsync();
        return (actor, period);
    }

    private static async Task<string> SignInAsync(HttpClient client)
    {
        string csrf = await GetCsrfTokenAsync(client);
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["email"] = ExportEmail,
            ["password"] = ExportPassword,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/sign-in")
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        HttpResponseMessage response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await GetCsrfTokenAsync(client);
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static Task<HttpResponseMessage> PostExportAsync(HttpClient client, string path, string? csrf)
    {
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        if (csrf is not null)
        {
            client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        }

        return client.PostAsync(path, content: null);
    }

    private static WebApplicationFactory<Program> CreateFactory(bool withTestScheme = false)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    if (withTestScheme)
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
                    }
                });
            });
    }

    private sealed class ConnectionStringScope : IDisposable
    {
        private readonly string? previous;

        internal ConnectionStringScope(string? value)
        {
            this.previous = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            Environment.SetEnvironmentVariable(ConnectionStringVariable, value);
        }

        public void Dispose() => Environment.SetEnvironmentVariable(ConnectionStringVariable, this.previous);
    }
}