using System.Net;
using System.Text.Json;

using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T3-10: the indicator endpoint over the real HTTP pipeline. A synthetic customer period is
/// read with the test principal; the negative matrix pins default-deny, reference-tenant refusal
/// and cross-tenant isolation.
/// </summary>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class IndicatorEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";

    [SkippableFact]
    public async Task Indicators_are_returned_for_the_active_tenant()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        var (periodId, _) = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.PrincipalHeader,
            "customer-manager-numeric");

        HttpResponseMessage response = await client.GetAsync($"/api/v1/indicators/{periodId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(periodId, body.RootElement.GetProperty("periodId").GetInt64());
        Assert.Equal("2026-01", body.RootElement.GetProperty("periodName").GetString());
        Assert.Equal("VEF", body.RootElement.GetProperty("currency").GetString());
        Assert.Equal("2026-01-31", body.RootElement.GetProperty("asOfDate").GetString());
        JsonElement items = body.RootElement.GetProperty("items");
        Assert.Equal(8, items.GetArrayLength());
        JsonElement headcount = Find(items, "headcount");
        Assert.Equal("1", headcount.GetProperty("value").GetString());
        Assert.Equal("cargos", headcount.GetProperty("unit").GetString());
        JsonElement compa = Find(items, "compa_ratio_average");
        Assert.Equal(JsonValueKind.Null, compa.GetProperty("value").ValueKind);
        Assert.Equal("no_comparable_rows", compa.GetProperty("nullReason").GetString());
        Assert.Equal("4.00", Find(items, "tenure_average_years").GetProperty("value").GetString());
    }

    [Fact]
    public async Task Indicators_require_both_read_policies()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);

        using HttpClient anonymous = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/v1/indicators/1")).StatusCode);

        using HttpClient noExports = factory.CreateClient();
        noExports.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-noexports");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await noExports.GetAsync("/api/v1/indicators/1")).StatusCode);
    }

    [SkippableFact]
    public async Task Reference_tenant_and_cross_tenant_requests_fail_closed()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        var (periodId, referencePeriodId) = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);

        using HttpClient reference = factory.CreateClient();
        reference.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "reference-admin");
        HttpResponseMessage denied = await reference.GetAsync($"/api/v1/indicators/{referencePeriodId}");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using JsonDocument problem = await JsonDocument.ParseAsync(await denied.Content.ReadAsStreamAsync());
        Assert.Equal("indicator_reference_tenant", problem.RootElement.GetProperty("code").GetString());

        using HttpClient otherCustomer = factory.CreateClient();
        otherCustomer.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-b-reader");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherCustomer.GetAsync($"/api/v1/indicators/{periodId}")).StatusCode);
    }

    private static JsonElement Find(JsonElement items, string code) =>
        items.EnumerateArray().Single(item => item.GetProperty("code").GetString() == code);

    private static async Task<(long PeriodId, long ReferencePeriodId)> SeedAsync(PostgresWebDatabase database)
    {
        DateTimeOffset now = new(2026, 12, 13, 17, 0, 0, TimeSpan.Zero);
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético T3-10", now));
        context.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia sintética T3-10", now));
        await context.SaveChangesAsync();

        Department department = Department.Create(10, "Ventas sintéticas", DepartmentCategory.Administrative, now);
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        JobRole job = JobRole.Create(10, department.Id, department.Category, "Analista sintético", null, null, now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();

        Period period = Period.Create(10, PeriodKind.Payroll, "2026-01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), now);
        Period referencePeriod = Period.Create(83, PeriodKind.Payroll, "2026-01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), now);
        context.Periods.AddRange(period, referencePeriod);
        await context.SaveChangesAsync();
        context.PayrollEntries.Add(
            PayrollEntry.Create(10, period.Id, department.Id, job.Id, 1000m, 1000m, 15000m, 0m, now, 4));
        await context.SaveChangesAsync();
        return (period.Id, referencePeriod.Id);
    }

    private static WebApplicationFactory<Program> CreateFactory(bool withTestScheme)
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