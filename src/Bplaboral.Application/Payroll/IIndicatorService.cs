using Bplaboral.Domain.Payroll;

namespace Bplaboral.Application.Payroll;

/// <summary>
/// Approved T3-10/G-05 indicator definition. Every value carries its formula meaning, unit, null
/// policy and rounding rule so the API and the SPA never invent one.
/// </summary>
public sealed record IndicatorDefinition(
    string Code,
    string Label,
    string Unit,
    string Definition,
    string NullPolicy,
    string Rounding);

/// <summary>One indicator value ready for the read model; <see cref="Value"/> is invariant text.</summary>
public sealed record IndicatorItem(
    string Code,
    string Label,
    string Unit,
    string? Value,
    string? NullReason,
    string Definition,
    string NullPolicy,
    string Rounding);

public sealed record IndicatorView(
    long PeriodId,
    string PeriodName,
    string Currency,
    DateOnly AsOfDate,
    IReadOnlyList<string> Notes,
    IReadOnlyList<IndicatorItem> Items);

public enum IndicatorOutcome
{
    Success = 0,
    PeriodNotFound = 1,
    NotAuthenticated = 2,
    ReferenceTenant = 3,
}

public sealed record IndicatorResult(IndicatorOutcome Outcome, IndicatorView? View = null);

public static class IndicatorCatalog
{
    public static IReadOnlyList<IndicatorDefinition> All { get; } =
    [
        new(
            IndicatorCodes.Headcount,
            "Dotación",
            "cargos",
            "Número de filas de nómina del periodo; cada cargo aporta una fila.",
            "No aplica: 0 cuando el periodo no tiene filas.",
            "Entero, sin redondeo."),
        new(
            IndicatorCodes.MonthlySalarySum,
            "Suma de salario mensual",
            "VEF",
            "Σ del salario mensual de las filas del periodo; excluye la divisa mensual.",
            "No aplica: 0 cuando el periodo no tiene filas.",
            "Mitad hacia arriba, 2 decimales."),
        new(
            IndicatorCodes.MonthlySalaryAverage,
            "Salario mensual promedio",
            "VEF",
            "Σ del salario mensual / dotación.",
            "n/d con no_jobs cuando la dotación es 0.",
            "Mitad hacia arriba, 2 decimales."),
        new(
            IndicatorCodes.MonthlySalaryMin,
            "Salario mensual mínimo",
            "VEF",
            "Mínimo del salario mensual de las filas del periodo.",
            "n/d con no_jobs cuando la dotación es 0.",
            "Mitad hacia arriba, 2 decimales."),
        new(
            IndicatorCodes.MonthlySalaryMax,
            "Salario mensual máximo",
            "VEF",
            "Máximo del salario mensual de las filas del periodo.",
            "n/d con no_jobs cuando la dotación es 0.",
            "Mitad hacia arriba, 2 decimales."),
        new(
            IndicatorCodes.AnnualCostTotal,
            "Costo anual total",
            "VEF",
            "Σ del paquete anual de las filas del periodo; excluye la divisa mensual.",
            "No aplica: 0 cuando el periodo no tiene filas.",
            "Mitad hacia arriba, 2 decimales."),
        new(
            IndicatorCodes.CompaRatioAverage,
            "Compa-ratio promedio",
            "ratio",
            "Media aritmética no ponderada de los compa-ratio por cargo con banda disponible.",
            "n/d con no_comparable_rows cuando ningún cargo tiene banda.",
            "Mitad hacia arriba, 4 decimales."),
        new(
            IndicatorCodes.TenureAverageYears,
            "Antigüedad promedio",
            "años",
            "Media aritmética de los años completos capturados en la nómina; fecha de corte = fin del periodo.",
            "n/d con no_tenure_captured cuando ninguna fila captura antigüedad.",
            "Mitad hacia arriba, 2 decimales."),
    ];

    public static IndicatorDefinition Get(string code) =>
        All.FirstOrDefault(definition => string.Equals(definition.Code, code, StringComparison.Ordinal))
        ?? throw new ArgumentOutOfRangeException(nameof(code), "Unknown indicator code.");

    public static bool Exists(string code) =>
        All.Any(definition => string.Equals(definition.Code, code, StringComparison.Ordinal));
}

/// <summary>
/// T3-10: tenant-scoped read of the approved job-level indicator catalog for one payroll period.
/// </summary>
public interface IIndicatorService
{
    Task<IndicatorResult> GetAsync(long periodId, CancellationToken cancellationToken = default);
}