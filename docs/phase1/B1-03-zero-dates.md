# B1-03 — Provisional zero-date mapping

**Status:** PROVISIONAL / awaiting owner and live verification. Owner: engineering. Waiver: **W-B1-03**.
**Source:** all 74 dump tables; 544 zero-date cells in 7 fields.

> Zero dates are a legacy MySQL state, not valid PostgreSQL dates. The substitution rule is provisional until the live dump and owner review confirm field semantics.

## Field-level findings

| Table | Column | Type | Nullable | Zero cells / rows | Provisional treatment |
|---|---|---|---:|---:|---|
| `competencias` | `creacion` | `datetime` | NO | 69 / 72 | NULL + make column nullable (review) or documented sentinel |
| `descripcion_cargos_admin` | `fecha_preparacion` | `date` | NO | 253 / 260 | NULL + make column nullable (review) or documented sentinel |
| `matriz_desempeno` | `efectivo_a_partir` | `date` | YES | 2 / 43 | NULL |
| `productos_servicios` | `creacion` | `date` | NO | 2 / 20 | NULL + make column nullable (review) or documented sentinel |
| `tarea` | `revision1_fecha` | `date` | YES | 73 / 91 | NULL |
| `tarea` | `revision2_fecha` | `date` | YES | 73 / 91 | NULL |
| `tarea` | `revision3_fecha` | `date` | YES | 72 / 91 | NULL |

## Proposed mapping

1. Nullable date/datetime fields → **NULL**.
2. `NOT NULL` fields with zero dates → **NULL after an owner-approved nullability change**; do not invent a fake business date.
3. If the owner requires `NOT NULL`, use a documented sentinel only after confirming it cannot collide with a real value; the default recommendation is NULL.
4. Write one substitution-log record per changed cell with the source PK, column, old value, new value, reason, and run id.

Proposed substitution log:

```text
run_id, source_table, source_pk, column, old_value, new_value, reason, captured_at
```

## Risks / uncertainties

- `descripcion_cargos_admin.fecha_preparacion` is `NOT NULL` with 253/260 zero cells; making it nullable changes the model contract.
- `competencias.creacion` is `datetime NOT NULL` with 69/72 zero cells; “creation time unknown” may be semantically different from “not created”.
- `productos_servicios.creacion` is `date NOT NULL` with 2/20 zero cells.
- The dump cannot tell whether production has newer non-zero values.
- No zero dates were found in `datetime` defaults or `ON UPDATE` columns beyond the listed fields; live data must be re-scanned.

## Unresolved questions

1. For each `NOT NULL` field above, is NULL acceptable, or is there a business default?
2. Should substitution logs be committed as data or only emitted as ETL artifacts?
3. Is `0001-01-01` ever a real legacy value, or is NULL the unambiguous “not set” state?
4. Does the owner want a quarantine row for every substitution or only aggregate counts?
