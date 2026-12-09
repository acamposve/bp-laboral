namespace Bplaboral.Application.Identity;

/// <summary>Allocates a new customer tenant id from the database sequence.</summary>
public interface ITenantIdGenerator
{
    Task<long> NextAsync(CancellationToken cancellationToken = default);
}