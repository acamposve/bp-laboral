namespace Bplaboral.Domain.Valuation;

/// <summary>
/// Immutable, category-specific factor catalogue approved by T2-08-SCORE-PURE-001.
/// No shared mutable list and no DB/HTTP dependency.
/// </summary>
public static class ValuationFactorCatalog
{
    private static readonly IReadOnlyList<string> AdministrativeFactors = Array.AsReadOnly(
    [
        "educacion",
        "experiencia",
        "problemas",
        "supervision",
        "financiera",
        "maquinarias",
        "contactos",
        "decisiones",
        "informacion",
        "esfuerzo",
        "mental",
        "sensorial",
        "ambiental",
        "riesgo"
    ]);

    private static readonly IReadOnlyList<string> WorkshopFactors = Array.AsReadOnly(
    [
        "educacion",
        "experiencia",
        "problemas",
        "maquinarias",
        "contactos",
        "decisiones",
        "informacion",
        "esfuerzo",
        "mental",
        "sensorial",
        "ambiental",
        "riesgo"
    ]);

    public static IReadOnlyList<string> For(ValuationCategory category)
    {
        return category switch
        {
            ValuationCategory.Administrative => AdministrativeFactors,
            ValuationCategory.Workshop => WorkshopFactors,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown valuation category.")
        };
    }
}