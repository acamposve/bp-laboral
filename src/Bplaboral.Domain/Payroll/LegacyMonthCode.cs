using System.Globalization;

namespace Bplaboral.Domain.Payroll;

/// <summary>
/// T3-13: explicit tenant-scoped mapping from an opaque legacy payroll month code
/// (<c>periodo.id_meses</c>) to a calendar year/month. The legacy ids are data, not a formula:
/// an unmapped code is reported and never guessed. The start/end dates define the payroll period
/// that the backfill may create.
/// </summary>
public sealed class LegacyMonthCode
{
    public const int MaxLabelLength = 40;

    private LegacyMonthCode()
    {
    }

    private LegacyMonthCode(long tenantId, int code, int year, int month, string label, DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Code = code;
        this.Year = year;
        this.Month = month;
        this.Label = label;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    /// <summary>Opaque legacy month code (for example, <c>periodo.id_meses</c>).</summary>
    public int Code { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    /// <summary>Deterministic period label; defaults to <c>yyyy-MM</c>.</summary>
    public string Label { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateOnly StartDate => new(this.Year, this.Month, 1);

    public DateOnly EndDate => this.StartDate.AddMonths(1).AddDays(-1);

    public static LegacyMonthCode Create(
        long tenantId,
        int code,
        int year,
        int month,
        string? label = null,
        DateTimeOffset? createdAt = null)
    {
        if (tenantId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (code <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(code), "A legacy month code must be positive.");
        }

        if (year is < 1900 or > 2999)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "The year must be within 1900–2999.");
        }

        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month), "The month must be within 1–12.");
        }

        string resolvedLabel = string.IsNullOrWhiteSpace(label)
            ? year.ToString("D4", CultureInfo.InvariantCulture) + "-" + month.ToString("D2", CultureInfo.InvariantCulture)
            : label.Trim();
        if (resolvedLabel.Length > MaxLabelLength)
        {
            throw new ArgumentException($"The label must be at most {MaxLabelLength} characters.", nameof(label));
        }

        return new LegacyMonthCode(
            tenantId,
            code,
            year,
            month,
            resolvedLabel,
            createdAt ?? DateTimeOffset.UtcNow);
    }
}