using System.Globalization;

using Bplaboral.Application.Identity;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Identity;

/// <summary>Allocates new customer tenant ids from a database sequence (legacy ids stay frozen).</summary>
public sealed class PostgresTenantIdGenerator : ITenantIdGenerator
{
    private readonly BplaboralDbContext context;

    public PostgresTenantIdGenerator(BplaboralDbContext context)
    {
        this.context = context;
    }

    public async Task<long> NextAsync(CancellationToken cancellationToken = default)
    {
        await this.context.Database.OpenConnectionAsync(cancellationToken);
        await using var command = this.context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT nextval('tenant_id_seq')";
        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(result, CultureInfo.InvariantCulture);
    }
}