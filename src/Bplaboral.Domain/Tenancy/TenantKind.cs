namespace Bplaboral.Domain.Tenancy;

/// <summary>
/// Explicit tenant kinds approved by A-003. Reference/test tenants are never ordinary
/// customers and are visible only to the platform reference-data administrator.
/// </summary>
public enum TenantKind
{
    Customer = 1,
    ReferenceTest = 2,
}