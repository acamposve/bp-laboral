using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace Bplaboral.Web.Routing;

/// <summary>
/// Applies the approved query/action rules 1–7 of ROUTE_INVENTORY.md to a legacy request.
/// It never redirects to an external/absolute URL and never preserves unknown parameters.
/// </summary>
public static class LegacyRouteTargetBuilder
{
    private static readonly HashSet<string> AllowedFilters = new(StringComparer.Ordinal)
    {
        "as", "g", "departamento", "periodo", "fecha", "fecha_inicio", "fecha_fin"
    };

    private static readonly HashSet<string> FlashFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        "inserted", "edited", "failure", "failureSameDpto", "failureedited",
        "ban", "failureban", "deleteid", "puntaje"
    };

    public static bool TryBuild(
        LegacyRoute route,
        IQueryCollection query,
        out string? location,
        out int statusCode)
    {
        location = null;
        statusCode = route.StatusCode ?? StatusCodes.Status302Found;

        if (route.Kind != LegacyRouteKind.Redirect || string.IsNullOrWhiteSpace(route.TargetPath))
        {
            return false;
        }

        string target = route.TargetPath;
        if (!target.StartsWith('/') || target.StartsWith("//", StringComparison.Ordinal)
            || target.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }

        string[] targetParts = target.Split('?', 2);
        string path = targetParts[0];
        var targetQuery = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (targetParts.Length == 2)
        {
            foreach ((string key, Microsoft.Extensions.Primitives.StringValues values) in QueryHelpers.ParseQuery("?" + targetParts[1]))
            {
                targetQuery[key] = values.ToString();
            }
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.MapCategory))
        {
            if (!TryMapCategory(query, out string? category))
            {
                statusCode = StatusCodes.Status400BadRequest;
                return false;
            }

            targetQuery["categoria"] = category;
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.JobAction))
        {
            string? action = JobAction(query);
            if (!string.IsNullOrEmpty(action))
            {
                path = $"{path.TrimEnd('/')}/{action}";
            }
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.IdPath)
            && !TryReplaceId(path, query, "{id}", "id", out path))
        {
            statusCode = StatusCodes.Status400BadRequest;
            return false;
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.IdcPath)
            && !TryReplaceId(path, query, "{idc}", "idc", out path))
        {
            statusCode = StatusCodes.Status400BadRequest;
            return false;
        }

        if (route.QueryPolicy.HasFlag(LegacyQueryPolicy.PreserveFilters))
        {
            foreach (string key in AllowedFilters)
            {
                if (query.TryGetValue(key, out Microsoft.Extensions.Primitives.StringValues values)
                    && !string.IsNullOrWhiteSpace(values.ToString()))
                {
                    targetQuery[key] = values.ToString();
                }
            }
        }

        // Flash flags, deleteid, puntaje, unknown parameters, and arbitrary return targets are
        // never copied. deleteid on GET therefore cannot mutate state: it is dropped here.
        location = path + QueryString.Create(targetQuery).Value;
        return true;
    }

    private static bool TryMapCategory(IQueryCollection query, out string? category)
    {
        category = null;
        string value = query.TryGetValue("ca", out Microsoft.Extensions.Primitives.StringValues values)
            ? values.ToString()
            : string.Empty;

        category = value switch
        {
            "1" => "administrativo",
            "2" => "taller",
            _ => null
        };
        return category is not null;
    }

    private static string? JobAction(IQueryCollection query)
    {
        if (query.ContainsKey("new")) return "nuevo";
        if (query.ContainsKey("des")) return "descripcion";
        if (query.ContainsKey("val")) return "valoracion";
        return null;
    }

    private static bool TryReplaceId(
        string path,
        IQueryCollection query,
        string placeholder,
        string key,
        out string replaced)
    {
        replaced = path;
        if (!path.Contains(placeholder, StringComparison.Ordinal))
        {
            return true;
        }

        string raw = query.TryGetValue(key, out Microsoft.Extensions.Primitives.StringValues values)
            ? values.ToString()
            : string.Empty;

        if (!int.TryParse(raw, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id)
            || id <= 0)
        {
            return false;
        }

        replaced = path.Replace(placeholder, id.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        return true;
    }
}