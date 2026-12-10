using System.Data.Common;
using System.Globalization;
using System.Security.Claims;

using Bplaboral.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.Web.Security;

/// <summary>
/// H-4: validates that the security stamp carried by the authentication ticket still matches
/// the stored user. Role, status, password or email changes rotate the stamp, so any ticket
/// issued before the change is rejected and the session is revoked immediately. A short-lived
/// cache (30 seconds) keeps the check off the database hot path; the cache window is the
/// maximum revocation latency.
/// </summary>
public static class SecurityStampValidator
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        ClaimsPrincipal principal = context.Principal!;
        string? userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        string? stampClaim = principal.FindFirstValue(UserClaimsFactory.SecurityStampClaim);
        if (!long.TryParse(userIdClaim, out long userId)
            || !long.TryParse(stampClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticketStamp))
        {
            // Malformed ticket without the required claims: reject it.
            context.RejectPrincipal();
            return;
        }

        IMemoryCache cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
        string cacheKey = $"security-stamp:{userId.ToString(CultureInfo.InvariantCulture)}";
        if (cache.TryGetValue(cacheKey, out long cachedStamp))
        {
            if (cachedStamp != ticketStamp)
            {
                Reject(context, cache, cacheKey);
            }

            return;
        }

        long? currentStamp;
        try
        {
            BplaboralDbContext dbContext = context.HttpContext.RequestServices
                .GetRequiredService<BplaboralDbContext>();
            currentStamp = await dbContext.AppUsers
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(user => user.Id == userId)
                .Select(user => (long?)user.SecurityStamp)
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);
        }
        catch (Exception exception) when (exception is DbException or InvalidOperationException)
        {
            // Infrastructure outage or DbContext misconfiguration (e.g. hosts without a
            // database): skip the stamp check rather than rejecting every session. A stamp
            // mismatch still rejects as soon as the store is reachable again; pages that
            // need the database fail on their own during the outage.
            return;
        }

        if (currentStamp is null)
        {
            // User deleted: revoke the session.
            Reject(context, cache, cacheKey);
            return;
        }

        cache.Set(cacheKey, currentStamp.Value, CacheDuration);

        if (currentStamp.Value != ticketStamp)
        {
            Reject(context, cache, cacheKey);
        }
    }

    private static void Reject(CookieValidatePrincipalContext context, IMemoryCache cache, string cacheKey)
    {
        cache.Remove(cacheKey);
        context.RejectPrincipal();
    }
}