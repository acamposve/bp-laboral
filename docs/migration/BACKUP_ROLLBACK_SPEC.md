# Backup, Restore, and Rollback Drill Specification (T0-14 Preparation)

| Field | Value |
|---|---|
| Status | **Local drill implemented and executed (2026-12-06); production objectives decided 2026-12-12 and recorded in the constitution by A-005 (2026-12-13) (D-08: RPO 15 days, RTO/SLA 4 hours, retention 7 days, DigitalOcean droplet)** |
| Date | 2026-12-05 |
| Scope | Application rollback, database/data rollback, file rollback, post-switch writes, no-dual-write enforcement, verification, and local/staging drills |
| Related | `constitution.md` §12.4 and A-005, `:97`, `:100`, `:142-147`; `MIGRATION_PLAN.md` §3.8.1, §5.2, §6.4; `TASK_BACKLOG.md` T0-14 |
| Gate status | T0-14 **unblocked for its objectives** (D-08 approved 2026-12-10, operating values recorded 2026-12-12 in `CUTOVER_RUNBOOK.md` §6 and in `constitution.md` §12.4 by A-005, 2026-12-13); G-NET resolved (ADR 0002, SDK `11.0.100` / `net10.0`); D-01 remains open for schema/ETL |
| Changes authorised | Local/CI synthetic drill script and test-only harness; no production data, backups, secrets, schema, or legacy evidence |

> **No destructive production action.** This specification authorises local/CI drills against synthetic data only. No production backup, restore, migration, cutover, or rollback is authorised. Staging drills require explicit approval and isolated resources.

> **No PII or secrets.** This document contains no real rows, names, documents, salaries, passwords, keys, connection strings, backup locations, or credentials. Checksums are described as methods, not production values.

> **D-01 is open; D-08 is decided.** The production objectives are now owner-approved — DigitalOcean droplet, backup every 15 days (RPO 15 days), RTO/SLA 4 hours, 7-day retention — and are recorded in `CUTOVER_RUNBOOK.md` §6 and in `constitution.md` §12.4 by A-005 (2026-12-13). The production-load/cutover authorization remains open. Schema/ETL disposition (D-01) is still open, so no placeholder in this document becomes a production value because of that approval.

## 1. Approved production objectives (D-08, 2026-12-12; constitution A-005, 2026-12-13)

| Objective | Approved value | Operational consequence |
|---|---|---|
| Hosting | DigitalOcean Droplet (single instance) | Rollback is "restore on the same droplet"; no managed failover or warm standby |
| Backup cadence / RPO | Every **15 days** | Up to 15 days of writes can be lost; the 4-hour RTO restores the *system*, not that data |
| RTO / service SLA | **4 hours** | Restore must be rehearsed against a production-sized synthetic dataset |
| Backup retention | **7 days** | At most **one** retained backup under a 15-day cadence, leaving up to **eight days with no retained backup**; the newest backup must be verified before it is needed |
| Budget ceiling | **USD 20/month** | Rules out managed replication and a second region (OPS-10) |
| On-call / break-glass operator | **Alex Campos Velazquez** | Sole holder of the break-glass envelope; every restore described here is executed by that operator, and the credential stays in approved secret storage — never in this repository |

These values are recorded in `CUTOVER_RUNBOOK.md` §6 and in `constitution.md` §12.4 by A-005
(2026-12-13); the production-load/cutover authorization is still open, so none of them authorizes a
production backup or restore. A-005 also marks OPS-2/3/4 (managed database, Blob storage and Key
Vault) as superseded in effect; no replacement service is authorized by this specification.

## 2. Purpose and non-goals

**Purpose:** define separate, testable procedures for rolling back the application and rolling back database/data/file state, including post-switch writes, checksum/row-count verification, no-dual-write enforcement, and safe drill rules.

**Non-goals:**

