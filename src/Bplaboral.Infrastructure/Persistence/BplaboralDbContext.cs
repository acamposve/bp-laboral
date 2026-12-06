using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Persistence context for the modular monolith.
/// </summary>
/// <remarks>
/// <para>
/// **Intentionally empty (T0-06a).** This context establishes the EF Core/PostgreSQL
/// baseline only: provider, migrations assembly, and configuration wiring. It contains no
/// business entity sets, no relationships, and no legacy-derived mapping.
/// </para>
/// <para>
/// Business entities are introduced exclusively by <c>T0-06b</c>, and only after each legacy
/// table has a signed disposition (<c>D-01</c>, `constitution.md` §4). Adding a `DbSet` here
/// before that decision would anticipate a gate that is still open.
/// </para>
/// <para>
/// Use this context directly from application use cases. Do not add a generic
/// `IRepository&lt;T&gt;` or a per-table repository (`constitution.md` §2).
/// </para>
/// </remarks>
public sealed class BplaboralDbContext : DbContext
{
    public BplaboralDbContext(DbContextOptions<BplaboralDbContext> options)
        : base(options)
    {
    }

    // No DbSet properties by design. See the class remarks.
}