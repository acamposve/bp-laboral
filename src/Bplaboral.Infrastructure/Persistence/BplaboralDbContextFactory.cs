using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> to build the context without starting the web
/// application or opening a connection.
/// </summary>
/// <remarks>
/// The connection string is taken from the <c>ConnectionStrings__Default</c> environment
/// variable when present. The fallback below contains no password and is never used to
/// connect: migration scaffolding and <c>migrations script</c> only need provider metadata.
/// Never put a real credential here; provide it through the environment instead.
/// </remarks>
public sealed class BplaboralDbContextFactory : IDesignTimeDbContextFactory<BplaboralDbContext>
{
    private const string DesignTimeFallbackConnectionString =
        "Host=127.0.0.1;Port=5432;Database=bplaboral_designtime;Username=bplaboral_designtime";

    public BplaboralDbContext CreateDbContext(string[] args)
    {
        string? configured = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        var options = new DatabaseOptions
        {
            ConnectionString = string.IsNullOrWhiteSpace(configured)
                ? DesignTimeFallbackConnectionString
                : configured,
        };

        var builder = new DbContextOptionsBuilder<BplaboralDbContext>();
        builder.UseBplaboralNpgsql(options);

        return new BplaboralDbContext(builder.Options);
    }
}