- Not a production runbook. It does not authorise production access or destructive tests.
- Not a schema migration design; D-01 remains open.
- Not a re-negotiation of the approved objectives; RPO 15 days / RTO 4 hours / retention 7 days are owner decisions (D-08, 2026-12-12).
- Not a backup-vendor or storage selection; the approved hosting is a single DigitalOcean droplet (§1), and no additional provider is contracted.
- Not a data-repair or ETL procedure; D-01/D-04/D-05 remain open.
- Not a claim that legacy or target rollback has been exercised in production.

## 3. Definitions

| Term | Meaning |
|---|---|
| **Application rollback** | Redeploy the previous application artifact/configuration and restore service behavior without restoring the database, where schema/data remain compatible. |
| **Database/data rollback** | Restore database state from a pre-cutover snapshot/backup or point-in-time recovery, then reconcile post-switch writes. |
| **File/object rollback** | Restore or reconcile uploaded/generated files using a manifest of file IDs, sizes, and hashes; never rely on client filenames. |
| **Module rollback** | Return one domain resource to the legacy writer while other resources stay on the new writer, under the ownership rules in `MIGRATION_PLAN.md` §3.8.1. |
| **Writer epoch/lease** | A monotonic ownership marker that permits exactly one authoritative writer for a resource at a time. |
| **Post-switch delta** | Writes/files created after the cutover instant that are not present in the pre-cutover backup. |

## 4. Principles

1. **Application and data rollback are separate plans.** One may be possible without the other; never assume a redeploy restores data.
2. **One authoritative writer per resource.** Disable the old writer before enabling the new one; reverse deliberately on rollback. No silent dual writes.
3. **No data loss by assumption.** Post-switch writes/files must be reconciled, replayed, or explicitly accepted by the owner with evidence. Never silently discard.
4. **Restore to an isolated target first.** Verify counts/checksums before switching production traffic.
5. **Exercised, not theoretical.** A rollback is not accepted until a local/staging drill has been run and timed.
6. **Evidence over assertion.** Record artifact versions, backup identity, counts, checksums, durations, anomalies, approvals, and operator.
7. **No secrets/PII in drill artifacts.** Use synthetic data; redact logs; never copy production rows into drill reports.
8. **Fail safe.** If ownership, backup integrity, or post-switch delta cannot be proven, stop and escalate rather than guess.

## 5. Backup inputs and preconditions

| Input | Requirement | Gate/status |
|---|---|---|
| Application artifact | Immutable version/image/digest of the currently deployed and previous version | G-NET resolved (ADR 0002); produced by the target .NET application |
| Configuration snapshot | Non-secret configuration versions; secret references (never values) | T0-11; D-08 |
| Database backup | Pre-cutover full backup. **No WAL/PITR is contracted** under the approved USD 20/month ceiling and the 7-day retention, so the target restore window is "the newest backup" (§1, §12) | D-01, D-08 (2026-12-12) |
| Schema version | Exact migration/version identifier; target and previous compatibility matrix | D-01 |
| Data baseline | Per-table row counts, PK ranges, deterministic checksums, sequence values, schema fingerprint | D-01 |
| File manifest | File IDs, sizes, hashes, tenant refs, storage locations (no client filenames) | D-01/D-08 |
| Writer ownership state | Current authoritative writer and writer epoch/lease per resource | Plan §3.8.1; D-06 for shared catalog |
| Approvals | Change/rollback owner, window, communication, maintenance plan | D-08 |

**Rules:**

- Backups are encrypted at rest and in transit; access is least-privilege and audited.
- Backup credentials and locations are secret references, never values in this or any artifact.
- A backup is not accepted until a restore verification has passed on an isolated target.
- The 2024 dump is evidence, not a production backup; it must not be used for production restore.

## 6. Application rollback procedure (separate from data)

### 5.1 Preconditions

- Previous application artifact is retained and deployable.
- Database schema is backward-compatible with the previous version (expand/contract migration), or the procedure explicitly includes a database restore.
- Feature flags can disable new writers/read paths without redeploying.
- Sessions/security stamps can be invalidated; caches/background jobs can be paused.
- One authoritative writer per resource is known and can be reversed.

### 5.2 Procedure (proposed)

