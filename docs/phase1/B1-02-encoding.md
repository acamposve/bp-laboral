# B1-02 — Provisional encoding and mojibake audit

**Status:** PROVISIONAL / awaiting live verification. Owner: engineering. Waiver: **W-B1-02**.
**Source:** dump decodes as UTF-8, `SET NAMES utf8mb4`; 117,660 text cells scanned.

> The dump is UTF-8 text with mixed **table** charsets. This report describes the dump, not the live connection/session encoding. Re-run against B0-10/B0-11 and the production connection charset before B1-13.

## Table charset distribution

| Charset | Tables |
|---|---:|
| `utf8mb3` | 44 |
| `latin1` | 23 |
| `utf8mb4` | 7 |

## Exceptions

| Table | Column | Table charset | Cells with markers | Marker occurrences |
|---|---|---|---:|---:|
| `archivos_subidos` | `nombre_archivo` | utf8mb3 | 2 | 4 (`??`) |
| `auditoria` | `usuario` | latin1 | 6 | 6 (`??`) |

- No `Ã`, `Â`, `â€`, `ï¿½`, or replacement characters were found in text cells.
- No code point > 255 was found in a `latin1` table column.
- No 4-byte code point was found in a `utf8mb3` table column.
- The only markers are literal `??` sequences, likely lost characters rather than recoverable mojibake. They are in `archivos_subidos.nombre_archivo` and `auditoria.usuario` — both tables are currently **needs-owner**, not keep tables.

## Proposed decisions for review

1. Treat all migrated text as UTF-8/`text` or `varchar`; do not preserve source table charset as a PostgreSQL type.
2. Quarantine `??` cells for owner review; do not auto-replace them with guessed accents.
3. Preserve raw values in the ETL quarantine/report, not silently normalized in place.
4. Record column-level collation/case-sensitivity decisions separately (B1-27); this audit does not claim they are equivalent.

## Unresolved questions

1. Did the live app connection use `utf8mb4` for every table, or did PHP write Latin1 bytes into some columns?
2. Should `??` cells be quarantined, accepted as-is, or manually corrected by the owner?
3. Are any `latin1` tables expected to accept characters outside Latin1 in production?
4. Which text columns are identifiers/lookup keys and therefore need case-insensitive collation rules?
