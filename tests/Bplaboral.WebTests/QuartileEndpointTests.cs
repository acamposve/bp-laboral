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
/// T3-11: the quartile endpoint over the real HTTP pipeline. A synthetic customer period is read
/// with the test principal; the negative matrix pins default-deny, reference-tenant refusal and
/// cross-tenant isolation, and the payload is checked for the approved "Cuartil" labels only.
/// </summary>
[Collection(EnvironmentMutationCollection.Name)]
public sealed class QuartileEndpointTests
{
    private const string ConnectionStringVariable = "ConnectionStrings__Default";

    [SkippableFact]
    public async Task Quartiles_are_returned_for_the_active_tenant()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        var seeded = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.PrincipalHeader,
            "customer-manager-numeric");

        HttpResponseMessage response = await client.GetAsync($"/api/v1/quartiles/{seeded.PeriodId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("percentil", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Cuartil 1", body, StringComparison.Ordinal);
        using JsonDocument parsed = JsonDocument.Parse(body);
        JsonElement root = parsed.RootElement;
        Assert.Equal(seeded.PeriodId, root.GetProperty("periodId").GetInt64());
        Assert.Equal("2026-01", root.GetProperty("periodName").GetString());
        Assert.Equal("VEF", root.GetProperty("currency").GetString());
        Assert.Equal("2026-01-31", root.GetProperty("asOfDate").GetString());
        Assert.Equal("6000.00", root.GetProperty("maxAnnualPackage").GetString());
        Assert.Equal(5, root.GetProperty("jobCount").GetInt32());
        Assert.Equal(5, root.GetProperty("classifiedCount").GetInt32());
        JsonElement buckets = root.GetProperty("buckets");
        Assert.Equal(4, buckets.GetArrayLength());
        Assert.Equal(
            ["Cuartil 1", "Cuartil 2", "Cuartil 3", "Cuartil 4"],
            buckets.EnumerateArray().Select(bucket => bucket.GetProperty("label").GetString()));
        JsonElement jobs = root.GetProperty("jobs");
        Assert.Equal("quartile_1", FindJob(jobs, "1000.00").GetProperty("bucketCode").GetString());
        Assert.Equal("quartile_4", FindJob(jobs, "6000.00").GetProperty("bucketCode").GetString());
        Assert.Equal("100.00", FindJob(jobs, "6000.00").GetProperty("percentOfMax").GetString());
    }

    [SkippableFact]
    public async Task Department_filter_and_empty_period_are_explicit()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        var seeded = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.PrincipalHeader,
            "customer-manager-numeric");

        HttpResponseMessage scoped = await client.GetAsync(
            $"/api/v1/quartiles/{seeded.PeriodId}?departmentId={seeded.SalesDepartmentId}");
        Assert.Equal(HttpStatusCode.OK, scoped.StatusCode);
        using JsonDocument scopedBody = JsonDocument.Parse(await scoped.Content.ReadAsStringAsync());
        Assert.Equal("4000.00", scopedBody.RootElement.GetProperty("maxAnnualPackage").GetString());
        Assert.Equal(4, scopedBody.RootElement.GetProperty("jobCount").GetInt32());
        Assert.Equal(seeded.SalesDepartmentId, scopedBody.RootElement.GetProperty("departmentId").GetInt64());
        Assert.Equal("Ventas sintéticas", scopedBody.RootElement.GetProperty("departmentName").GetString());

        HttpResponseMessage empty = await client.GetAsync($"/api/v1/quartiles/{seeded.EmptyPeriodId}");
        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
        using JsonDocument emptyBody = JsonDocument.Parse(await empty.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, emptyBody.RootElement.GetProperty("maxAnnualPackage").ValueKind);
        Assert.Equal(0, emptyBody.RootElement.GetProperty("jobCount").GetInt32());
        Assert.Equal("no_jobs", emptyBody.RootElement.GetProperty("nullReason").GetString());
        Assert.All(
            emptyBody.RootElement.GetProperty("buckets").EnumerateArray(),
            bucket => Assert.Equal(0, bucket.GetProperty("count").GetInt32()));

        HttpResponseMessage foreignDepartment = await client.GetAsync(
            $"/api/v1/quartiles/{seeded.PeriodId}?departmentId={seeded.ReferenceDepartmentId}");
        Assert.Equal(HttpStatusCode.NotFound, foreignDepartment.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(
            await foreignDepartment.Content.ReadAsStringAsync());
        Assert.Equal(
            "quartile_department_not_found",
            problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Quartiles_require_both_read_policies()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);

        using HttpClient anonymous = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/v1/quartiles/1")).StatusCode);

        using HttpClient noExports = factory.CreateClient();
        noExports.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-noexports");
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await noExports.GetAsync("/api/v1/quartiles/1")).StatusCode);
    }

    [SkippableFact]
    public async Task Reference_tenant_and_cross_tenant_requests_fail_closed()
    {
        PostgresWebDatabase.EnsureAvailable();
        await using PostgresWebDatabase database = await PostgresWebDatabase.CreateMigratedAsync();
        var seeded = await SeedAsync(database);
        using var connectionString = new ConnectionStringScope(database.ConnectionString);
        using WebApplicationFactory<Program> factory = CreateFactory(withTestScheme: true);

        using HttpClient reference = factory.CreateClient();
        reference.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "reference-admin");
        HttpResponseMessage denied = await reference.GetAsync($"/api/v1/quartiles/{seeded.ReferencePeriodId}");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(await denied.Content.ReadAsStringAsync());
        Assert.Equal("quartile_reference_tenant", problem.RootElement.GetProperty("code").GetString());

        using HttpClient otherCustomer = factory.CreateClient();
        otherCustomer.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, "customer-b-reader");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherCustomer.GetAsync($"/api/v1/quartiles/{seeded.PeriodId}")).StatusCode);
    }

    private static JsonElement FindJob(JsonElement jobs, string annualPackage) =>
        jobs.EnumerateArray().Single(job => job.GetProperty("annualPackage").GetString() == annualPackage);

    private static async Task<(long PeriodId, long EmptyPeriodId, long SalesDepartmentId, long ReferencePeriodId, long ReferenceDepartmentId)>
        SeedAsync(PostgresWebDatabase database)
    {
        DateTimeOffset now = new(2026, 12, 13, 19, 0, 0, TimeSpan.Zero);
        await using BplaboralDbContext context = database.CreateContext();
        context.Tenants.Add(Tenant.CreateCustomer(10, "Cliente sintético T3-11", now));
        context.Tenants.Add(Tenant.CreateReferenceTest(83, "Referencia sintética T3-11", now));
        await context.SaveChangesAsync();

        Department sales = Department.Create(10, "Ventas sintéticas", DepartmentCategory.Administrative, now);
        Department operations = Department.Create(10, "Operaciones sintéticas", DepartmentCategory.Workshop, now);
        Department reference = Department.Create(83, "Referencia sintética", DepartmentCategory.Administrative, now);
        context.Departments.AddRange(sales, operations, reference);
        await context.SaveChangesAsync();

        JobRole[] jobs =
        [
            JobRole.Create(10, sales.Id, sales.Category, "Cargo sintético 1", null, null, now),
            JobRole.Create(10, sales.Id, sales.Category, "Cargo sintético 2", null, null, now),
            JobRole.Create(10, sales.Id, sales.Category, "Cargo sintético 3", null, null, now),
            JobRole.Create(10, sales.Id, sales.Category, "Cargo sintético 4", null, null, now),
            JobRole.Create(10, operations.Id, operations.Category, "Cargo sintético 5", null, null, now),
        ];
        context.JobRoles.AddRange(jobs);
        await context.SaveChangesAsync();

        Period period = Period.Create(10, PeriodKind.Payroll, "2026-01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), now);
        Period emptyPeriod = Period.Create(10, PeriodKind.Payroll, "2026-02", new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28), now);
        Period referencePeriod = Period.Create(83, PeriodKind.Payroll, "2026-01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), now);
        context.Periods.AddRange(period, emptyPeriod, referencePeriod);
        await context.SaveChangesAsync();

        decimal[] annualPackages = [1000m, 2000m, 3000m, 4000m, 6000m];
        for (int index = 0; index < jobs.Length; index++)
        {
            decimal annualPackage = annualPackages[index];
            context.PayrollEntries.Add(PayrollEntry.Create(
                10,
                period.Id,
                jobs[index].DepartmentId,
                jobs[index].Id,
                annualPackage / 10m,
                annualPackage / 10m,
                annualPackage,
                0m,
                now,
                tenureYears: 2));
        }

        await context.SaveChangesAsync();
        return (period.Id, emptyPeriod.Id, sales.Id, referencePeriod.Id, reference.Id);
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