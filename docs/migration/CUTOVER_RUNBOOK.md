# Cutover Runbook (Draft — Preparation Only)

| Field | Value |
|---|---|
| Status | **Draft — technical preparation only; no cutover is authorized (D-08 open, G-EVID)** |
| Date | 2026-12-11 |
| Scope | Technical preparation of the production cutover sequence: preconditions, freeze, writer-epoch switch, verification, and rollback triggers, referencing the existing drill specification |
| Related | `constitution.md` §8 (cutover/rollback), `G-EVID`, `D-08`; `BACKUP_ROLLBACK_SPEC.md`; `MIGRATION_PLAN.md` §3.8.1, §5.2; `OBSERVABILITY_SPEC.md`; `CI_GATES.md` |
| Authorised actions | Documentation and local/CI verification only. **No production access, no production load, no cutover execution.** |

> **No production execution.** This runbook is a technical preparation artifact. Every step that touches production requires the D-08 decision (hosting, RPO/RTO, retention, on-call) and the G-EVID production-load authorization recorded in `constitution.md` §10 before it may be executed.

> **No PII or secrets.** This document contains no real rows, names, salaries, credentials, or connection strings. All examples are synthetic placeholders (A-002).

## 1. Preconditions (all must be true before cutover week)

| # | Condition | Evidence source | Status |
|---|---|---|---|
| 1 | All slices' backend units Done; no open formula gates (D-04/D-05) | `TASK_BACKLOG.md` | Partial — Slice 4/5 backend in progress |
| 2 | Production hosting, RPO/RTO, retention decided | `D-08` | **Open — blocker** |
| 3 | Monthly budget ceiling and on-call operator named | `OPS-10` (D-08) | **Open — blocker** |
| 4 | Production ETL load authorized | `G-EVID` | **Open — blocker** |
| 5 | Backup/restore drill passed against production-sized synthetic dataset | `BACKUP_ROLLBACK_SPEC.md` | Local/CI subset done |
| 6 | Authenticated axe green in CI | `frontend-browser.yml` | Provisioning merged (PostgreSQL service + migrations + synthetic seed tool + no-skip guard); first green run pending the repository secrets `BPLABORAL_A11Y_AUTH_EMAIL` / `BPLABORAL_A11Y_AUTH_PASSWORD` (synthetic-only values) |
| 7 | Legacy writer ownership map and writer-epoch lease procedure signed | `MIGRATION_PLAN.md` §3.8.1 | Done (spec) |
| 8 | Rollback triggers and decision owner named | This runbook §5 | Draft — owner sign-off pending |

## 2. Cutover sequence (to be executed only after §1 is green)

1. **Freeze (T-24h).** Freeze schema migrations and ETL merges; announce the freeze window; verify the latest migration set applies cleanly on a production-shaped synthetic clone.
2. **Pre-cutover backup (T-2h).** Full backup + verified restore into an isolated instance; record checksums and row counts per table (synthetic data only until G-EVID).
3. **Writer-epoch switch (T-0).** Flip the writer epoch/lease per module using the ownership map; enforce no-dual-write; legacy writer becomes read-only.
4. **Smoke verification (T+15m).** Run the synthetic smoke suite (login, one write per migrated module, one read per module); verify `xmin` concurrency behavior under the production connection pool.
5. **Observability check (T+1h).** Confirm dashboards, error budgets, and quarantine monitors per `OBSERVABILITY_SPEC.md`; quarantine growth must be zero for reference tenants 83/0/1.
6. **Stabilization (T+24h/T+72h).** Hold windows with explicit go/no-go checkpoints; any rollback trigger fires the §4 procedure.

## 3. Verification gates during cutover

- Row-count and checksum reconciliation per table (synthetic expectations until production load is authorized).
- Zero cross-tenant reads in audit sampling (tenant 83/0/1 remain admin-only reference/test data, A-003).
- ETL staging/quarantine invariants: every batch idempotent by SHA-256 replay; quarantine reasons machine-readable; no live writes from import pipelines without the authorized merge step.
- Accessibility smoke (public + authenticated) on the production build.

