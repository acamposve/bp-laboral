# ADR 0004 — Database ownership, schema conversion and ETL

**Status:** Accepted · 2026-12-02 · Depends on: `docs/db/table-map.md`, `docs/modernization-plan.md` §6

## Context

The only schema definition is a mysqldump from 2024-04-26 (MariaDB 10.11): 74 tables, mixed `latin1`/`utf8mb3`/`utf8mb4`, four `MyISAM` tables, no foreign keys, 400 zero-dates, 52 `ON UPDATE CURRENT_TIMESTAMP` columns. There are no migrations and no tests.

The working set is small: 36 kept tables, ~3.6k rows. Size is not a constraint; correctness of shape and of historical data is.

## Decision

**Laravel migrations in `platform/database/migrations` are the single source of truth for the new schema.** The dump is input data, never the schema definition after Phase 1.

Conversion rules (authoritative table in `docs/modernization-plan.md` §6.2), applied mechanically and reviewed:

| Legacy | New | Note |
|---|---|---|
| `latin1` / `utf8mb3` | `UTF8` database encoding | run a mojibake audit before and after; 50-row sample per text column |
| `int(11)` PK | `bigint GENERATED ALWAYS AS IDENTITY` | preserve original ids; reset sequence after load |
| `char(1) '0'/'1'` flags | `boolean NOT NULL DEFAULT false` | 30 `p_*` flags remain in `permisos`, not normalised into roles |
| `ENUM(...)` | `varchar` + `CHECK` | easier to evolve than PG enums |
| `'0000-00-00 00:00:00'` (400) | `NULL` | every substitution written to `db/quarantine/zero-dates.tsv` for review |
| `timestamp … ON UPDATE CURRENT_TIMESTAMP` (52) | `timestamptz DEFAULT now()` | update-on-write is Eloquent's job, not a trigger |
| `MyISAM` | MVCC/InnoDB semantics | `competencias`, `documento`, `productos_servicios` were non-transactional; audit for lost-write patterns |
| no FKs | FKs added after load | inferred from code usage, reviewed table by table; orphans quarantined, not silently dropped |

**ETL is deterministic and re-runnable.** `tools/phase1/etl` (to be built) parses the dump, emits normalised CSV, loads with `COPY`, then runs reconciliation. Re-running on the same dump must produce identical checksums.

**Quarantine instead of coercion.** Any row that cannot be converted without a judgement call goes to a quarantine report; the load proceeds only after the list is reviewed. No undocumented data transformation is permitted (B0-42 acceptance).

**Reconciliation gates** (must all pass before Phase 1 exit): row counts per kept table, column checksums on the six matrix tables, zero blocking orphans, no encoding artifacts, 10 production users authenticate against migrated hashes, golden-master matrix outputs unchanged.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Use the dump as the schema, imported into PG by a converter | No evolution path, no review, repeats the legacy state |
| `pgloader` end-to-end | Good tool, but it cannot decide dispositions or add FKs; only useful for the data leg after the schema exists |
| Keep MySQL | The migration target is PostgreSQL; MySQL-specific types and `ON UPDATE` semantics would leak into the domain |
| Normalise `permisos` flags into roles/permissions tables now | The flag matrix is the product's contract; changing it during the data migration would break parity without benefit |

## Consequences

- Every schema change is reviewable in git and testable with `migrate:fresh` (already green on PG16 in Phase 0).
- The 27 dead + 11 unresolved tables are archived to a cold dump, not migrated; `auditoria` (2,171 rows) requires owner confirmation first.
- Historical ids are preserved, so legacy URLs and cross-references continue to work during the parallel run.
