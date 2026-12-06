using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Persistence context for the modular monolith.
/// </summary>
/// <remarks>
/// <para>
/// The context now owns one approved target entity: the canonical valuation score snapshot
/// from T2-08-PERSISTENCE-001. It does not map any legacy table; legacy dispositions are
/// recorded separately in the signed T0-03 worklist.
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

    public DbSet<ValuationScoreSnapshot> ValuationScoreSnapshots => this.Set<ValuationScoreSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var snapshot = modelBuilder.Entity<ValuationScoreSnapshot>();
        snapshot.ToTable("valuation_score_snapshots");
        snapshot.HasKey(entity => entity.Id);
        snapshot.Property(entity => entity.Category).HasConversion<int>();
        snapshot.Property(entity => entity.Provenance).HasMaxLength(32).IsRequired();
        snapshot.Property(entity => entity.Status).HasMaxLength(32).IsRequired();
        snapshot.Property(entity => entity.ReasonCode).HasMaxLength(64);
        snapshot.Property(entity => entity.FactorsJson).HasColumnType("jsonb");

        base.OnModelCreating(modelBuilder);
    }
}