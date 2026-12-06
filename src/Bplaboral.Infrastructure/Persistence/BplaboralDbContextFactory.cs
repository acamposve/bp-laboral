using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> to build the context without starting the web
/// application or opening a connection.
/// </summary>
/// <remarks>
/// The connection string is taken from the <c>ConnectionStrings__Default</c> environment
/// variable when present. When it is absent, a deliberately unconnectable placeholder is used:
/// metadata-only commands (<c>migrations add</c>, <c>migrations list</c>,
/// <c>migrations script</c>) never open a connection, so they keep working, while
/// <c>database update</c> fails immediately instead of silently migrating whatever database
/// happens to answer on the default PostgreSQL port. Export the variable for any command that
/// writes to a database. Never put a real credential here.
/// </remarks>
public sealed class BplaboralDbContextFactory : IDesignTimeDbContextFactory<BplaboralDbContext>
{
    // Defence in depth for accidental writes: loopback only (cannot leave the machine), a
    // privileged port nothing legitimately listens on, a one-second timeout, no credential, and
    // TLS required so even a rogue listener that is not a real PostgreSQL endpoint is rejected.
    private const string UnconnectableDesignTimePlaceholder =
        "Host=127.0.0.1;Port=1;Database=bplaboral_designtime_placeholder;Username=bplaboral_designtime;Timeout=1;SSL Mode=Require";

    public BplaboralDbContext CreateDbContext(string[] args)
    {
        string? configured = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        var options = new DatabaseOptions
        {
            ConnectionString = string.IsNullOrWhiteSpace(configured)
                ? UnconnectableDesignTimePlaceholder
                : configured,
        };

        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(builder.Options);
    }
}