1. **Declare incident/change:** record reason, correlation ID, scope, owner, and rollback decision.
2. **Stop new writes:** disable the `.NET` writer via feature flag/deployment; set affected resources read-only.
3. **Drain background work:** pause queues/jobs; allow in-flight transactions to complete or fail closed; record in-flight IDs.
4. **Invalidate sessions/security stamps:** force reauthentication where required.
5. **Deploy previous artifact/configuration:** immutable version; no schema change unless the plan explicitly includes one.
6. **Restore writer ownership:** re-enable the legacy writer for the affected resource; keep the `.NET` writer disabled.
7. **Verify:** health/readiness, authentication, read paths, one authorized write per resource, no dual-writer signals.
8. **Communicate and record:** artifact versions, timings, errors, post-switch delta handling, and follow-up.

### 5.3 Constraints

- Application rollback must not silently drop columns/tables added by a newer schema; use expand/contract or restore data.
- A previous application version must not read data whose semantics changed without an approved compatibility plan.
- Caches must be invalidated or versioned; stale authorization/tenant data is a security risk.
- Background jobs must be idempotent and safe to pause/resume.
- No rollback by re-enabling the legacy writer while the `.NET` writer remains active.

## 7. Database/data rollback procedure (separate from application)

### 6.1 Preconditions

- Verified pre-cutover backup and restore procedure exist.
- A restore target (isolated instance) is available with sufficient capacity.
- Schema/ETL disposition (D-01) and data classification are known.
- Post-switch delta capture is active (audit/outbox/change log or equivalent) before cutover.
- Writer ownership is frozen; no writes during the restore window.

### 6.2 Procedure (proposed)

1. **Freeze writers:** disable legacy and `.NET` writers for affected resources; confirm writer epoch/lease.
2. **Capture delta:** snapshot post-switch write identifiers/files (IDs, timestamps, operation types) without exposing PII.
3. **Restore to isolated target:** restore the pre-cutover full backup to a new database; no PITR step exists because none is contracted (§12). Never overwrite production.
4. **Verify restore:** counts, checksums, sequences, schema fingerprint, constraints, encoding, zero-date substitutions, orphan checks.
5. **Reconcile delta:** decide with the owner: replay, forward-fix, accept loss with explicit approval, or extend cutover. Never silent discard.
6. **Switch connection:** point the application to the restored target only after verification and approval.
7. **Re-enable one writer:** legacy or `.NET`, never both; record epoch/lease.
8. **Validate:** health/readiness, authentication, tenant isolation, representative reads/writes, report checksums.
9. **Record:** backup ID, restore duration, counts/checksums, delta disposition, approvers, anomalies.

### 6.3 Post-switch writes and files

- **Writes:** every post-switch write must be attributable to an ID/operation/time; if restoring, it is either replayed, forward-fixed, or explicitly accepted as lost with owner sign-off.
- **Files:** new files after cutover are tracked by file ID/size/hash. A database restore does not delete them; the application must tolerate orphaned/new files or reconcile them explicitly.
- **Audit:** post-switch security events are preserved separately from the restored database where possible; do not lose evidence by restoring over it.
- **No silent loss:** any data/file discard is recorded with rationale, scope, owner, and compensating action.

## 8. No-dual-write enforcement

| Control | Requirement |
|---|---|
| Ownership registry | Per resource, record authoritative writer (`Legacy`/`.NET`), writer epoch/lease, and timestamp |
| Single-writer gate | The writer must acquire a valid lease/epoch; stale or duplicate writers fail closed |
| Old-writer shutdown | Legacy write routes/flags disabled before `.NET` writer is enabled; verify with a write probe |
| New-writer enablement | Enable `.NET` writes only after cutover preconditions and verification; monitor duplicate-write signals |
| Rollback reversal | Disable `.NET` writer, confirm lease released/expired, then enable legacy writer; never overlap |
| Shared catalog `83` | Extra care: read-only/shared rows; mutation policy blocked by D-06; no dual mutation |
| Detection | Audit/outbox/lease conflict alerts; a duplicate writer is a Sev-1 and fails closed |
| Evidence | Ownership transition record with actor, time, resource, epoch, and verification result |

