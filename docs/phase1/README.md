# Phase 1 — Provisional dump-grounded analysis (B1-01 … B1-04)

**Status:** analysis only · **2026-12-05** · owner: engineering
**Source:** `Legacy/u790948797_sidecoms (2).sql` (2024-04-26 MariaDB dump, SHA-256
`aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`)
**Scope:** B1-01 types, B1-02 encoding, B1-03 zero dates, B1-04 table/model map.
**Not in scope:** B1-05 onward; no Laravel migrations, ETL loader, or live database connection.

> This is **provisional evidence**. The dump is not a definitive representation of production.
> Every result below must be re-checked after B0-07 (fresh dump), B0-10/B0-11 (live inventory/schema
> diff), and B0-14 (table classification sign-off).

## Status matrix

| Task | Status | Result | Remaining gate |
|---|---|---|---|
| B1-01 | `[~]` completed provisionally | 74 tables / 1,111 columns typed; provisional PostgreSQL matrix | Owner review + B0-10/B0-11 live types |
| B1-02 | `[~]` completed provisionally | 117,660 text cells scanned; only 8 cells containing `??` (10 occurrences) in 2 needs-owner tables | Live connection/table encoding + B0-10/B0-11 |
| B1-03 | `[~]` completed provisionally | 7 fields / 544 zero-date cells mapped to NULL or reviewed nullability | Owner decision for 3 `NOT NULL` fields + live scan |
| B1-04 | `[~]` partial | 36/36 keep tables mapped; 11 needs-owner tables unresolved; 27 dead excluded | B0-14 owner sign-off + live table map |

No task is marked `[x]`; none has live production verification.

## Explicit provisional waivers

| Waiver | Bypassed dependency | Why allowed now | Revalidation |
|---|---|---|---|
| **W-B1-01** | B0-10, B0-11, B0-14 | Type matrix can be derived from committed dump/schema | Re-run against live schema and owner review |
| **W-B1-02** | B0-10, B0-11 | Encoding audit can scan the dump text cells | Re-check live session/table encodings before B1-13 |
| **W-B1-03** | B0-10, B0-11, owner | Zero dates are visible in the dump | Confirm live values/nullability before B1-12 |
| **W-B1-04** | B0-14, owner | 36 `keep` tables are already classified in `table-map.md` | Resolve 11 needs-owner tables and 41-table target |

These waivers permit analysis only. They do **not** authorize B1-05 migrations or silent production
assumptions.

## Key findings

- 74 tables, 1,111 columns, ~19,078 rows; 70 InnoDB / 4 MyISAM, and 23 `latin1` / 44 `utf8mb3` /
  7 `utf8mb4`.
- 15 MySQL type families: `varchar` 396, `int` 272, `char` 96, `timestamp` 93, `enum` 87,
  `float` 61, `date` 27, `blob` 22, `bigint` 19, `datetime` 11, `tinyint` 10, `smallint` 8,
  `text` 4, `double` 4, `tinyblob` 1.
- No `unsigned`, `decimal`, `json`, or `set` columns. 69 auto-increment columns; 52
  `ON UPDATE CURRENT_TIMESTAMP` columns.
- 93 `char(1)` columns; 87 enum columns in 22 tables; 23 blob columns (some text-like, e.g.
  `paises.link_url`).
- `beneficios_nivel_organizativo` has **no declared primary key** and nullable `id_periodo`; proposed surrogate `id`.
- `evaluacion_competencias.id_evaluacion_desempeno` is `varchar` while its parent id is numeric.
- Only encoding exceptions: `archivos_subidos.nombre_archivo` (2 cells, 4 `??`) and
  `auditoria.usuario` (6 cells, 6 `??`). Both tables are needs-owner.
- Zero dates: 544 cells in 7 fields, including 3 `NOT NULL` fields:
  `descripcion_cargos_admin.fecha_preparacion` (253/260), `competencias.creacion` (69/72), and
  `productos_servicios.creacion` (2/20).

## Proposed decisions for review

1. **Types:** `int` → `integer`, `bigint` → `bigint`, `varchar(n)`/`char(n)` preserve lengths,
   `text` → `text`, `blob` → `bytea` except reviewed text-like fields, enum → text + CHECK/lookup.
2. **Money:** declared `float(p,s)` → `numeric(p,s)` provisionally; unscaled `float` → `real`;
   `double` → `double precision`. B1-29 owns final precision and rounding.
3. **Time:** `timestamp` → `timestamptz`, `datetime` → `timestamp(0)` provisionally. B1-32 owns
   timezone/`ON UPDATE` behavior.
4. **Flags:** retain `char(1)` and enum values; B1-30 owns boolean conversion. No `tinyint(1)`
   booleans were present.
5. **Zero dates:** nullable fields → NULL; the 3 `NOT NULL` fields need an owner-approved nullability
   change to NULL (preferred) or a documented sentinel.
6. **Table scope:** map only the 36 `keep` tables now; hold 11 needs-owner tables; exclude 27 dead
   tables. Do not claim a 41-table map until B0-14 sign-off defines the subset.
7. **Models:** propose `App\Infrastructure\Persistence\Models` per ADR 0001; `usuarios` is not
   Laravel `users` and remains for B1-06.
8. **No soft deletes:** no `deleted_at` exists; `status` is a domain flag.

## Unresolved questions for owner/review

1. Is the live schema identical to the 2024 dump? Which B0-10/B0-11 differences are expected?
2. Which `float` columns are monetary and must be exact `numeric` (B1-29)?
3. Should `timestamp`/`datetime` be `timestamptz` or preserve local wall time (B1-32)?
4. For the 3 `NOT NULL` zero-date fields, is NULL acceptable, or is there a business default?
5. Which 5 tables make up the “41-table” target, or is 36 keep + 11 needs-owner the real scope?
6. Which of the 11 needs-owner tables are keep vs archive?
7. Should `beneficios_nivel_organizativo` get a surrogate `id`, or should `id_periodo` become non-null for a natural key?
8. Should `paises.link_url` and text-like blobs become `text` rather than `bytea`?
9. Should `tipo_escala_trabajadores.ID` be normalized to lowercase `id`?

## Reproduction

```bash
python3 tools/phase1/analyze_dump.py
```

Writes git-ignored JSON under `artifacts/phase1/`:

- `b1-01-type-matrix.json`
- `b1-02-encoding-audit.json`
- `b1-03-zero-dates.json`
- `b1-04-table-model-map.json`

No production credentials are requested or stored.
