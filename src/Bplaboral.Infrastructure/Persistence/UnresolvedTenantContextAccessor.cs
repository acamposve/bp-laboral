using Bplaboral.Application.Tenancy;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Fallback used when persistence is composed without the web security layer (design-time or
/// an isolated persistence test). It resolves no tenant, so filtered queries return no rows.
/// </summary>
public sealed class UnresolvedTenantContextAccessor : ITenantContextAccessor
{
    public ITenantContext Current => TenantContext.Anonymous;
}