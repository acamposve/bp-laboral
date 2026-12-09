using System.Security.Claims;

using Bplaboral.Application.Navigation;

using Microsoft.AspNetCore.Authorization;

namespace Bplaboral.Web.Navigation;

/// <summary>
/// Derives the menu from the same policies that guard the endpoints. An item is visible only
/// when the current principal is authorized for its policy; failures are omitted, never shown
/// as disabled links.
/// </summary>
public sealed class NavigationBuilder
{
    private readonly IAuthorizationService authorizationService;

    public NavigationBuilder(IAuthorizationService authorizationService)
    {
        this.authorizationService = authorizationService;
    }

    public async Task<IReadOnlyList<NavigationItem>> GetVisibleAsync(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.Identity?.IsAuthenticated != true)
        {
            return [];
        }

        var visible = new List<NavigationItem>();
        foreach (NavigationItem item in NavigationCatalog.All)
        {
            AuthorizationResult result = await this.authorizationService.AuthorizeAsync(user, item.Policy);
            if (result.Succeeded)
            {
                visible.Add(item);
            }
        }

        return visible;
    }
}