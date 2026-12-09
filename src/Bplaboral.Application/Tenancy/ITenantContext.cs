using Bplaboral.Domain.Tenancy;

namespace Bplaboral.Application.Tenancy;

/// <summary>
/// Resolved tenant context for the current request. It is derived from the authenticated
/// principal, never from a form, route, query string, or header supplied by the client.
/// </summary>
public interface ITenantContext
{
    bool IsAuthenticated { get; }

    bool IsPlatformAdmin { get; }

    long? TenantId { get; }

    TenantKind? Kind { get; }
}

/// <summary>Scoped accessor used by application services and the persistence context.</summary>
public interface ITenantContextAccessor
{
    ITenantContext Current { get; }
}

/// <summary>Immutable tenant context.</summary>
public sealed record TenantContext(
    bool IsAuthenticated,
    bool IsPlatformAdmin,
    long? TenantId,
    TenantKind? Kind) : ITenantContext
{
    public static TenantContext Anonymous { get; } =
        new(IsAuthenticated: false, IsPlatformAdmin: false, TenantId: null, Kind: null);
}