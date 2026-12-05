# ADR 0005 — Cutover, authoritative writers and rollback

**Status:** Accepted · 2026-12-02

## Context

Both applications share one PostgreSQL database during the transition. The legacy app writes with its own SQL; the new app writes through Eloquent. If both can write the same table, silent divergence is guaranteed. The product is payroll-adjacent: a wrong number is worse than a late one.

## Decision

**Exactly one authoritative writer per table at any point in time.** Ownership moves table-by-table (module-by-module), never halfway through a module.

| Stage | Writer for ported tables | Writer for unported tables |
|---|---|---|
| Phase 0–1 | legacy (unchanged) | legacy |
| Phase 2–4 | legacy | legacy |
| Phase 5 | Laravel for ported modules, legacy for the rest | legacy |
| Phase 6 | Laravel | legacy |
| Phase 7 (after cutover) | Laravel only | — (legacy read-only) |

**Routing.** Reverse proxy dispatches each module prefix to Laravel or the legacy PHP app. Routing is per tenant via a feature flag (`empresas.modern_modules` JSONB), so a rollout can be reverted for one customer in seconds without a deploy.

**Reads.** During parallel run the legacy app reads the same database it writes; no read replication, no dual-write. If a legacy screen must read data written by Laravel, that table's ownership has already moved — which is exactly the case we forbid.

**Cycles are not allowed to overlap:** a module cannot be "half ported" while another module depends on its tables being written by both. Dependencies are taken in the order `catalogs → departamentos/escalas → cargos → matrices → accounts`.

## Rollback

| Trigger | Action | Time budget |
|---|---|---|
| Parity mismatch on a matrix page | flip that tenant's flag back to legacy | < 5 min |
| Data error traceable to a Laravel write | flip flag, replay the affected writes from the audit log | < 30 min |
| Database migration defect | restore last logical backup (nightly + pre-cutover), redeploy previous image | < 2 h |
| Legacy decommission already done | restore legacy archive + DB snapshot; legacy reads only (it will fail on writes it expects) | < 4 h |

Rollback drills are rehearsed in staging before Phase 7 (task M7-04 / backlog Phase 7).

## Consequences

- Sequence creation and id collisions: Laravel must not reuse ids the legacy app has already handed out; every loaded table resets its sequence to `max(id)` during ETL.
- The feature flag is the only allowed way to change routing — no manual proxy edits.
- Decommissioning legacy requires a final read-only window so that any forgotten writer is detected (403/500 on write) rather than silently diverging.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Dual-write for a transition period | Two writers produce silent divergence and no reconciliation path |
| Big-bang cutover | The product has no tests today; a single switch has no rollback |
| Database views to bridge schemas | Hides ownership; makes the legacy app work against a schema it does not own |