## 9. Restore verification: counts, checksums, and constraints

### 8.1 Baseline captured before cutover

For each migrated table:

- row count;
- primary-key minimum/maximum and sequence value;
- deterministic checksum over stable, non-PII columns (for example IDs, statuses, codes, timestamps; exclude names, documents, emails, salaries, free text);
- schema fingerprint/migration version;
- constraint/index presence;
- encoding/collation and zero-date substitution counts;
- orphan/ambiguous reference counts.

### 8.2 Verification after restore

- Exact row counts per table and total.
- Checksums match the baseline within the approved method; any mismatch is investigated, not waived.
- Identity sequences are beyond the maximum imported/restored ID.
- Primary keys/unique constraints valid; foreign-key/orphan reports match the approved baseline.
- Schema fingerprint/migration version matches the intended target.
- Encoding and zero-date substitution reports match.
- Representative tenant-scoped reads/writes pass in isolation; no cross-tenant leakage.
- File manifest counts/sizes/hashes match; no missing/orphaned files without a decision.

### 8.3 Checksum safety

- Checksums are computed over non-PII columns only; do not export row values.
- Do not include names, documents, emails, salaries, free text, tokens, or keys in checksum input.
- Store only aggregate checksums, counts, and version identifiers in drill reports.
- If a checksum requires a PII column to detect corruption, use an approved keyed hash and record only the aggregate; never print the input.

## 10. Drill rules by environment

| Environment | Allowed drill | Data | Prohibited |
|---|---|---|---|
| **Local (Aspire)** | Full backup/restore into fresh local PostgreSQL; application rollback rehearsal; checksum verification; timed | Synthetic only | Production data/secrets; destructive host actions; exposing ports publicly |
| **CI** | Automated ephemeral backup/restore test; migration/rollback compatibility; checksum/row-count assertions | Synthetic fixtures | Persistent state; production access; real credentials |
| **Staging** | Approved restore/rollback rehearsal on isolated staging resources; UAT; timed RTO measurement | Synthetic or owner-approved sanitized data; no unapproved PII | Production writes; shared production secrets; destructive production actions |
| **Production** | Only after the cutover approval (D-08 is decided and recorded in the constitution by A-005; the production-load authorization is not); controlled runbook with backups, maintenance, observers, rollback criteria | Real data under approved policy | Unapproved destructive test; drill without backup/approval; dual writers |

### 9.1 Local drill checklist

1. Seed synthetic database with fixed scenario.
2. Capture baseline counts/checksums/sequences.
3. Take backup; record duration/size (no location secrets).
4. Restore to a fresh database; verify counts/checksums/sequences/constraints.
5. Deploy previous application artifact (or simulated flag); verify reads/auth/health.
6. Re-enable one writer; attempt duplicate writer and confirm rejection.
7. Record results and anomalies; no production data.

### 9.2 Staging drill checklist

- Approved window/owner/observers; isolated staging target.
- Baseline/backup/restore verification as above.
- Application rollback and data rollback rehearsed separately, then together.
- Post-switch delta simulation with synthetic rows/files; reconcile/replay/accept decision.
- Measure actual restore time and compare to **D-08** RPO/RTO placeholder; do not claim compliance.
- No production resource touched; no production credentials.

### 9.3 Production drill prohibition

Until the cutover gate (G-EVID; D-08 is decided) is approved, no production restore, failover, destructive test, or dual-write experiment is authorised. A production rollback is an incident/change procedure, not a drill.

## 11. Scenario matrix

