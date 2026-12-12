/**
 * Display-only formatting for values that come from the server.
 *
 * Every helper here is a pure presentation concern for the screens of `/app`: the SPA never derives
 * a business value (a total, a ratio, a count or a band), it only renders what the API returned.
 * Keeping the four helpers in one place is what stops two screens from formatting the same server
 * value differently — the duplication that F9 consolidated.
 */

/** Rendered when the server has no value or sent something unparsable. */
export const NOT_AVAILABLE = "—";

const countFormatter = new Intl.NumberFormat("es-VE");

const moneyFormatter = new Intl.NumberFormat("es-VE", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

const dateFormatter = new Intl.DateTimeFormat("es-VE", {
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});

/**
 * Integer count with locale grouping (row counts, populations, quarantine totals). The value is
 * never recomputed: it is the number the server reported.
 */
export function formatCount(value: number | string): string {
  return countFormatter.format(Number(value));
}

/**
 * Money with two decimals and locale grouping. The decimal string from the API is only converted
 * for display; the SPA never uses the result in a calculation.
 */
export function money(value: number | string | null | undefined): string {
  return moneyFormatter.format(Number(value ?? 0));
}

/** `dd/mm/yyyy` for a server timestamp; an absent or unparsable value renders {@link NOT_AVAILABLE}. */
export function formatDate(value: string | null | undefined): string {
  if (!value) return NOT_AVAILABLE;
  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime()) ? NOT_AVAILABLE : dateFormatter.format(parsed);
}

/**
 * Byte count with the unit appended (`2048` → `2.048 B`). The unit is fixed text, not a derived
 * KB/MB magnitude: converting units would be a presentation decision the server did not take.
 */
export function formatBytes(value: number | string): string {
  return `${countFormatter.format(Number(value))} B`;
}
