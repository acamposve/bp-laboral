using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;

namespace Bplaboral.Infrastructure.Identity;

/// <summary>
/// The new application never reproduces the legacy reversible cipher. Accounts flagged as
/// legacy-dependent are routed to password reset; no legacy secret is read or stored here.
/// </summary>
public sealed class ResetOnlyLegacyCredentialPolicy : ILegacyCredentialPolicy
{
    public bool RequiresPasswordReset(AppUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.RequiresPasswordReset;
    }
}