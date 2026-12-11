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
/// </summary>
internal static class Program
{
    private const string SyntheticTenantName = "A11Y Synthetic Tenant (CI-only, synthetic)";
    private const string SyntheticCompanyName = "A11Y Synthetic Company (CI-only, synthetic)";

    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || args[0] != "seed-a11y")
        {
            Console.Error.WriteLine("Usage: seed-a11y --connection <cs> --email <email> --password <password>");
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
        string normalizedEmail = email.ToUpperInvariant();
        AppUser? existing = await dbContext.AppUsers.FirstOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail);
        if (existing is not null)
        {
            Console.WriteLine($"a11y-seed: synthetic user already present (id={existing.Id}); nothing to do.");
            return 0;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        var hasher = new Pbkdf2PasswordHasher();

        // A synthetic customer tenant (id 9001) that exists only in the ephemeral CI
        // database; it is never a real customer and holds no real data (A-002/A-003).
        var tenant = Tenant.CreateCustomer(9_001, SyntheticTenantName, now);
        dbContext.Tenants.Add(tenant);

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

        var company = Company.Create(9_001, user.Id, SyntheticCompanyName, now);
        dbContext.Companies.Add(company);
        await dbContext.SaveChangesAsync();

        Console.WriteLine($"a11y-seed: synthetic tenant 9001, user id={user.Id} and company seeded.");
        return 0;
    }

    private static string? GetOption(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}