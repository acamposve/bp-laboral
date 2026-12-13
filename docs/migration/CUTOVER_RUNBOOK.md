# Cutover Runbook (Draft — Preparation Only)

| Field | Value |
|---|---|
| Status | **Draft — technical preparation only; D-08/OPS-10 parameters resolved 2026-12-12 and recorded in `constitution.md` §12.4 by A-005 (2026-12-13); no cutover is authorized (production-load authorization open)** |
| Date | 2026-12-11 (D-08/OPS-10 values recorded 2026-12-12 in F10; constitution amendment A-005 recorded 2026-12-13) |
| Scope | Technical preparation of the production cutover sequence: preconditions, freeze, writer-epoch switch, verification, and rollback triggers, referencing the existing drill specification |
| Related | `constitution.md` §8 (cutover/rollback), §12.4 and A-005, `G-EVID`, `D-08`; `BACKUP_ROLLBACK_SPEC.md`; `MIGRATION_PLAN.md` §3.8.1, §5.2; `OBSERVABILITY_SPEC.md`; `CI_GATES.md` |
| Authorised actions | Documentation and local/CI verification only. **No production access, no production load, no cutover execution.** |

> **No production execution.** This runbook is a technical preparation artifact. The operating parameters are now decided (D-08/OPS-10, §6: DigitalOcean droplet, USD 20/month ceiling, on-call operator named, 15-day RPO, 4-hour RTO/SLA, 7-day retention), but every step that touches production additionally requires the **production-load/cutover authorization**, which is still open (the `G-EVID` evidence pack itself is resolved; the authorization is the separate gate clarified by A-005). Nothing in this document authorizes a production run, a data load, or any read/write of `Legacy/`.

> **No PII or secrets.** This document contains no real rows, names, salaries, credentials, or connection strings. All examples are synthetic placeholders (A-002).

## 1. Preconditions (all must be true before cutover week)

| # | Condition | Evidence source | Status |
|---|---|---|---|
| 1 | All slices' backend units Done; no open formula gates (D-04/D-05) | `TASK_BACKLOG.md` | Partial — Slice 4/5 backend in progress |
| 2 | Production hosting, RPO/RTO, retention decided | `D-08` | **Resolved 2026-12-12; constitution A-005 2026-12-13** — DigitalOcean droplet; RPO 15 days; RTO/SLA 4 hours; retention 7 days (§6) |
| 3 | Monthly budget ceiling and on-call operator named | `OPS-10` (D-08) | **Resolved 2026-12-12; constitution A-005 2026-12-13** — USD 20/month ceiling; on-call/break-glass: Alex Campos Velazquez (§6) |
| 4 | Production ETL load authorized | `G-EVID` (production-load authorization) | **Open — blocker** (the evidence pack is resolved; the load/cutover authorization is not) |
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

- ~~D-08 decision set (hosting, RPO/RTO, retention, restore targets)~~ — **resolved 2026-12-12; constitution A-005 2026-12-13**, see §6.
- ~~OPS-10 budget ceiling and on-call operator~~ — **resolved 2026-12-12; constitution A-005 2026-12-13**, see §6.
- Production-load/cutover authorization (the G-EVID evidence pack is resolved; the authorization is the separate gate).
- **OPS-2/3/4 re-decision** (database, document storage and secrets/Data Protection under the single-droplet OPS-1 decision). A-005 marks the 2026-12-10 Azure choices superseded in effect; no replacement is authorized yet.
- Owner sign-off of the rollback triggers and stabilization windows.

## 6. OPS-10 / D-08 owner inputs — **resolved in F10 (2026-12-12), recorded in the constitution by A-005 (2026-12-13)**

The product owner (Alex Campos Velazquez) supplied the operating parameters in F10. They are
recorded here as the approved values; the two that were open under OPS-10 are now closed. This
closes the *definition* gate only: **the production-load/cutover authorization remains open**, so no
production load, no cutover step and no read or write of `Legacy/` happens because of this table.

| Field | Approved value | Status |
|---|---|---|
| Production hosting | **DigitalOcean Droplet** (single droplet; no managed cluster, no additional infrastructure) | Resolved 2026-12-12; constitution A-005 |
| Monthly budget ceiling (OPS-10) | **USD 20 / month**, all-inclusive (droplet, backups, egress, monitoring). Any change needs a new owner decision | Resolved 2026-12-12; constitution A-005 |
| On-call / break-glass operator (OPS-10) | **Alex Campos Velazquez**, sole holder of the break-glass credential envelope | Resolved 2026-12-12; constitution A-005 |
| RPO (maximum acceptable data loss) | **15 days** — a backup is taken every 15 days | Resolved 2026-12-12; constitution A-005 |
| RTO / service SLA | **4 hours** from incident declaration to restored service | Resolved 2026-12-12; constitution A-005 |
| Backup retention | **7 days** of retained backups before rotation deletes them; no WAL/PITR contracted | Resolved 2026-12-12; constitution A-005 |

**Consequences that follow from these numbers (recorded so they are not rediscovered later):**

- The **RPO of 15 days is far wider than the 4-hour RTO**. A restore can therefore only meet the
  RTO for the *system*, not for the *data*: up to 15 days of writes may be unrecoverable. Any module
  whose data changes daily must either accept that exposure explicitly or shorten the backup
  interval before cutover; this runbook does not shorten it on its own.
- A **7-day retention** window with a **15-day cadence** means at most **one** retained backup
  exists, and after seven days there is an **eight-day window with no retained backup** before the
  next one is taken. There is no older generation to fall back to if the newest backup is corrupt.
  The restore drill must therefore verify the newest backup *before* it is needed, which is what
  `scripts/backup_restore_drill.py` does against synthetic data. This is the accepted exposure of
  the owner-approved figures, not a recommendation to keep them.
- The **USD 20/month ceiling** rules out managed database failover, a second region and a warm
  standby, so the rollback story stays "restore from backup on the same droplet", consistent with
  §7 below.
- The break-glass envelope stays in approved secret storage; **no credential is written to this
  repository**, and this table records only the operator's name.

## 7. Separate application and database/data rollback plans (D-08, production-load authorization)

Per constitution §8 and the G-EVID evidence acceptance, application rollback and database/data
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
