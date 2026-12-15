using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Identity;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.SeedTool;

/// <summary>
/// Seeds a synthetic-only tenant, user and company for the authenticated axe fixture in CI
/// (amendment A-002: synthetic-only fixtures; no production-like data is ever seeded).
/// Credentials are supplied by the CI environment at run time and are never committed.
/// Usage: dotnet run --project tests/Bplaboral.SeedTool -- seed-a11y --connection &lt;cs&gt; --email &lt;e&gt; --password &lt;p&gt;
///        [--reference-email &lt;e&gt; --reference-password &lt;p&gt;]
///        dotnet run --project tests/Bplaboral.SeedTool -- backfill-periods --connection &lt;cs&gt; [--report &lt;path&gt;]
/// </summary>
/// <remarks>
/// With <c>--reference-email</c>/<c>--reference-password</c> the tool also seeds the shared-catalog
/// administrator: a <see cref="UserRole.PlatformAdmin"/> in reference tenant <c>83</c>. That account
/// is what makes <c>/app/referencia</c> (R-83) scannable with a real session: the write guard only
/// exempts a platform administrator whose active tenant is <c>83</c>, and the authentication service
/// only lets a platform administrator sign in from a reference tenant. The credential is generated
/// per CI run by the workflow and masked; it is never a repository secret and never printed here.
/// </remarks>
internal static class Program
{
    private const string SyntheticTenantName = "A11Y Synthetic Tenant (CI-only, synthetic)";
    private const string SyntheticCompanyName = "A11Y Synthetic Company (CI-only, synthetic)";
    private const string ReferenceTenantName = "Reference catalogs (synthetic seed, CI-only)";

    /// <summary>A-003: the reference tenant that owns the shared catalogs.</summary>
    private const long ReferenceTenantId = 83;

    private static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "backfill-periods")
        {
            return await BackfillCommand.RunAsync(args);
        }

        if (args.Length == 0 || args[0] != "seed-a11y")
        {
            Console.Error.WriteLine("Usage: seed-a11y --connection <cs> --email <email> --password <password>");
            Console.Error.WriteLine("       backfill-periods --connection <cs> [--report <path>]");
            return 2;
        }

        string? connection = GetOption(args, "--connection");
        string? email = GetOption(args, "--email");
        string? credential = GetOption(args, "--password");

        if (string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(credential))
        {
            Console.Error.WriteLine("seed-a11y requires --connection, --email and --password.");
            return 2;
        }

        DbContextOptions<BplaboralDbContext> options = new DbContextOptionsBuilder<BplaboralDbContext>()
            .UseNpgsql(connection)
            .Options;

        await using var dbContext = new BplaboralDbContext(options);

        // Deterministic synthetic identity: the seed is idempotent for the fixed email.
        string normalizedEmail = email.Trim().ToLowerInvariant();
        AppUser? existing = await dbContext.AppUsers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail);
        if (existing is not null)
        {
            Console.WriteLine($"a11y-seed: synthetic user already present (id={existing.Id}); nothing to do.");
            return 0;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        var hasher = new Pbkdf2PasswordHasher();

        // A synthetic customer tenant (id 9001) that exists only in the ephemeral CI
        // database; it is never a real customer and holds no real data (A-002/A-003).
        // Idempotent across repeated deploy runs: reuse the tenant when a prior run
        // (or a run with a different probe email) already created it.
        Tenant? tenant = await dbContext.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == 9_001);
        if (tenant is null)
        {
            tenant = Tenant.CreateCustomer(9_001, SyntheticTenantName, now);
            dbContext.Tenants.Add(tenant);
        }

        var user = AppUser.Create(
            tenantId: 9_001,
            email: email,
            normalizedEmail: normalizedEmail,
            passwordHash: hasher.Hash(credential),
            role: UserRole.TenantAdmin,
            isTrial: false,
            trialEndsAtUtc: null,
            requiresPasswordReset: false,
            now);
        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync();

        // Idempotent company seeding: skip when a prior run already created it.
        bool companyExists = await dbContext.Companies
            .IgnoreQueryFilters()
            .AnyAsync(
                company => company.TenantId == 9_001 && company.Name == SyntheticCompanyName);
        if (!companyExists)
        {
            var company = Company.Create(9_001, user.Id, SyntheticCompanyName, now);
            dbContext.Companies.Add(company);
            await dbContext.SaveChangesAsync();
        }

        Console.WriteLine($"a11y-seed: synthetic tenant 9001, user id={user.Id} and company seeded (idempotent).");

        string? referenceEmail = GetOption(args, "--reference-email");
        string? referenceCredential = GetOption(args, "--reference-password");
        if (!string.IsNullOrWhiteSpace(referenceEmail) && !string.IsNullOrWhiteSpace(referenceCredential))
        {
            if (!await SeedReferenceAdministratorAsync(dbContext, referenceEmail, referenceCredential, now))
            {
                return 1;
            }
        }

        return 0;
    }

    /// <summary>
    /// Seeds tenant <c>83</c> (reference/test kind) with a platform administrator so the R-83 screen
    /// can be scanned through the real sign-in path. Synthetic-only: the tenant exists in the
    /// ephemeral database, never in production, and the credential comes from the CI run.
    /// </summary>
    private static async Task<bool> SeedReferenceAdministratorAsync(
        BplaboralDbContext dbContext,
        string email,
        string credential,
        DateTimeOffset now)
    {
        string normalized = email.Trim().ToLowerInvariant();
        if (await dbContext.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(user => user.NormalizedEmail == normalized))
        {
            Console.WriteLine("a11y-seed: reference administrator already present; nothing to do.");
            return true;
        }

        var hasher = new Pbkdf2PasswordHasher();

        if (!await dbContext.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(tenant => tenant.Id == ReferenceTenantId))
        {
            dbContext.Tenants.Add(Tenant.CreateReferenceTest(ReferenceTenantId, ReferenceTenantName, now));
            await dbContext.SaveChangesAsync();
        }

        var administrator = AppUser.Create(
            tenantId: ReferenceTenantId,
            email: email,
            normalizedEmail: normalized,
            passwordHash: hasher.Hash(credential),
            role: UserRole.PlatformAdmin,
            isTrial: false,
            trialEndsAtUtc: null,
            requiresPasswordReset: false,
            now);
        dbContext.AppUsers.Add(administrator);
        await dbContext.SaveChangesAsync();

        Console.WriteLine(
            $"a11y-seed: reference tenant {ReferenceTenantId} and platform administrator id={administrator.Id} seeded.");
        return true;
    }

    private static string? GetOption(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}