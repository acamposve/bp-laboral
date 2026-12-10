using System.Security.Claims;

using Bplaboral.Application.Departments;

namespace Bplaboral.Web.Security;

/// <summary>Resolves the current user id only from the authenticated principal.</summary>
public sealed class HttpCurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor httpContextAccessor;

    public HttpCurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        this.httpContextAccessor = httpContextAccessor;
    }

    public long? UserId
    {
        get
        {
            string? value = this.httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(
                value,
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out long userId)
                ? userId
                : null;
        }
    }
}