| Scenario | Application rollback | Data rollback | Post-switch writes | Files | Primary risk |
|---|---|---|---|---|---|
| Bad deployment, schema compatible | Yes | Not required | Preserved | Preserved | stale cache/session |
| Bad migration/data corruption | Previous artifact only if compatible | Restore + delta reconciliation | Replay/accept with owner | Manifest reconcile | data loss |
| Tenant isolation defect | Yes/disable writes | Maybe | Preserve/audit | Preserve | cross-tenant exposure |
| Dual-writer detection | Disable one writer immediately | Verify no divergence | Audit/outbox reconcile | Manifest | conflicting writes |
| File storage failure | App rollback | Maybe | Preserve | Restore/reconcile | orphan/missing files |
| Partial module failure | Module flag/previous artifact | Module tables only if safe | Preserve/audit | Preserve | cross-module inconsistency |

## 12. RPO/RTO and retention values in the drill scripts (D-08 decided; constitution A-005)

| Item | Status | Value the drill must use |
|---|---|---|
| Recovery point objective (RPO) | **Decided 2026-12-12; constitution A-005** | 15 days — the drill must show that losing the last 15 days is the stated, accepted exposure |
| Recovery time objective (RTO) | **Decided 2026-12-12; constitution A-005** | 4 hours from incident declaration to restored service |
| Backup frequency / retention | **Decided 2026-12-12; constitution A-005** | A backup every 15 days, retaining **7 days** — so the drill restores the newest backup, which is the only one that will exist at runtime |
| PITR window | **Not approved** | No point-in-time recovery is contracted under the USD 20/month ceiling; the drill must not assume one |
| Restore target capacity | **Open — derived at first drill** | Measured on the droplet during the drill; no figure exists in this repository yet |
| Drill cadence | **Open — owner calendar** | The operator named in §1 schedules it; the runbook requires one before cutover week |

The RPO, RTO and retention figures are owner decisions; the remaining two rows are measured or
scheduled by the operator, not invented here. No measured time is a commitment until a staging drill
records actual results.

## 13. Required verification for T0-14

- PostgreSQL integration: backup/restore into a fresh database; counts/checksums/sequences/constraints match.
- Application rollback rehearsal with previous artifact (or simulated version flag) and schema compatibility check.
- Data rollback rehearsal with post-switch synthetic delta; replay/accept decision recorded.
- No-dual-write test: second writer rejected; writer epoch/lease verified.
- File manifest reconciliation: counts/sizes/hashes; orphan/missing cases.
- Health/readiness and tenant-scoped read/write smoke after restore.
- Secret/PII scan of drill logs/reports; no values.
- Timed local/staging drill results recorded against D-08 placeholders.

## 12.1 Local drill result (2026-12-06)

- Image: `postgres:18.6`; two ephemeral containers; no host port, volume, production data, or credentials.
- Synthetic `drill.records`: 5 rows before backup; row count and non-PII MD5 checksum matched after restore.
- Backup: **0.366 s**; restore: **0.320 s**.
- One post-switch synthetic row was inserted after backup; restore returned to 5 rows, so the delta was detected and **not replayed**. Disposition requires owner decision; no silent loss.
- Test-only writer-lease, file-manifest (missing/changed/orphan), and post-switch-delta harnesses pass (3/3).
- No RPO/RTO/retention claim beyond the approved figures in §1 (RPO 15 days, RTO 4 hours, retention 7 days) and §12.

## 14. Implementation boundary

T0-14 local execution is delivered by `scripts/backup_restore_drill.py` and `tests/Bplaboral.TestHarness/Operations/RollbackDrillHarness.cs`. It creates no production backup job or schema. Production objectives remain **Blocked (D-08)**; G-NET is resolved by ADR 0002.

## 15. Evidence

- `constitution.md:97` (deterministic/idempotent ETL, restoration drill), `:100` (no production writes without authorization), `:142-147` (one writer, rollback exercised, separate app/data plans).
- `MIGRATION_PLAN.md` §3.8.1 (writer/cutover ownership), §5.2 (ETL protocol), §6.4 (allowed progress).
- `TASK_BACKLOG.md` T0-14 (drill), T0-06 (EF/PostgreSQL baseline), T3-14/T4-07/T5-10 (legacy ETL), T1-15 (legacy ETL).
- `ENVIRONMENT_MATRIX.md` for environment boundaries/secret custody.
