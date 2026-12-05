# B1-01 — Provisional PostgreSQL type matrix

**Status:** PROVISIONAL / awaiting live verification. Owner: engineering. Waiver: **W-B1-01**.
**Source:** `Legacy/u790948797_sidecoms (2).sql` (SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`), parsed 74 tables / 1111 columns.

> This is a dump-grounded proposal, not confirmation of the live production schema. Re-run after B0-07 and B0-11 and have the type matrix reviewed before B1-05 migrations.

## Type families

| MySQL family | Columns | Provisional PostgreSQL | Notes |
|---|---:|---|---|
| `varchar` | 396 | varchar(n) — preserve source length | Review column-level semantics before migration. |
| `int` | 272 | integer | MySQL display width is metadata only; use integer/bigint by semantic range. |
| `char` | 96 | char(n) — char(1) flags reviewed by B1-30 | char(1) flags/status values retained as char(1); B1-30 owns boolean conversion. |
| `timestamp` | 93 | timestamptz | Provisional timestamptz; B1-32 owns timezone/update semantics. |
| `enum` | 87 | text + CHECK/lookup | Preserve values as text with CHECK or lookup table; no silent enum loss. |
| `float` | 61 | numeric(p,s) when declared; real when unscaled | float(p,s) is approximate in MySQL; provisional numeric(p,s) for money-like fields; B1-29 owns final precision. |
| `date` | 27 | date | Review column-level semantics before migration. |
| `blob` | 22 | bytea | Default bytea; known text-like blobs need column review. |
| `bigint` | 19 | bigint | Review column-level semantics before migration. |
| `datetime` | 11 | timestamp(0) without time zone | Provisional timestamp without time zone; B1-32 owns timezone semantics. |
| `tinyint` | 10 | smallint | tinyint(4) is numeric here; no tinyint(1) booleans found. |
| `smallint` | 8 | smallint | Review column-level semantics before migration. |
| `text` | 4 | text | Review column-level semantics before migration. |
| `double` | 4 | double precision | Provisional double precision; B1-29 owns money/rounding decisions. |
| `tinyblob` | 1 | bytea | Review column-level semantics before migration. |

## Structural findings

- **Engine:** 70 InnoDB / 4 MyISAM. Four MyISAM tables in active use require explicit InnoDB conversion.
- **Table charset:** `{'utf8mb3': 44, 'latin1': 23, 'utf8mb4': 7}`. See B1-02.
- **Auto-increment columns:** 69 (from `ALTER TABLE ... AUTO_INCREMENT`).
- **`ON UPDATE CURRENT_TIMESTAMP` columns:** 52; behavior must be reproduced by application/trigger, not assumed by PostgreSQL.
- **No `unsigned`, `decimal`, `json`, or `set` families** were found. `float`/`double` are present and need B1-29 precision review.
- **`char(1)` columns:** 93. Keep as `char(1)` provisionally; B1-30 owns permission/boolean conversion.
- **`enum` columns:** 87 across 22 tables. Proposed: text + CHECK or lookup table; no silent enum loss.
- **Blob columns:** 23. Default `bytea`; known text-like candidates include `descripcion_cargos_taller.descripcioncargo`, `descripcion_cargos_taller.observacion_ambiente`, `leyes.titulo`, `leyes.descripcion`, `paises.link_url`. `paises.link_url` contains URL text in the dump; `leyes.*` is needs-owner. Do not blindly create binary columns for text-like payloads.
- **No declared PK:** `beneficios_nivel_organizativo` (one keep table). Proposed surrogate `id`; `id_periodo` is nullable, so a composite PK needs a nullability change or a reviewed natural-key strategy.
- **Implicit type defect:** `evaluacion_competencias.id_evaluacion_desempeno` is `varchar`, while `evaluacion_desempeno.id` is numeric. B1-10 must resolve before a FK is proposed.

## Proposed decisions for review

1. Use `integer` for legacy `int(11)` and `bigint` only where the source declares `bigint`; display widths are metadata, not storage constraints.
2. Use `numeric(p,s)` for declared `float(p,s)` money-like fields provisionally; unscaled `float` → `real`. Final precision/rounding is B1-29.
3. Use `timestamptz` for `timestamp`, and `timestamp(0)` for `datetime`, provisionally; B1-32 must confirm timezone and `ON UPDATE` semantics.
4. Preserve `char(1)` and enum values until B1-30/B1-01 owner review; do not convert permission flags to booleans in the same migration blindly.
5. Default `blob` → `bytea`, with explicit text-like exceptions.
6. Add a surrogate `id` to `beneficios_nivel_organizativo` unless the owner approves changing `id_periodo` nullability for a natural-key strategy.

## Unresolved questions

1. Is the live schema identical to this dump (B0-07/B0-11), especially for `int`/`bigint` and `float`/`double` declarations?
2. Which `float` fields are money and require exact `numeric` semantics (B1-29)?
3. Should `timestamp`/`datetime` become `timestamptz` or remain local time (B1-32)?
4. Do the text-like blobs (`paises.link_url`, description blobs) become `text` or remain `bytea`?
5. Who approves the one missing PK and the varchar/numeric mismatch before B1-05?
