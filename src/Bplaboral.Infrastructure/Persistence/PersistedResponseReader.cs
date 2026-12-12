using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Keeps a mutation answer identical to the matching read.
/// </summary>
/// <remarks>
/// <para>
/// A <c>decimal</c> saved through EF Core keeps the scale of the value that was submitted: posting
/// <c>1000</c> leaves <c>1000</c> in memory, while the column is <c>numeric(18,2)</c> and any read
/// materializes <c>1000.00</c>. Both are the same amount, but the JSON document differed between
/// <c>POST</c> and <c>GET</c>, and a value with more decimals than the column keeps (for example
/// <c>10.999</c>, stored as <c>11.00</c>) was echoed back as it was only in memory — the response
/// described something the store never held.
/// </para>
/// <para>
/// Re-reading the saved row closes both differences at the source: the use case answers with the
/// persisted representation, without rounding in the domain and without a serialization exception
/// for the decimals that are not money (band rates keep four decimals, computed band values keep
/// their exact scale per BAN-3). The read is deliberately explicit — <c>AsNoTracking()</c> plus the
/// key predicate — because a read served by the change tracker would return the in-memory instance
/// and reproduce exactly the discrepancy this helper exists to remove.
/// </para>
/// </remarks>
internal static class PersistedResponseReader
{
    /// <summary>
    /// Reads one saved row back from the database, bypassing the change tracker so the values are
    /// the ones PostgreSQL returns for the column types.
    /// </summary>
    public static async Task<TEntity> ReadBackAsync<TEntity>(
        this DbSet<TEntity> set,
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(predicate);

        return await set
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(predicate, cancellationToken);
    }
}