## 4. Rollback triggers and procedure

**Triggers (any one is sufficient):**

- Data integrity violation detected in verification (checksum/row-count mismatch beyond tolerance).
- Cross-tenant read or write observed in production.
- Quarantine growth above the agreed threshold within the stabilization window.
- Application error rate above the agreed SLO for more than 15 minutes.

**Procedure (summary; full detail in `BACKUP_ROLLBACK_SPEC.md`):**

1. Revert the writer epoch to the legacy writer for the affected modules (module-level rollback, not all-or-nothing).
2. Restore database state from the pre-cutover snapshot; reconcile the post-switch delta per the manifest.
3. Restore files from the manifest (IDs, sizes, hashes — never client filenames).
4. Re-run verification gates; record the incident and the rollback evidence for the owner.

## 5. Open items before this runbook can be finalized

- D-08 decision set (hosting, RPO/RTO, retention, restore targets).
- OPS-10 budget ceiling and on-call operator.
- G-EVID production-load authorization.
- Owner sign-off of the rollback triggers and stabilization windows.

## 6. OPS-10 open owner inputs (D-08, recorded 2026-12-11)

OPS-10 is partially approved (D-08, 2026-12-10): the jurisdiction is approved as
Venezuela / LOTTT. The two remaining inputs are owner decisions and are **not** recorded
anywhere in this repository; they must be supplied by the product owner (Alex Campos
Velazquez) and then written into `constitution.md` §10/§12.4 (D-08) by the owner. Until
then they remain open and do not block development or Slice 2 (constitution §10 binding
rule), but they do block cutover finalization.

| Field | Status | What the owner must confirm | Where it will be recorded |
|---|---|---|---|
| Monthly budget ceiling | **Open — owner input pending** | The maximum monthly spend (infrastructure + on-call retainer) accepted for production hosting under OPS-1…OPS-5. No figure exists in any repository document; this runbook deliberately does not propose one. | `constitution.md` §10 D-08 row (owner edit) and this runbook §1 precondition 3 |
| On-call / break-glass operator | **Open — owner input pending** | The named person (and backup) holding the break-glass production credential envelope, with the escalation window. No name is recorded anywhere; the credential envelope itself stays in approved secret storage, never in the repository. | `constitution.md` §10 D-08 row (owner edit), `ENVIRONMENT_MATRIX.md` operator column, and this runbook §1 precondition 3 |

## 7. Separate application and database/data rollback plans (D-08, G-EVID)

Per constitution §8 and the G-EVID acceptance, application rollback and database/data
rollback are **separate plans with separate preconditions**; neither substitutes the other.

| Plan | Scope | Preconditions (all must be green before cutover week) | Trigger evidence | Reference |
|---|---|---|---|---|
| Application rollback | Writer-epoch flip back to the legacy writer for the affected modules; redeploy of the previous application revision | Writer-ownership map signed (done, spec); previous deployment artifact retained and restorable; feature flags/lease procedure exercised in the drill | Error-rate SLO breach, integrity violation observed at the application layer | `BACKUP_ROLLBACK_SPEC.md` §application |
| Database/data rollback | Restore of the pre-cutover snapshot plus reconciliation of the post-switch delta (writes and files created after the switch) | Pre-cutover backup with verified restore (checksums + row counts per table); post-switch delta manifest; restoration drill passed on a production-sized synthetic dataset | Checksum/row-count mismatch beyond tolerance, cross-tenant read/write, quarantine growth | `BACKUP_ROLLBACK_SPEC.md` §database; `scripts/backup_restore_drill.py` evidence |

Both plans share the same rollback triggers (§4) but are executed independently: an
application rollback must not imply a database restore, and a database restore must be
followed by the file-manifest reconciliation before traffic resumes. No step of either
plan may run against production until the D-08 and G-EVID gates recorded in
`constitution.md` §10 are approved.
