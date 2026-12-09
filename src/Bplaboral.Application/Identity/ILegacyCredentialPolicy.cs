using Bplaboral.Domain.Identity;

namespace Bplaboral.Application.Identity;

/// <summary>
/// Isolated policy for accounts that still depend on a legacy credential. The new system never
/// stores or reproduces the reversible PHP cipher; such accounts must reset.
/// </summary>
public interface ILegacyCredentialPolicy
{
    bool RequiresPasswordReset(AppUser user);
}