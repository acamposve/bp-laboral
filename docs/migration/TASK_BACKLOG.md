# BPlaboral — Vertical-Slice Task Backlog

| Field | Value |
|---|---|
| Status | **Engineering migration closed through F11; backlog reconciled 2026-12-12, scope closed by G-01…G-08 and T3-10/T3-11/T3-12/T3-13/T3-15/T4-08/T5-11 delivered 2026-12-13 (39 Done / 41 Delivered / 0 ready / 4 deferred / 6 acceptance-production). Slice acceptance, production ETL and cutover remain open; remediation 2026-12-13 resolved nine audit findings (35 migrations; 36 total after H-07, no unit re-scored, no gate closed); governance amendment A-005 (2026-12-13) records OPS-1/6/7/10 and resolves H-06/M-15; benefits by level (H-07/G-02) delivered 2026-12-13 for the level axis (T4-01/T4-04), with the independent catalog T4-02 still deferred; UI migrated to MUI 9.6.0 + Emotion pastel light theme under A-006 (2026-12-14), presentation-only, no unit re-scored and no slice acceptance; governance amendment A-007 (2026-12-15) approved a disposable client test publication environment and amendment A-008 (2026-12-15) superseded its host to a DigitalOcean Droplet (synthetic data only, fixed window with teardown, operator Alex Campos Velazquez; deployment workflow implemented, never executed) — H-03/G-EVID, production OPS-2/3/4, T4-02 and slice acceptances remain open** |
| Version | 0.62 |
| Date | 2026-12-15 |
| Companion plan | [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md) |
| Audit record | [`AUDIT_2026-12-06.md`](./AUDIT_2026-12-06.md); remediation audit [`AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md) |
| Persistence baseline | [`PERSISTENCE_BASELINE.md`](./PERSISTENCE_BASELINE.md) |
| Governing document | [`constitution.md`](../../constitution.md) (amendments A-001…A-008); ADRs [`0001`](../adr/0001-pin-dotnet-lts.md), [`0002`](../adr/0002-sdk-11-0-100-pin.md) and [`0003`](../adr/0003-frontend-react-stack.md) |
| Total tasks | **84** top-level (S0: 15, S1: 16, S2: 16, S3: 16, S4: 9, S5: 12), plus **6** child tasks from splits (T0-05b, T0-06a, T0-06b, T0-07a, T0-11b, T0-13b) = **90 units** |
| Changes made | 2026-12-15 (0.62): **Linode replaced by DigitalOcean Droplet for the test publication (A-008)** — the owner decided to abandon the Linode approach and standardize the client test publication on a **single disposable DigitalOcean Droplet**, aligning the test environment with the A-005 single-Droplet + local PostgreSQL shape while keeping it strictly separate from the production droplet. `constitution.md` gains amendment **A-008** (§11 row, §12.4 note, binding-rule paragraph) superseding the A-007 Linode host and carrying over the host-independent parameters; `LINODE_TEST_DEPLOYMENT_PLAN.md` and `.github/workflows/linode-test-deploy.yml` were **removed**; [`DO_DROPLET_TEST_DEPLOYMENT_PLAN.md`](./DO_DROPLET_TEST_DEPLOYMENT_PLAN.md) and `.github/workflows/do-droplet-test-deploy.yml` were created (`workflow_dispatch`-only, GitHub Environment `do-test`, secrets `DO_DEPLOY_SSH_KEY`/`DO_DEPLOY_KNOWN_HOSTS`/`DO_TEST_HOST`/`BPLABORAL_TEST_DB_CONNECTION`/`BPLABORAL_TEST_AUTH_EMAIL`/`BPLABORAL_TEST_AUTH_PASSWORD`, ref guard `main`/`v*`, Vite + `dotnet publish` + SPA-in-publish check + EF drift check, rsync, explicit `dotnet ef database update`, `SeedTool seed-a11y`, atomic symlink flip, `/alive` + SPA + CSP + `/api/v1/auth/sign-in` smoke checks, `rollback`/`teardown` actions). **No claim:** the workflow is code only and has never run; the Droplet is not provisioned; H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02 and every slice acceptance remain open; no unit is re-scored, no slice is accepted, no production load or cutover is authorized, and no `Legacy/` access occurs. 2026-12-15 (0.61): **Linode test deployment workflow implemented (A-007)** — `.github/workflows/linode-test-deploy.yml` added: `workflow_dispatch`-only (no push/schedule trigger), ref guard restricted to `main` / `v*` tags, GitHub Environment `linode-test` for all credentials (`LINODE_DEPLOY_SSH_KEY`, `LINODE_DEPLOY_KNOWN_HOSTS`, `LINODE_TEST_HOST`, `BPLABORAL_TEST_DB_CONNECTION`, `BPLABORAL_TEST_AUTH_EMAIL`/`PASSWORD` — synthetic-only values, masked, never printed), Vite + `dotnet publish` build with SPA-in-publish verification, migration drift check, explicit `dotnet ef database update` against the test DB, synthetic seed via `Bplaboral.SeedTool seed-a11y`, symlink-flip release activation with previous-release retention, `/alive` health check, SPA/CSP/authenticated-probe smoke checks, and `rollback`/`teardown` actions with a run summary. Plan items 8–9 (SPA publish integration, migration entrypoint, synthetic probe account) are confirmed and documented in `LINODE_TEST_DEPLOYMENT_PLAN.md` §5. **No claim:** the workflow is code only and has never run; the instance is not provisioned; H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02 and every slice acceptance remain open; no unit is re-scored, no slice is accepted, no production load or cutover is authorized, and no `Legacy/` access occurs. 2026-12-15 (0.60): **Governance amendment A-007 (Linode test publication)** — the owner approved a **client test publication environment**: a single disposable Linode instance with its own small budget ceiling (L-2), single-node local PostgreSQL (L-3), test-only stand-ins for the superseded OPS-2/3/4 (L-4: local DB / local filesystem / environment secrets + protected Data Protection key file outside the app directory), a fixed test window with teardown (L-5), restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance (L-6), and operator Alex Campos Velazquez; production hosting stays the A-005 DigitalOcean droplet (L-1). Deployment is planned from GitHub Actions (`workflow_dispatch`) with strictly synthetic data (A-002). Documentation-only change: `constitution.md` §11/§12.4, [`LINODE_TEST_DEPLOYMENT_PLAN.md`](./LINODE_TEST_DEPLOYMENT_PLAN.md) (section numbering fixed; approved parameters recorded), this backlog and the dashboard. **No claim:** H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02 and every slice acceptance remain open; no unit is re-scored, no slice is accepted, no production load or cutover is authorized, and no `Legacy/` access occurs. 2026-12-14 (0.59): **MUI pastel light UI (A-006)** — owner approved Option A: MUI 9.6.0 + Emotion 11.14.x + `@mui/icons-material` 9.6.0 and self-hosted Public Sans 5.3.1; Tailwind and the Atelier tokens/dark mode were removed; the shell, anonymous screens, dashboard and all application views use the single pastel light theme; the CSP allows `style-src 'self' 'unsafe-inline'` only for Emotion and the Web test asserts the remaining directives; a WCAG contrast test covers the palette; 121 frontend tests, 993 backend tests and 2 Playwright/axe accessibility tests pass (0 skipped); no task unit is re-scored, no slice is accepted and no production/cutover authorization is created. Details: [`UI_MIGRATION_PLAN.md`](./UI_MIGRATION_PLAN.md); [`ADR 0003`](../adr/0003-frontend-react-stack.md). 2026-12-13 (0.58): **Benefits by level delivered (H-07/G-02)** — tenant-scoped ordered organizational levels (`OrganizationalLevel`, T4-01), benefit-to-level assignments on the period-row model (`BenefitLevelAssignment`, T4-04), explicit Benefits.Read/Manage + CSRF + reference-tenant guards, a 36th additive migration (`AddBenefitLevels`), OpenAPI/TypeScript regeneration, a levels panel and per-benefit assignment UI with Vitest/axe coverage, and closed-period/inactive-level/cross-tenant rejection. T4-01 and T4-04 move to `Delivered` (acceptance pending T4-09); T4-02 (independent catalog) remains deferred. Counts: 39 Done / 41 Delivered / 10 open (0 ready, 4 deferred, 6 acceptance-production). 2026-12-13 (0.57): **Governance amendment A-005 (H-06/M-15)** — `constitution.md` now records the owner-approved production parameters: OPS-1 single DigitalOcean droplet with a USD 20/month all-inclusive ceiling and on-call/break-glass operator Alex Campos Velazquez; OPS-6 RPO 15 days and RTO/SLA 4 hours; OPS-7 7-day full-backup retention with no WAL/PITR unless separately budgeted and contracted; OPS-10 budget and operator resolved. OPS-2/3/4 (Azure Database/Blob/Key Vault) are marked superseded in effect and require a re-decision; the G-EVID evidence pack stays resolved while the production-load/cutover authorization remains open. `CUTOVER_RUNBOOK.md`, `BACKUP_ROLLBACK_SPEC.md`, `MIGRATION_PLAN.md`, this backlog and the dashboard are reconciled; the 7-day-retention/15-day-cadence exposure is corrected to “at most one retained backup and up to eight days with none”. No unit is re-scored and no acceptance is claimed. 2026-12-13 (0.56): **Remediation of nine audit findings** — H-01 (transactional evaluation create), H-02 (base salary, NOM-4 and the DES-6 snapshot), H-04 (legacy task fields and three per-task reviews), H-05 (legacy logout revokes the session), H-08 (money normalized before the factor), H-09 (payroll requires a Payroll period), H-10 (a closed benefit period is immutable), M-12 (logical payroll deactivation with explicit reactivation) and M-14 (audited period close/reopen) are implemented and covered by tests; four additive migrations bring the total to 35. No task unit is re-scored, no slice acceptance is claimed and no production gate is closed. Details: [`REMEDIATION_2026-12-13.md`](./REMEDIATION_2026-12-13.md). 2026-12-13 (0.55): **T5-11 delivered** — synthetic-only performance golden masters for the approved DES-1…DES-6 rules: `t5-11-performance.json` records provenance, formula, one-step half-up rounding, null/zero policy, weight boundaries, explicit no-production-parity evidence, pending approval and empty exceptions; 7 objective cases (max 1000, mixed/uneven task counts, half-up 797.13, zero-weight objective), 6 competency cases (max 1000, zero-weight, 10-row boundary), 10 category-edge cases, 7 rounding cases and 13 rejection cases. A TestHarness campaign recomputes every expected value, and a PostgreSQL test persists and finalizes the same objective and competency cases through `PerformanceEvaluationService` (DES-2 unrated blocking included). Test-only; no production formula change and no schema change. Owner sign-off remains pending at T5-12. Counts: 39 `Done` / 39 `Delivered` / 12 open (0 ready, 6 deferred, 6 acceptance-production). 2026-12-13 (0.54): **T4-08 delivered** — synthetic-only benefit golden masters for the current formula (`total = amount × headcount × frequency`; `difference = budget − total`) under G-02 A (no level axis). `t4-08-benefits.json` records provenance, formula, no-intermediate-rounding, null/zero policy, pending approval, empty exceptions and 12 cases covering all eight BEN-3 frequencies, both BEN-6 kinds, zero amount/budget, exact and cent differences, positive/negative/zero differences, a 99-headcount case and a 2-decimal-scale case; 7 rejection cases pin negative amount/budget, zero/negative headcount, unknown frequency/kind and blank name. A PostgreSQL test persists the same cases and reads them back through `BenefitService`, comparing `numeric(18,2)` amounts and derived totals. Test-only; no production formula change and no schema change. Owner sign-off remains pending at T4-09. Counts: 39 `Done` / 38 `Delivered` / 13 open (1 ready, 6 deferred, 6 acceptance-production). 2026-12-13 (0.53): **T3-11 delivered (PR-5)** — legacy fraction-of-maximum quartiles confirmed (not population quartiles) and kept under G-05 B: four 25/50/75 % buckets of the scoped maximum annual package, top edge closed at the maximum, labelled **“Cuartil 1…4”** and never “percentil”; pure `QuartileCalculator` with exact decimal edges, half-up 2-decimal display percentages and `no_jobs`/`zero_maximum` null reasons; `GET /api/v1/quartiles/{periodId}` requiring `Results.Read` + `Payroll.Read`, tenant/claims resolution, reference refusal, optional tenant-validated `departmentId` that recomputes the maximum inside the scope, and VEF-only annual packages; React quartile table with labelled bars and per-job rows, Vitest/axe and OpenAPI/TypeScript regeneration. Counts: 39 `Done` / 37 `Delivered` / 14 open (2 ready, 6 deferred, 6 acceptance-production). No schema change. 2026-12-13 (0.52): **T3-10 delivered (PR-4)** — approved eight-indicator job-level catalog, pure half-up calculator with explicit null policies, `GET /api/v1/indicators/{periodId}` (Results.Read + Payroll.Read), period-end as-of date and VEF-only monetary totals excluding foreign currency, React indicator table with Vitest/axe; no schema change. Counts: 39 `Done` / 36 `Delivered` / 15 open (3 ready, 6 deferred, 6 acceptance-production). 2026-12-13 (0.51): **T3-15 delivered (PR-6)** — tenant-scoped CSV exports for results and payroll (`POST /api/v1/exports/...`, antiforgery, `Results.Read`/`Payroll.Read`), explicit column allowlists, deterministic RFC 4180 escaping and formula-injection protection, one `export_audits` row per download, React export actions with Vitest/axe, and OpenAPI/TypeScript regeneration; no XLSX/PDF, no worker identity. Counts: 39 `Done` / 35 `Delivered` / 16 open (4 ready, 6 deferred, 6 acceptance-production). 2026-12-13 (0.50): **T3-13 delivered (PR-7)** — tenant-scoped `legacy_month_codes` mapping, local `PeriodBackfillService` (payroll periods only), deterministic unresolved-code report, SeedTool `backfill-periods` command and additive migration `AddLegacyMonthCodeMapping`; no HTTP endpoint, no production ETL and no `Legacy/` access. Counts: 39 `Done` / 34 `Delivered` / 17 open (5 ready, 6 deferred, 6 acceptance-production). 2026-12-13 (0.49): **T3-12 delivered (PR-2)** — synthetic-only golden masters for payroll factors, salary bands and payroll results in `tests/Bplaboral.TestHarness/GoldenMaster/PayrollBandsResultsGoldenMasterTests.cs`, with JSON fixtures `t3-12-payroll.json`, `t3-12-salary-bands.json` and `t3-12-results.json`; test-only, no schema or runtime change. Counts: 39 `Done` / 33 `Delivered` / 18 open (6 ready, 6 deferred, 6 acceptance-production). Owner sign-off of the expected outputs remains pending (T3-16). 2026-12-12 (0.48): **Owner scope decisions G-01…G-08 recorded** — job-level payroll (G-01 A), period-row benefits without levels (G-02 A), per-evaluation competencies without catalog (G-03 A), no salary-increase workflow (G-04 A), job-level indicators + legacy quartiles (G-05 B), CSV exports (G-06 B), no import CSV archive (G-07 A) and local synthetic backfill only (G-08 B). Disposition: 7 units Ready for implementation, 6 Deferred, 6 remain in acceptance/production; `Done` 39 and `Delivered` 32 unchanged. Details: [`BACKLOG_GAP_ANALYSIS_2026-12-12.md`](./BACKLOG_GAP_ANALYSIS_2026-12-12.md) §11–§12. 2026-12-12 (0.47): **Backlog reconciliation from F4–F11 evidence (RC-2026-12-12)** — 23 technical units moved from Blocked to Delivered after verifying code path, tests and merged work in `main` at `2d1fd42`; `Done` stays 39, `Delivered` rises to 32 and open falls to 19 (90 units). Acceptance units (T0-15/T3-16/T4-09/T5-12), production units (T0-04/T0-11) and the 13 units without complete implementation evidence are explicitly not re-scored; no slice, formula, tenant policy or production gate is closed. Details: [`BACKLOG_RECONCILIATION_2026-12-12.md`](./BACKLOG_RECONCILIATION_2026-12-12.md). 2026-12-11 (0.46): **Payroll/period ETL pipeline and final backend audit (UI paused)** — staged legacy payroll import (PER-4 overlapping/duplicate periods quarantined; PER-5 periodo=0 staged with no period invented; NOM-3 zero-salary rows staged incomplete with null factor; NOM-4 salary-range violations warned and quarantined; NOM-5 truncated cents preserved with precision_lost=true), SHA-256 idempotent replay, reference tenants 83/0/1 rejected (migration AddPayrollImportStagingAndQuarantine, 28 total; 3 integration tests). **Backend status: all backend/domain/ETL units are Done; the only remaining work is the new UI (paused by owner) and operational gates D-08/OPS-10 + G-EVID cutover.** 2026-12-11 (0.45): **FK audit and ETL completion (UI paused)** — full DeleteBehavior audit of all 61 FKs in the model: 4 navigation FKs with implicit Cascade where domain rules require Restrict were fixed (PayrollEntry→Period/Department/JobRole, BenefitItem→Period; migration RestrictPayrollAndBenefitParentDeletes, 27 total); 4 new integration tests verify parent-delete blocking with active children (NOM/BEN). 2026-12-11 (0.44): **Domain-rule verification (UI paused)** — T5-02 invariant enforced: performance evaluations now Restrict (not Cascade) on payroll-entry/period parent deletes (migration RestrictPerformanceEvaluationParentDeletes, 26 total); 4 new domain/integration tests (NOM/PER/BEN): payroll delete blocked with live evaluations, revision cascade + tenant scoping, benefit invariants. 2026-12-11 (0.43): **Backend ETL consolidation and Slice 5 prep (UI paused)** — multi-tenant isolation tests for reference tenants 83/0/1 (customer context sees none of them; platform admin sees all), xmin optimistic-concurrency test on the performance aggregate, ETL staging/quarantine idempotency consolidation test, and cutover runbook draft (CUTOVER_RUNBOOK.md, no production execution; D-08/G-EVID remain open). 2026-12-10 (0.42): **Slice 3 benefits first unit** — BEN-1…BEN-6 matrix with server-derived totals/difference, explicit headcount, default latest Benefit period, `Benefits.Read/Manage`, migration and tests. 2026-12-10 (0.41): **T2-16 accepted** — Slice 2 closure evidence signed by the owner; OPS-10 budget ceiling/on-call remain open. 2026-12-10 (0.40): **T2-13 delivered** — deterministic staged ETL for departments/jobs/valuations with quarantine and idempotent replay; authenticated axe fixture added (env-gated). 2026-12-10 (0.39): **T2-14/T2-15 delivered** — golden-master score/grade boundaries and Slice 2 UI polish/tenure; T2-13 ETL remains gated by G-EVID production authorization and T2-16 awaits owner sign-off. 2026-12-10 (0.38): **T2-11/T2-12 delivered** — stale-grade scale versioning and audited re-derivation; RES-1…RES-7 results view with half-open maximum ranges, compa-ratio, sales/budget and tenure. 2026-12-10 (0.37): **T2-09/T2-10 delivered** — detailed valuation with provenance/derived grade, direct valuation, BAN-1…BAN-7 annual/monthly bands, no legacy copies overwritten. 2026-12-08 (0.36): **T1-12 delivered** — platform-admin reference catalog CRUD limited to 83/0/1, shared rows only on 83, normalized uniqueness, explicit policies/antiforgery and `AddReferenceCatalogAdmin`. 2026-12-08 (0.35): **T1-11 delivered** — read-only shared catalog service/API restricted to active shared rows owned by tenant 83; no customer mutation path; no schema change. 2026-12-08 (0.34): **T1-10 delivered** — tenant-scoped user list/create/update/deactivate, role ceilings, self-protection, explicit password reset, audit and `AddUserAdministration`. 2026-12-08 (0.33): **T1-09 delivered** — normalized `UserDepartmentAccess`, tenant-consistent composite FKs, explicit department policies, legacy comma-list parser/quarantine and `AddDepartmentScope`. 2026-12-08 (0.32): **T1-04 delivered** — tenant-scoped company profile, audited changes, salary-scale bands with explicit gap/overlap/salary validation and `AddCompanyProfileScales`. 2026-12-08 (0.31): **T1-03 delivered** — transactional company onboarding, admin link, shared sector/product links, default matrices and tenant/role checks. 2026-12-08 (0.30): **T1-05/T1-06 delivered** — login/logout, lockout, status/trial server-side, PBKDF2, reset-only legacy gate, 30-day least-privilege trial, reference-tenant denial and `AddIdentityTrial`. 2026-12-08 (0.29): **T1-07/T1-08 delivered** — explicit resource/action policy catalog, permission requirement/handler, 30-flag legacy mapping (22/8 superseded), policy-derived menu and explicit-policy middleware. 2026-12-08 (0.28): **A-003 rebaseline** — D-02/D-06/D-07 resolved; T0-06b conventions/migration closed administratively; T0-06 parent Done; T0-10, T1-01 and T1-02 delivered; T1-03…T1-13 are Ready by prerequisite; T1-14…T1-16 remain prerequisite/ETL gated. No scope change. 2026-12-07 (0.27): **Remediation reconciliation** — child-task count corrected from 5 to 6; stale `D-01` blocker references removed from T0-06b, T2-06 and T2-07 (D-01 approved 2026-12-06); T0-15 moved from Blocked to Ready for owner acceptance while T0-04 remains an optional refresh; added the 90-unit completion accounting. No task was marked Done, no gate was closed, and no scope or acceptance criterion was changed. 2026-12-06 (0.26): **D-03 approved** — pure grade derivation with inclusive bands, explicit gap/overlap/scale/category states, canonical/direct provenance, and incomplete non-calculability; persistence/re-grade integration remains gated by D-02. 2026-12-06 (0.25): **T0-12 route result formally approved** — 19/19 route tests, 0 failed, 0 skipped; `T0-12-ROUTES-001-APPROVAL` recorded; no route or gate change. 2026-12-06 (0.24): **D-01 final approved** — 41 keep / 0 owner-confirmation / 33 dead/archive; 33/33 archive records complete; D-01 closed on snapshot `aaf49d36…`; T0-04 remains only an optional operational refresh. 2026-12-06 (0.23): **T2-08 Done** — canonical PostgreSQL persistence, integer/max-1000 rules, decimal rejection, and direct/incomplete provenance implemented under T2-08-PERSISTENCE-001; D-02/D-04 remain partially open outside T2-08. 2026-12-06 (0.22): **T0-03 approved** — 74-table owner worklist signed 36 keep / 11 owner-confirmation / 27 dead/archive; 27 archive/retention/recoverability records complete; D-01 table-map baseline approved, 11 final business/migration decisions and T0-04 fresh snapshot remain open. 2026-12-06 (0.21): **T0-03 evidence worklist expanded** — 74 rows now carry context/name-reference evidence, plan-33 marker, and blank retention/recoverability fields; all dispositions remain UNRESOLVED. 2026-12-06 (0.20): **T2-08 pure score service implemented** — owner decision T2-08-SCORE-PURE-001 applied; 14/12 factor catalog, null/zero/negative/unknown/overflow behavior, and tests; persistence/limits/rounding remain blocked by D-02/D-04. T0-03 decision D-01-TABLE-MAP-001 recorded but the 11 owner-confirmation rows and archive fields are still missing. 2026-12-06 (0.19): **T0-14 local drill executed and closed** — synthetic PostgreSQL backup/restore, checksum/count verification, post-switch delta detection, writer-lease and file-manifest harnesses; D-08 production policy remains open. 2026-12-06 (0.18): **T0-12 executed and closed** — approved 100-route compatibility catalogue, canonical-host/HTTPS guard, internal redirects, query mapping, 404 policy deferral, and route tests. 2026-12-06 (0.17): **T0-13b executed and closed** — allow-listed log schema, safe scope fields, exception-message removal, W3C trace-context acceptance, metrics-label policy, and EF sensitive-logging test. 2026-12-06 (0.16): **T0-11b executed and closed** — fail-closed runtime configuration validation for deployed environments, non-sensitive failure codes, and startup tests; hosted CI verified; production secret-store selection remains D-08. 2026-12-06 (0.15): **T0-09 executed and closed** — secret/PII scanners with unit tests, dependency vulnerability audit, migration-drift check, branch-protection-compatible job names, and 14-day artifact retention; hosted CI verified. 2026-12-06 (0.14): **T0-09 gates implemented** — secret/PII scanners with unit tests, dependency vulnerability audit, migration-drift check, branch-protection-compatible job names, and 14-day artifact retention. 2026-12-06 (0.13): **T0-08 executed and closed** — deterministic synthetic-only scenario generator, PII/secret guard coverage, and PostgreSQL JSONB load into a disposable fixture schema; no business schema or data-policy decision created. 2026-12-06 (0.12): **T0-07 executed and closed** — golden-master comparator, deterministic ETL rerun harness, cross-tenant matrix, synthetic-fixture guard, and Playwright/axe accessibility scan; CI wired; T0-08/T0-09 unblocked. T0-05b acceptance evidence recorded. 2026-12-06 (0.11): **T0-06a executed and closed** — EF Core/Npgsql baseline, typed options, conditional registration, empty baseline migration, pinned `dotnet-ef` 10.0.15, and PostgreSQL-backed tests. No decision gate was closed and no business schema was created. |

> **No PII or secrets.** Tasks name sensitive tables/columns only to scope controls. No real users, workers, salaries, documents, passwords, keys, or connection strings are included.

---

## How to use this backlog

- Each task is **independently executable** once its dependencies and gates are cleared. Do not start a task whose gate says **BLOCKED**.
- If a task grows beyond roughly 2–3 execution days, split it before starting (e.g., by screen, command, or table) and keep the same evidence/gates. The ID stays the parent; child IDs use `T1-12a` style.
- Every task names its **target layer/project**, **legacy evidence**, **required tests**, **gates**, and **acceptance criteria**.
- A task is not complete because code compiles or a page renders (`constitution.md:137`). Record the exact commands run and their results.
- Tasks are ordered for planning; the dependency graph and gates govern actual sequencing.
- If evidence is missing, the task stops and records the gap. Do not infer a formula, disposition, or tenant rule.

### Test legend

| Code | Required test type |
|---|---|
| **D** | Domain unit (pure .NET; no HTTP/EF/Postgres/Aspire) |
| **PG** | PostgreSQL integration (real migrations/constraints/queries) |
| **W** | Web (auth, authz, antiforgery, validation, routes) |
| **GM** | Golden-master (structured legacy input/intermediate/output comparison) |
| **ETL** | ETL (deterministic rerun, counts/checksums, zero dates, encoding, orphans) |
| **SEC** | Security/Tenancy (cross-tenant reads/writes/exports/uploads/background) |
| **A11Y** | Accessibility (WCAG 2.2 AA, keyboard, axe, responsive) |
| **n/a** | Not applicable; reason stated |

### Gate legend

`D-01`…`D-08` are Section 10 decisions (`constitution.md:181-190`). `G-NET` = .NET LTS pin; `G-EVID` = missing evidence pack; `G-FRESH` = fresh production dump. See plan §6.

### Status legend

- `Ready (pending prerequisites/owner input)` — the task's immediate next action is owner input or preparation; this is **not** implementation approval.
- `Blocked (gate)` — at least one named decision gate must close before the task can start.
- `In progress` · `Done` · `Deferred` — execution states. As of 2026-12-08: **40 of 90 task units are Done** (Slice 0: 18 of 21; Slice 1: T1-01…T1-12; Slice 2: T2-08…T2-16; Slice 3: benefits matrix first unit), **0 are Ready**, **50 are Blocked**. No task is In progress or Deferred. **No slice has owner-signed acceptance.** **Reconciliation 2026-12-12:** 39 `Done`, 32 `Delivered`, 19 open (90 units, child units included). The 23 new `Delivered` units were verified against code, tests and merged work in `main`; acceptance, production and unimplemented units remain open ([`BACKLOG_RECONCILIATION_2026-12-12.md`](./BACKLOG_RECONCILIATION_2026-12-12.md)). **Scope decisions 2026-12-12:** 7 units `Ready` for implementation, 6 `Deferred` (out of scope by G-01…G-08) and 6 in acceptance/production (T0-15 keeps its historical `Ready` state as an acceptance review); `Done` 39 and `Delivered` 32 unchanged. See [`BACKLOG_GAP_ANALYSIS_2026-12-12.md`](./BACKLOG_GAP_ANALYSIS_2026-12-12.md) §11. **Delivery 2026-12-13:** T3-10, T3-11, T3-12, T3-13, T3-15, T4-08 and T5-11 moved from `Ready` to `Delivered` (PR-4 indicators; PR-5 quartiles; PR-2 synthetic golden masters; PR-7 local synthetic backfill; PR-6 CSV exports; T4-08 benefit golden masters; T5-11 performance golden masters): 39 `Done`, 39 `Delivered`, 12 open (0 ready, 6 deferred, 6 acceptance/production). **Benefits by level 2026-12-13:** T4-01 and T4-04 moved from `Deferred` to `Delivered` (level axis; T4-02 catalog still deferred): 39 `Done`, 41 `Delivered`, 10 open (0 ready, 4 deferred, 6 acceptance/production).


### Reconciliation 2026-12-12 (F4–F11 evidence)

`TASK_BACKLOG.md` was last re-scored before F4–F11; the React UI, the `/api/v1` command surface
and the accessibility gates closed afterwards. This section records the reconciliation applied
on 2026-12-12 from evidence in `main` at `2d1fd42` (PR #63–#70, post-merge CI green).

| Category | Units | Rule |
|---|---:|---|
| `Done` | 39 | Unchanged; owner-signed acceptance only |
| `Delivered` | 32 | Implemented and tested in `main`; slice acceptance pending |
| Open | 19 | Acceptance (4), production/cutover (2), no complete implementation evidence (13) |
| **Total** | **90** | Includes the six child units |

- **Moved to `Delivered` (23):** T2-03, T2-04, T3-01…T3-09, T4-03, T4-05…T4-07, T5-02…T5-07, T5-09, T5-10.
  Each line names its code path and test evidence; caveats are recorded where an acceptance
  criterion is only partially met (for example, no organizational-level axis in the benefit matrix).
- **Not re-scored:** T0-15, T3-16, T4-09, T5-12 (owner acceptance); T0-04, T0-11 (production/
  cutover); T3-10…T3-15 except T3-03…T3-09 (indicators, percentiles, golden masters, backfill,
  reports); T4-01, T4-02, T4-04, T4-08 (level model, benefit catalog, assignment, golden masters);
  T5-01, T5-08, T5-11 (competency catalog, salary-increase workflow, golden masters).
  Technical diagnosis and proposed sequence: [`BACKLOG_GAP_ANALYSIS_2026-12-12.md`](./BACKLOG_GAP_ANALYSIS_2026-12-12.md).
- **No claim:** no slice is accepted, no production action or cutover is authorized, and no
  formula or tenant-policy decision is changed by this reconciliation.

The detailed evidence table, caveats and per-slice figures are in
[`BACKLOG_RECONCILIATION_2026-12-12.md`](./BACKLOG_RECONCILIATION_2026-12-12.md).

### Scope decisions 2026-12-12 (G-01…G-08)

The owner closed the eight decisions proposed in the gap analysis. `Deferred` means out of the
implementation scope, **not** done; `Ready` means authorized for a small, independently
verifiable PR.

| ID | Choice | Effect |
|---|---|---|
| G-01 | A — job-level payroll | No worker identity; T3-01 stays job-level; T3-10/T3-11/T5-08 operate on job rows |
| G-02 | A — period-row benefits | T4-01/T4-02/T4-04 deferred; no level axis; T4-08 limited to the current formula |
| G-03 | A — per-evaluation competencies | T5-01 deferred; the `CatalogItem` competency catalog is not linked |
| G-04 | A — no salary-increase workflow | T5-08 deferred; DES-6 snapshot plus manual payroll step |
| G-05 | B — job-level indicators + legacy quartiles | T3-10/T3-11 ready; quartiles labelled “cuartil”, never “percentile” |
| G-06 | B — CSV exports | T3-15 ready; allowlist, tenant scope and download audit; no XLSX/PDF |
| G-07 | A — no import CSV archive | T3-05 caveat closed as accepted (streaming, no salary CSV at rest) |
| G-08 | B — local synthetic backfill only | T3-13 ready; T3-14 (bands/results production ETL) deferred until C + G-EVID |

| Disposition | Units | Count |
|---|---|---:|
| Ready | T3-10, T3-11, T3-12, T3-13, T3-15, T4-08, T5-11 | 7 |
| Deferred | T3-14, T4-01, T4-02, T4-04, T5-01, T5-08 | 6 |
| Acceptance / production | T0-04, T0-11, T0-15, T3-16, T4-09, T5-12 | 6 |

`T0-15` keeps its historical `Ready` state because it is an acceptance review, but it is counted in the six acceptance/production units, not in the seven implementation-ready units. The bounded PR plan is in the gap analysis §12. No unit is promoted to `Done` by this record. **Delivery note (2026-12-13):** T3-10, T3-11, T3-12, T3-13 and T3-15 shipped as PR-4, PR-5, PR-2, PR-7 and PR-6, T4-08 shipped as its own current-formula campaign, and T5-11 shipped as its own performance campaign; no implementation-ready units remain. The 2026-12-12 disposition above is preserved as the decision record.

### Remediation 2026-12-13 (H-01…M-14)

A static migration audit identified nine technical findings; all nine were remediated in code and
tests. No unit is promoted to `Done`: the remediation completes work inside already `Delivered`
units and does not constitute slice acceptance.

| Finding | Delivered unit(s) touched | Change | Evidence |
|---|---|---|---|
| H-01 | T5-04/T5-05 | Evaluation creation is one transaction; a rejected create leaves no header | `PerformanceEvaluationTests` |
| H-02 | T3-01/T3-03/T5-05 | `BaseSalary` persisted, `base ≤ monthly ≤ annual`, DES-6 snapshot and ETL/export carry it | `PayrollDomainTests`, `PayrollTests`, `PayrollImportTests` |
| H-04 | T5-04 | Task dates, `logrado`, opinions and plan plus the three per-task dated reviews; objective/task add-edit-delete | `PerformanceTaskDetailsTests`, `PerformanceTaskEditingTests`, `PerformanceTaskEditor` |
| H-05 | T0-12/T1-05 | Legacy logout signs out before redirecting | `LegacyRouteMiddlewareTests` |
| H-08 | T3-03/T3-04 | Money normalized half-up at 2 dp before the factor is derived | `PayrollDomainTests` |
| H-09 | T3-02 | Payroll entry requires a Payroll-kind period | `PayrollTests` |
| H-10 | T4-03/T4-05 | Benefit create/update reject a closed period | `BenefitsTests` |
| M-12 | T3-04 | Logical payroll deactivation and explicit reactivation; no physical delete | `PayrollDomainTests`, `PayrollTests`, `Mutations.test.tsx` |
| M-14 | T3-02 | Close/reopen audited with actor and statuses; admin read endpoint | `PayrollDomainTests`, `PayrollTests`, `PayrollEndpointTests` |

Four additive migrations bring the solution to **35** (`AddPayrollBaseSalary`,
`AddPerformanceTaskDetails`, `AddPeriodAudit`, `AddPayrollEntryDeactivation`); no table or column was
dropped and no value was invented. The detailed log is
[`REMEDIATION_2026-12-13.md`](./REMEDIATION_2026-12-13.md).

**Governance amendment 2026-12-13 (H-06/M-15).** Amendment **A-005** in `constitution.md` resolves the
`OPS-1/6/7` contradiction: OPS-1 is the single DigitalOcean droplet with the USD 20/month all-inclusive
ceiling and the named on-call/break-glass operator; OPS-6 is RPO 15 days / RTO 4 hours; OPS-7 is
7-day full-backup retention with no WAL/PITR; OPS-10 budget and operator are resolved. OPS-2/3/4
(Azure Database, Blob storage and Key Vault) are marked **superseded in effect** and require a
re-decision before production. The amendment also clarifies that the G-EVID **evidence pack** is
resolved while the **production-load/cutover authorization** is a separate open gate.

**Benefits by level (H-07/G-02, 2026-12-13).** The owner authorized the level axis; T4-01
(`OrganizationalLevel`) and T4-04 (`BenefitLevelAssignment`) are `Delivered` with tenant scoping,
ordered and unique levels, active-only assignment, closed-period freeze and a 36th migration.
T4-06 now renders the level axis. The independent cross-period catalog (T4-02) remains deferred and
is not claimed as delivered; H-07 is resolved for the level/matrix relation, not for the catalog.

**UI migration (A-006, 2026-12-14).** The owner approved Material UI and a single pastel
light theme (no dark mode). The change is presentation-only: `frontend/src/theme/pastelTheme.ts`
and its contrast test, MUI shell/auth/dashboard/domain views, the CSP `style-src` exception for
Emotion, and ADR 0003/UI-3/UI-4 updates. No task unit is re-scored; `T0-15`, `T3-16`, `T4-09` and
`T5-12` remain the slice acceptances, and `H-03`, `OPS-2/3/4` and `T4-02` remain open. Evidence:
[`UI_MIGRATION_PLAN.md`](./UI_MIGRATION_PLAN.md), `frontend/src/theme/pastelTheme.test.ts`,
`AccountFlowTests.Responses_carry_strict_content_security_policy`.

**DigitalOcean Droplet test publication (A-007 → A-008, 2026-12-15).** The owner approved a
**client test publication environment** — a single disposable instance with its own small budget
ceiling, single-node local PostgreSQL, test-only stand-ins for the superseded OPS-2/3/4, a fixed
test window with teardown, restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance,
and operator Alex Campos Velazquez — deployed from GitHub Actions (`workflow_dispatch`) with
strictly synthetic data (A-002). A-007 originally named a Linode instance; **A-008 (2026-12-15)
superseded the host to a DigitalOcean Droplet**, aligning the test environment with the A-005
single-Droplet shape while keeping it strictly separate from the production droplet. The
deployment workflow (`.github/workflows/do-droplet-test-deploy.yml`) is implemented but has never
run. This is a test publication, not production: `H-03` (production-load authorization;
`G-EVID` evidence is resolved), the production `OPS-2/3/4` re-decision, `T4-02` and the slice
acceptances remain open, and no production load or cutover is authorized. Evidence:
[`DO_DROPLET_TEST_DEPLOYMENT_PLAN.md`](./DO_DROPLET_TEST_DEPLOYMENT_PLAN.md); `constitution.md` §11 (A-008).

**Open after A-005/A-006/A-008 and H-07:** H-03 (production-load authorization; `G-EVID` evidence is resolved),
the T4-02 independent catalog, the production OPS-2/3/4 re-decision, the slice acceptances
(T0-15/T3-16/T4-09/T5-12) and the production cutover. **No claim:** no slice is accepted, no
production load or cutover is authorized, and no owner acceptance is recorded beyond the A-005
operational parameters and the A-007 test-publication parameters.

---

## Summary and sequencing

| Slice | Tasks | Can start when | Primary gates |
|---|---:|---|---|
| S0 Foundation/evidence | 15 | T0-01/T0-02 done; T0-03 evidence closed; remaining S0 tasks per prerequisites | G-EVID (migration reports); D-08 (deploy only); D-01 approved |
| S1 Company/auth/tenancy/catalogs | 16 | Core S0 tasks T0-05/06/07/10 done; T0-15 acceptance does not freeze S1 start | D-06, D-07 |
| S2 Departments/scales/jobs/valuation | 16 | S1 tenancy + permissions done | D-02, D-06/D-07, T1-16; D-01/D-03 approved |
| S3 Payroll/bands/results/percentiles | 16 | S2 jobs + S1 tenancy/permissions | D-04, D-05, D-06; D-01 approved |
| S4 Benefits | 9 | S1 levels/catalogs (calculation after D-04) | D-04, D-06; D-01 approved |
| S5 Performance | 12 | S1 competencies + S3 payroll link | D-04, D-06; D-01 approved |

### Dependency graph

```text
T0-01 → T0-02 → T0-05/T0-06a → T0-07 → T0-08/T0-09/T0-10 → T0-15
T0-06b (owner-approved data conventions) → T1-15 and any business-schema work
T0-03/T0-04 (evidence) ──────────────────────────────┘
T0-12/T0-13/T0-14 can run in parallel after T0-02; T0-05b/T0-11b/T0-13b are follow-ups of their parents.

T0-05/T0-06/T0-07/T0-10 → T1-01 → T1-02 → T1-03/T1-04/T1-09/T1-10/T1-11
T1-07/T1-08 after T1-01; T1-12/T1-13 after T1-11; T1-14 after T1-03..T1-13
T1-15 after T1-01..T1-13; T1-16 after T1-01..T1-15.
T0-15 remains Slice 0 acceptance; it does not gate S1 start.

T1-16 → T2-01 → T2-02/T2-03 → T2-04/T2-05 → T2-06/T2-07/T2-08
T2-08 → T2-09/T2-10/T2-11/T2-12 → T2-13 → T2-14 → T2-16.

T2-16 → T3-01 → T3-02/T3-03 → T3-04/T3-05 → T3-06
T3-01/T3-07/T3-08/T3-09/T3-10/T3-11/T3-13 → T3-12 → T3-14/T3-15 → T3-16.

T1-16 → T4-01 → T4-02/T4-03 → T4-04 → T4-05 → T4-06/T4-07/T4-08 → T4-09.
T3-01 (payroll identity) informs T4-04 worker counts; S4 may overlap S3 after T1-16.

T3-16 + T1-16 → T5-01/T5-02 → T5-03/T5-04 → T5-05/T5-06 → T5-07/T5-08 → T5-09 → T5-10/T5-11 → T5-12.
```

### Completion accounting (2026-12-07)

A **task unit** is one top-level task or one child task: 84 + 6 = **90 units**. A unit counts as Done only when the backlog records evidence for it; implementation on an unmerged branch does **not** change a task's status. Percentages are of task units, not of product functionality.

| Category | Units | Evidence / notes |
|---|---:|---|
| Done and merged into `main` | 16 (17.8%) | S0: 15 of 21 units; S2: T2-08. All are ancestors of `origin/main`. |
| Done only in a working branch | 0 | PR #27 adds the D-03 service and decision record but marks no task Done. |
| Awaiting review | 0 tasks; 1 change set | PR #27, `feat/d-03-grade-derivation`, both required CI checks pass, not merged. |
| Blocked by an open decision gate | 65 | Status cites D-02, D-04, D-05, D-06, D-07 or D-08 (D-01 references no longer block). *Count as of 2026-12-07; D-02/D-06/D-07 were resolved on 2026-12-08 and no longer block.* |
| Blocked by an unmet prerequisite only | 6 | T0-04 (production authorization), T2-06 (T2-05 dependency), T3-16/T4-09/T5-09/T5-12 (slice prerequisites). |
| Ready (owner input or acceptance) | 2 | T0-06b (data-convention approval) and T0-15 (Slice 0 acceptance review). |
| Split parent awaiting child | 1 | T0-06 (parent); T0-06b is the open child. |
| **Total** | **90** | |
| Owner-signed artifacts | 4 tasks; **0 slices** | T0-01 (ADR 0001/0002), T0-03 (D-01-FINAL-003), T0-12 (route approval), T2-08 (T2-08 decisions). Slice acceptance (T0-15/T1-16/...) remains unsignatured. |

#### Slice 0 remainder (6 open units)

| Unit | Status | Remaining blocker | Next action |
|---|---|---|---|
| T0-04 | Blocked | Production authorization; **optional** per D-01-FINAL-003 | Owner may waive the refresh or keep it open as an operational task |
| T0-06 | Split | Parent closes only when **T0-06b is Done** (both children Done; the first business migration then exists). T0-06b already exists as a task; its existence does not close the parent | Complete T0-06b after the owner approves the data conventions |
| T0-06b | Ready | Owner approval of the data conventions proposed in `PERSISTENCE_BASELINE.md`; no business migration is written | Owner approves conventions, then schedule the first business migration |
| T0-10 | Blocked | D-07 permission policy | Owner decision D-07 |
| T0-11 | Blocked | D-08 production targets; T0-11b local/CI subset is Done | Owner decision D-08 |
| T0-15 | Ready | Owner acceptance review of Slice 0 evidence, gates and unresolved items | Owner schedules/records the acceptance review; T0-04 is not a precondition |

---

# Slice 0 — Solution foundation and evidence gate

## T0-01 — Pin the .NET LTS SDK and record the ADR

- **Layer:** repository root, `BPlaboral.slnx`, CI
- **Depends on:** none · **Parallel:** yes
- **Status:** **Done (2026-12-05; re-pinned 2026-12-06)** — ADR 0001 Accepted, SDK pin superseded by ADR 0002; `.NET` SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`
- **Evidence:** `constitution.md:6`, `:20`, `:25-39` (amendment A-001); `docs/adr/0001-pin-dotnet-lts.md` (Accepted, SDK pin superseded) and `docs/adr/0002-sdk-11-0-100-pin.md` (Accepted); `global.json` (SDK `11.0.100`, `latestPatch`, `allowPrerelease: false`); `dotnet --version` → `11.0.100` and `dotnet --list-runtimes` reports `10.0.15` (2026-12-06).
- **Gates:** **G-NET — resolved.**
- **Tests:** D — n/a (no domain code); PG — n/a; W — n/a; GM — n/a; ETL — n/a; SEC — n/a; A11Y — n/a. CI — `dotnet --info`; local restore/build smoke (CI clean-clone check remains T0-09).
- **Acceptance criteria:**
  - ADR records exact LTS SDK/runtime, roll-forward policy, package-version policy, and upgrade rule requiring a new ADR.
  - `global.json` pins the SDK; a clean restore/build works with that SDK locally (CI clean-clone check remains T0-09).
  - No framework version is guessed from the constitution placeholder.
  - Verified: ADR Accepted; `dotnet --version` returns `11.0.100` and the solution builds/tests under it (2026-12-06 re-verification in `MIGRATION_PLAN.md` §Verification & Blockers).

## T0-02 — Create solution skeleton and build conventions

- **Layer:** `src/Bplaboral.Domain`, `Application`, `Infrastructure`, `Web`; `tests/*`; repository root (AppHost/ServiceDefaults remain T0-05)
- **Depends on:** T0-01 · **Parallel:** no
- **Status:** **Done (2026-12-05)** — build, test, and format pass with zero warnings
- **Evidence:** `constitution.md:25-44`; `BPlaboral.slnx`; `Directory.Build.props`; `Directory.Packages.props`; `packages.lock.json`; `dotnet restore --locked-mode` (pass); `dotnet build BPlaboral.slnx -warnaserror` (0 warnings/0 errors); `dotnet test` (16 passed); `dotnet format --verify-no-changes` (pass).
- **Gates:** **G-NET — resolved.**
- **Tests:** D — architecture/domain marker tests pass; PG — n/a; W — web assembly smoke (HomeController); GM — n/a; ETL — n/a; SEC — n/a; A11Y — n/a. Local build/format/analyzers pass (zero warnings).
- **Acceptance criteria:**
  - Solution builds with nullable enabled, warnings-as-errors, deterministic builds, central package management.
  - Domain has no ASP.NET/EF Core/PostgreSQL/Aspire reference; an architecture test enforces inward dependencies.
  - `dotnet format --verify-no-changes` and analyzers pass locally (CI pipeline remains T0-09).
  - No generic `IRepository<T>` or per-table interface is introduced.
  - Verified: solution/projects, CPM, lock files, Domain architecture test, build/test/format all pass.

## T0-03 — Reconcile legacy evidence pack and table map (D-01)

- **Layer:** documentation/evidence; `tests/Bplaboral.IntegrationTests` evidence checks (no production code)
- **Depends on:** none · **Parallel:** yes
- **Status:** **Done (2026-12-06)** — 74/74 dispositions final: 41 keep / 0 owner-confirmation / 33 dead/archive; 33/33 archive records complete; D-01 closed on the approved snapshot
- **Evidence:** `constitution.md:88-98`; `docs/decisions/decision-d-01-table-map-002.md` (intermediate 36/11/27); `docs/decisions/decision-d-01-final-003.md` (final 41/0/33); `docs/migration/table_reconciliation.owner.csv` (final, all approved); `docs/migration/table_reconciliation.template.csv` (baseline 74/74 `UNRESOLVED`); `scripts/check_table_dispositions.py` — PASS; `python scripts/reconcile_legacy_evidence.py --check` — PASS.
- **Dump resolution (2026-12-07):** `scripts/reconcile_legacy_evidence.py` resolves the dump from `--dump`, then `BPLABORAL_LEGACY_DUMP`, then `Legacy/BPlaboral_database_dump.sql`, then the documented phpMyAdmin export alias `Legacy/u790948797_sidecoms (2).sql`. The generated template records the canonical name and the content SHA-256, and `--check` passes with either name. The dump stays untracked (A-002).
- **Evidence verification (2026-12-06):** the legacy tree is `Legacy/app` (131 PHP files, 57,649 lines; 69 JS files, 15,487 lines) plus `Legacy/BPlaboral_database_dump.sql`. 174 `path:line` citations across `docs/` resolve to existing files with in-range line numbers; the dump's 74 table names match the template exactly; `permisos` has 34 columns with exactly 30 `p_*`; `token` and `log_operaciones` are absent from the dump. The dump file was incorporated as `BPlaboral_database_dump.sql` and the templates' dump reference plus the script default were updated; content is unchanged (identical SHA-256). **This verification does not satisfy any acceptance criterion below** — it only shows the evidence pack is present and internally consistent.
- **Gates:** **D-01**, **G-EVID**.
- **Tests:** D — n/a; PG — n/a; W — n/a; GM — n/a; ETL — a written validation script compares table list/counts against the signed map; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Owner-supplied or owner-authorized recovery of the table map and migration reports is recorded with source and hash; ADR 0001 is already available.
  - Every one of the 74 tables has a signed disposition (`keep`, `owner-confirmation`, `dead/archive`, `new-only`) **or** is explicitly `UNRESOLVED` and blocks D-01.
  - The reconciliation template is regenerated deterministically (`python3 scripts/reconcile_legacy_evidence.py --check`) and contains 74 tables, all starting `UNRESOLVED`.
  - The signed counts reconcile to the owner’s final superseding decision (41/0/33); the intermediate 36/11/27 map is retained as history.
  - No table is dropped, merged, or omitted based only on Appendix A.
  - Archive location, retention owner, and recoverability are documented for any dead/archive table.

## T0-04 — Define fresh production dump intake and chain of custody (D-01)

- **Layer:** Infrastructure/operations documentation; `tests/Bplaboral.IntegrationTests` ETL harness
- **Depends on:** T0-03 · **Parallel:** yes
- **Status:** Blocked (production authorization; optional operational refresh) — D-01 is closed on the approved snapshot; no fresh production dump has been supplied
- **Evidence:** `constitution.md:88-100`; dump header confirms 2024-04-26; working snapshot SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`; no fresh production dump.
- **Gates:** **D-01**; **G-FRESH** anchored (working snapshot only).
- **Tests:** D — n/a; PG — n/a; W — n/a; GM — n/a; ETL — dry-run intake checklist against a synthetic dump; SEC — secret handling/no PII in logs; A11Y — n/a.
- **Acceptance criteria:**
  - Written intake procedure: authorization, checksum, storage in approved secret/data location, access log, retention.
  - No derivation from real data: fixtures are synthetic-only and no anonymization path exists (constitution amendment A-002).
  - Fresh dump validates schema inventory against the legacy snapshot; every difference is logged.
  - No credential, connection string, or production row is committed or pasted into a prompt/log.

## T0-05 — Aspire AppHost, ServiceDefaults, and PostgreSQL resource

- **Layer:** `Bplaboral.AppHost`, `Bplaboral.ServiceDefaults`, `Bplaboral.Web`, `Bplaboral.Infrastructure`
- **Depends on:** T0-02 · **Parallel:** yes
- **Status:** **Done (2026-12-05)** — AppHost/ServiceDefaults wiring; Web resource reached Running; optional PostgreSQL container path not exercised. **Audit note (2026-12-06):** acceptance criterion 2 (“health/readiness endpoints distinguish database readiness”) is **not** met — `/health` runs a single `self` check and is mapped only in Development or with `Health:ExposeReadiness=true`. The task remains Done for its delivered scope, but the criterion is carried forward as follow-up work, not as a closed item. **Superseded note (after `T0-05b`, locally evidenced 2026-12-06):** the AppHost started `postgres:18.6`, the web resource answered `/health` with `200 {"status":"ready"}`, and `/alive` with `200 {"status":"alive"}`; command/output evidence is recorded under `T0-05b`. PostgreSQL is now part of the default local composition, and readiness reports PostgreSQL and the data-protection key ring.
- **Evidence:** `constitution.md:22` (Aspire for local composition/health/telemetry), `:25-39`; `src/Bplaboral.AppHost`, `src/Bplaboral.ServiceDefaults`, `BPlaboral.slnx`; at the time of writing, optional Postgres wiring defaulted to disabled (superseded by `T0-05b`); `/alive` and `/health` tests in `tests/Bplaboral.WebTests/HealthEndpointTests.cs`, with readiness tests in `ReadinessEndpointTests.cs` and `ReadinessProbeResourceTests.cs`.
- **Gates:** G-NET resolved; D-08 for production topology only.
- **Tests:** D — n/a; PG — resource starts and accepts a connection; W — `/health`/`/alive`; GM — n/a; ETL — n/a; SEC — no secrets in AppHost config; A11Y — n/a.
- **Acceptance criteria:**
  - `dotnet run --project src/Bplaboral.AppHost --launch-profile http` starts the dashboard and the Web resource; with `Aspire:UsePostgres=true` (the default) it also starts PostgreSQL. Exercised 2026-12-06: `postgres:18.6` started; `/health` returned `200 {"status":"ready"}`; `/alive` returned `200 {"status":"alive"}`.
  - Health/readiness endpoints distinguish database readiness.
  - Local secrets come from user-secrets/environment, never `appsettings` committed values.
  - Aspire is not used as a justification for microservices.

### T0-05b — PostgreSQL composition and dependency-aware readiness

- **Status:** **Done (2026-12-06)** — PostgreSQL is in the default local composition; readiness reports PostgreSQL and data protection; local AppHost + `/health` evidence recorded
- **Scope:** make the local PostgreSQL resource part of the default composition and make readiness reflect real dependencies instead of a single `self` check.
- **Acceptance criteria:**
  - `dotnet run --project src/Bplaboral.AppHost --launch-profile http` starts Web **and** PostgreSQL, and the Web resource reaches `Running` while waiting for the database.
  - `/health` reports PostgreSQL and the data-protection key ring as checks; it returns 503 when either is unavailable, in every environment where it is mapped.
  - `/alive` remains dependency-free and returns 200 while `/health` is 503.
  - Bodies contain status only: no connection string, credential, host, or schema detail.
  - Tests cover the ready, degraded, and unavailable paths without mocks standing in for the database.
- **Traceability (audit finding A-9, 2026-12-06):** verified that `/health` answers `ready` (200) while a configured database is unreachable, because readiness runs a single `self` check. That is the gap this task closes. **Not advanced by T0-06a.**
- **Evidence (2026-12-06):** `dotnet run --project src/Bplaboral.AppHost/Bplaboral.AppHost.csproj --no-build --launch-profile http` with SDK `11.0.100` and Docker: AppHost dashboard started, PostgreSQL container `postgres:18.6` reached `Up`, Web listened on `http://127.0.0.1:5186`, and `/health` returned `200` `{"status":"ready"}` while `/alive` returned `200` `{"status":"alive"}`. The readiness body contained no host, credential, database, or schema detail. Unit/Web tests cover ready, degraded, and unavailable paths; CI provisions PostgreSQL for the integration/readiness suites.

## T0-06 — EF Core baseline, naming, and first migration

- **Layer:** `Bplaboral.Infrastructure`, `Bplaboral.Application`, `Bplaboral.Domain`
- **Depends on:** T0-05 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — both children are Done; the first business-schema migration (`AddTenantFoundation`: `tenants`, `catalog_items`) applies the approved §3.3 conventions. No legacy table was recreated before disposition.
- **Evidence:** `constitution.md:24` (EF Core migrations are schema source of truth), `:94-98` (identity, precision, encoding), dump `empresas`/`permisos` DDL.
- **Gates:** G-NET resolved; D-01 approved and no longer blocks `T0-06b`; the remaining prerequisite is owner approval of the data conventions documented in `PERSISTENCE_BASELINE.md`.
- **Tests:** D — value-object persistence conventions; PG — migration up/down on empty PostgreSQL; W — n/a; GM — n/a; ETL — n/a; SEC — n/a; A11Y — n/a.
- **Acceptance criteria (parent):**
  - `DbContext` with explicit configurations; no generic repository.
  - Baseline migration applies cleanly to an empty PostgreSQL database and rolls back.
  - Naming, `numeric` precision, `timestamptz`, collation, and identity strategy conventions are documented and tested.
  - No legacy table is recreated before its signed disposition.

### T0-06a — EF Core baseline and conventions (D-01-independent)

- **Status:** **Done (2026-12-06)** — EF Core/Npgsql baseline, typed options, conditional registration, empty baseline migration, and tests all verified
- **Scope:** EF Core wiring in `Bplaboral.Infrastructure` (`DbContext`, `UseNpgsql` from configuration), the conventions that do not require a business decision, and a migration that applies to an **empty** database without creating any legacy table.
- **Explicitly out of scope:** every legacy/business table, tenant entities, permissions, and anything requiring a disposition. The `MIGRATION_PLAN.md` §3.3 conventions (naming, `numeric` precision, `timestamptz`, collation, identity strategy) remain *proposed, subject to owner approval* and are therefore **deferred to T0-06b**, where they can be exercised against real tables.
- **Evidence:**
  - Code: `src/Bplaboral.Infrastructure/Persistence/{BplaboralDbContext,DatabaseOptions,PersistenceConfiguration,BplaboralDbContextFactory}.cs`; `src/Bplaboral.Web/Configuration/PersistenceServiceCollectionExtensions.cs`; `src/Bplaboral.Infrastructure/Migrations/20261206101905_InitialInfrastructureBaseline.cs`; `src/Bplaboral.AppHost/AppHost.cs` (connection string injected as `ConnectionStrings__Default`); `.config/dotnet-tools.json` (`dotnet-ef` 10.0.15).
  - Docs: `docs/migration/PERSISTENCE_BASELINE.md`.
  - `dotnet ef migrations script` — the baseline emits **only** `__EFMigrationsHistory`; no business table.
  - Integration tests against a real PostgreSQL server: apply, roll back, idempotent rerun, and "no business/legacy table exists". The tests created a disposable PostgreSQL 18 cluster; the four PostgreSQL cases **ran and passed** (not skipped).
  - Without a test server the six PostgreSQL cases are reported **Skipped**, so an unconfigured environment can never show a false PASS.
  - **Independent audit (2026-12-06, post-merge):** seven findings inside T0-06a scope were corrected in a follow-up change — test/environment isolation, an unconnectable design-time placeholder, the idempotent deployment script (documented and pinned), stricter connection-string validation, and three test-quality gaps. Integration suite is now 19 cases, 6 of which require PostgreSQL. Details: `docs/migration/PERSISTENCE_BASELINE.md` §9. At the time of that audit CI provisioned no PostgreSQL, so those six skipped there; `T0-07a` has since added the ephemeral service and anti-skip guard.
- **Acceptance criteria (met):**
  - A migration exists and applies cleanly to an empty PostgreSQL database, and rolls back. ✔
  - No business or legacy table is created; the migration is infrastructure-only. ✔
  - Connection configuration comes from `ConnectionStrings:Default` and is never hardcoded. ✔
  - The decided conventions (provider, key name, migrations assembly, sensitive-data logging off, conditional registration) are documented in the repository and exercised by tests. ✔
  - Behaviour when PostgreSQL is not enabled is defined and tested: the app starts, the context is not registered. ✔
- **Handover:** dependency-aware readiness was `T0-05b` (Done); fail-closed startup validation is `T0-11b`; the permanent seven-axis test harness is `T0-07` (Done).
- **Blocks:** `T0-07` — completed 2026-12-06.

### T0-06b — First business-schema migration (D-01)

- **Status:** **Done (2026-12-08, administrative closure)** — §3.3 conventions approved; first business migration `AddTenantFoundation` adds the new-only `tenants` and `catalog_items` tables with bigint identity/preserved tenant ids, `timestamptz`, bounded strings and explicit tenant kinds. No legacy-derived table was created; legacy mappings remain per-slice.
- **Scope:** the first migration that creates legacy-derived tables, only after each table has a signed disposition.
- **Acceptance criteria:**
  - Every created table has a signed disposition in `table_reconciliation.template.*` before the migration is written.
  - Precision, `timestamptz`, collation, identity strategy, and zero-date substitutions are applied per the documented conventions.
  - Migration up/down is verified against a real PostgreSQL instance.

## T0-07 — Test harness for all seven test types

- **Layer:** `tests/Bplaboral.UnitTests`, `IntegrationTests`, `WebTests`, `TestHarness`, `AccessibilityTests`; CI
- **Depends on:** T0-06a (the D-01-dependent `T0-06b` is not a prerequisite) · **Parallel:** no
- **Status:** **Done (2026-12-06)** — all seven harness axes implemented; backend suite 72 cases and accessibility scan wired into CI
- **Evidence:** `constitution.md:126-137` (test categories), `:131` (structured golden masters, not pixels); `docs/migration/PERSISTENCE_BASELINE.md` §5; `tests/Bplaboral.TestHarness` (golden-master, ETL, security/tenancy, synthetic guard); `tests/Bplaboral.AccessibilityTests` (Playwright + axe); `.github/workflows/backend-quality.yml` and `frontend-browser.yml`.
- **Traceability (audit finding A-8, 2026-12-06):** T0-07a provisioned PostgreSQL in CI and removed the false-green skip path; this task adds the remaining golden-master, ETL, security/tenancy, accessibility, and synthetic-fixture harnesses.
- **Gates:** G-NET resolved; prerequisite T0-06a satisfied; no decision gate of its own.
- **Tests:** D — unit/architecture; PG — PostgreSQL integration; W — `WebApplicationFactory`; GM — structured JSON comparator; ETL — deterministic rerun harness; SEC — cross-tenant matrix; A11Y — Playwright + axe. CI runs `Category!=Accessibility` in the backend job and the accessibility scan in the web job.
- **Acceptance criteria:**
  - All seven test axes (D/PG/W/GM/ETL/SEC/A11Y) exist and run in CI; no SQLite substitute for PostgreSQL.
  - Golden-master comparator supports decimals, nulls, rounding metadata, and explicit exceptions.
  - Accessibility harness runs at least one page scan and fails on serious violations.
  - Test data is synthetic; a guard test fails if a real-looking PII fixture is committed.
- **CI evidence (2026-12-06):** backend run [47699099074](https://github.com/acamposve/bp-laboral/actions/runs/47699099074) passed 65/65 with PostgreSQL and 0 skipped before T0-08; web run [47699099083](https://github.com/acamposve/bp-laboral/actions/runs/47699099083) passed the axe scan (1/1) and web tests (22 passed, 1 PostgreSQL-dependent readiness test skipped in that job).
- **Status detail (2026-12-06):** `T0-07a` (PostgreSQL executed in CI) is **Done**. The remaining axes are now implemented: `tests/Bplaboral.TestHarness` (golden-master comparator, ETL rerun, cross-tenant matrix, synthetic-fixture guard) and `tests/Bplaboral.AccessibilityTests` (Playwright + axe). The backend job filters out `Category=Accessibility`; the web job starts the app and runs the scan. No SQLite substitute is used.

### T0-07a — PostgreSQL executed in CI (D-01-independent)

- **Status:** **Done (2026-12-06)** — CI run [47642503531](https://github.com/acamposve/bp-laboral/actions/runs/47642503531) executed PostgreSQL for real: preflight `accepted a connection on attempt 1`, tests `Failed: 0, Passed: 42, Skipped: 0` (Unit 5, Integration 22 — including the six migration cases, Web 15)
- **Scope:** `.github/workflows/backend-quality.yml` provisions an ephemeral `postgres:18.6` service with a `pg_isready` health check, exports `BPLABORAL_TEST_POSTGRES`, and sets `BPLABORAL_REQUIRE_POSTGRES=1` so a missing or broken server fails the job instead of skipping. The preserved gates stay: locked restore, `dotnet format --verify-no-changes`, Debug and Release builds with `-warnaserror`, and the full `dotnet test`.
- **Code:** `tests/Bplaboral.IntegrationTests/Persistence/PostgresTestDatabase.cs` (`RequireEnvironmentVariable`, `EnsureAvailable`), `PostgresMigrationTests.cs` (guard instead of bare `Skip.IfNot`), and two guard tests in `BplaboralDbContextModelTests.cs`.
- **Evidence:** `docs/migration/PERSISTENCE_BASELINE.md` §5.2 (design and CI results) and §5.3 (guard behaviour of the six migration tests: scenarios A–D executed on the real test class). The pipeline also fails if any test result is `NotExecuted`, so "tests must not be skipped" is enforced rather than assumed.
- **Acceptance criteria (this slice only):**
  - CI runs a real PostgreSQL server, pinned to an explicit tag; no `latest`. ✔
  - The PostgreSQL integration tests execute rather than skip when the server is available. ✔
  - A missing or unreachable server produces a failed run, not a false green. ✔ (guard throws; verified locally)
  - Locked restore, format, Debug/Release builds and all test projects pass. ✔ (local; CI run recorded in `PERSISTENCE_BASELINE.md` §5.2)
  - No production or shared credentials or databases: the container is ephemeral and each test creates and drops its own database. ✔
  - Documentation states what runs in CI and what does not. ✔
- **Out of scope:** the other six harness types (`T0-07`), readiness of the deployed app (`T0-05b`), CI quality/security gates beyond the preserved ones (`T0-09`), fail-closed configuration (`T0-11b`).

## T0-08 — Synthetic fixture generator and deterministic dataset toolkit

- **Layer:** `tests/*`, `Bplaboral.Infrastructure` (test-only fixture builder)
- **Depends on:** T0-07 · **Parallel:** yes
- **Status:** **Done (2026-12-06)** — synthetic-only; no real-data derivation or business-schema changes
- **Evidence:** `constitution.md:113`, `:135` and amendment **A-002** (synthetic-only; no anonymization path); snapshot PII columns (`matriz_nomina.nombre/documento`, `usuarios.email/password`) named only to scope prohibitions. Specification: `docs/migration/SYNTHETIC_FIXTURES_SPEC.md` (deterministic scenarios, `83`/`0`, `ca=1`/`ca=2`, edge cases, prohibitions).
- **Gates:** G-NET resolved; D-01 only for any real-data derivation.
- **Tests:** D — generator invariants and synthetic-only guard; PG — generated JSON loaded as JSONB in a disposable `synthetic_fixture` schema; W — n/a; GM — deterministic unapproved case; ETL — repeatable generated inputs; SEC — PII/secret guard; A11Y — n/a.
- **Verification (2026-12-06, CI procedure):** `dotnet restore --locked-mode` — PASS; `dotnet format --verify-no-changes` — PASS; Debug/Release `-warnaserror` builds — PASS; backend with ephemeral PostgreSQL 18.6 and `BPLABORAL_REQUIRE_POSTGRES=1` — PASS 72/72, 0 skipped, `verify_trx_results.py` PASS; web tests — 22 passed, 1 PostgreSQL-dependent readiness skip without a server; Playwright + axe — PASS 1/1. No production schema, dump, or legacy file was accessed.
- **Acceptance criteria:**
  - Deterministic seed produces companies, users, departments, jobs, scales, payroll-like rows, benefits, and evaluations without real data.
  - Generator covers exceptional tenants (`83`, `0`) and category split (`1`/`2`).
  - No production row, name, document, salary, email, password, or key is present.
  - No anonymization path exists (A-002): no fixture is derived from the dump, uploads, or any real record.
  - The specification in `docs/migration/SYNTHETIC_FIXTURES_SPEC.md` is followed: synthetic markers, fixed seed/clock, all 30 permission columns represented without deciding the 22/8 mapping, and no real PII/secrets.

## T0-09 — CI quality, security, and privacy gates

- **Layer:** `Tests`, `AppHost` (CI job definitions), repository CI configuration
- **Depends on:** T0-07 · **Parallel:** yes
- **Status:** **Done (2026-12-06)** — all required CI/security/dependency/migration gates pass; artifacts retained for 14 days
- **Traceability (audit finding A-10, 2026-12-06):** the workflows were merged with PR #7 outside the declared T0-06a scope. `backend-quality.yml` provisions PostgreSQL, filters the accessibility category, and retains the skipped-test guard; `frontend-browser.yml` builds the solution, starts the app, installs Chromium, and runs the axe scan. T0-09 adds the secret/PII scanners, dependency audit, migration drift, protected job names, and artifact retention.
- **Evidence:** `constitution.md:137` (state checks/results), `:113` (no PII/secrets in artifacts); `docs/migration/CI_GATES.md`; `scripts/scan_secrets.py`; `scripts/scan_pii.py`; `scripts/check_vulnerabilities.py`; `scripts/test_scanners.py`.
- **Gates:** G-NET resolved.
- **Tests:** D — n/a; PG — integration job; W — web tests; GM — golden tests; ETL — ETL tests; SEC — six Python scanner tests plus secret scan, dependency audit, and PII scan; A11Y — a11y job.
- **Acceptance criteria:**
  - Required checks: build, format, analyzers, unit, PostgreSQL integration, web, a11y, secret scan, PII scan, dependency audit, migration drift.
  - Failing checks block merge; results are retained.
  - No job prints environment secrets or production data.
- **Verification (2026-12-06, local):** `python3 scripts/test_scanners.py` PASS (6/6); `scan_secrets.py` PASS (127 paths); `scan_pii.py` PASS (127 paths); `dotnet list ... --vulnerable` + `check_vulnerabilities.py` PASS (11 projects, no vulnerable packages); `dotnet ef migrations has-pending-model-changes` PASS ("No changes ...").
- **CI verification (2026-12-06):** backend [47702533286](https://github.com/acamposve/bp-laboral/actions/runs/47702533286) PASS — scanner tests, secret/PII scans, vulnerability audit, migration drift, 72/72 tests, 0 skipped; artifact `backend-quality-47702533286-1` expires 2026-12-20. Frontend [47702533227](https://github.com/acamposve/bp-laboral/actions/runs/47702533227) PASS — axe 1/1, web 22 passed/1 PostgreSQL-dependent skip; artifact `web-accessibility-47702533227-1` expires 2026-12-20. Branch protection requires `Backend quality & tests` and `Frontend build & browser checks` with `strict: true`.

## T0-10 — Security baseline for the new application

- **Layer:** `Bplaboral.Web`, `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T0-05/T0-06 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — cookie authentication, default-deny fallback, admin/customer policies, global antiforgery, secure cookie settings, sanitized errors; endpoint tests cover 401/403/antiforgery.
- **Evidence:** plan §2.10 SEC-01…SEC-12; `constitution.md:102-113`. Specification: `docs/migration/SECURITY_BASELINE_SPEC.md` (SEC-01…SEC-12 mapping, controls, open D-06/D-07 notes).
- **Gates:** G-NET resolved; D-07 for policy names.
- **Tests:** D — password policy/clock abstractions; PG — user/security stamp; W — login/logout/antiforgery/lockout; GM — n/a; ETL — n/a; SEC — cross-tenant, CSRF, session fixation, headers; A11Y — n/a.
- **Acceptance criteria:**
  - ASP.NET Core Identity with supported hashing; no reversible password storage.
  - Cookies: `HttpOnly`, `Secure`, `SameSite`, session rotation on login, idle/absolute timeout.
  - Antiforgery required for all state-changing browser requests; global validation filter.
  - Rate limiting/lockout on login; inactive users rejected; generic error messages.
  - Security headers (CSP, HSTS, frame-ancestors, nosniff, referrer policy) tested.
  - The control mapping in `docs/migration/SECURITY_BASELINE_SPEC.md` is followed; D-06/D-07 policy gaps remain explicit.

## T0-11 — Configuration, secret storage, and environment matrix

- **Layer:** `Bplaboral.AppHost`, `Bplaboral.Web`, `Bplaboral.Infrastructure`; docs
- **Depends on:** T0-05 · **Parallel:** yes
- **Status:** Blocked (D-08 production targets); local/CI-safe fail-closed subset delivered by T0-11b
- **Evidence:** `constitution.md:90` (credentials only in approved secret storage), `:108-109` (bridge key/rotation). Matrix: `docs/migration/ENVIRONMENT_MATRIX.md` (environment boundaries, secret categories, fail-closed startup, rotation/sunset).
- **Gates:** G-NET resolved; D-08 for production.
- **Tests:** D — options validation; PG — connection from secret source; W — startup fails on missing/unsafe deployed configuration; GM — n/a; ETL — n/a; SEC — non-sensitive failure codes plus secret scan; A11Y — n/a.
- **Acceptance criteria:**
  - Environment matrix (local/CI/staging/production) with required settings and owners.
  - No connection string/key in repository, prompts, logs, or docs.
  - Startup validates required configuration and fails closed with a non-sensitive message.
  - Legacy bridge key rotation and sunset metrics are designed (implementation in T1-05).
  - The environment/secret matrix in `docs/migration/ENVIRONMENT_MATRIX.md` is followed; no real values, keys, or connection strings are committed.

### T0-11b — Fail-closed configuration validation

- **Status:** **Done (2026-12-06)** — local/CI-safe startup; deployed-environment guards and tests implemented; production secret-store selection remains D-08
- **Scope:** close the fail-open behaviour observed in the scaffold, where the application starts with no connection string, key ring, storage root, audit sink, or telemetry endpoint.
- **Acceptance criteria:**
  - Required configuration is bound to options and validated at startup (`ValidateOnStart` or equivalent); a missing or unsafe value fails the host with a non-sensitive message.
  - Production-only guards reject absent HTTPS, insecure cookie settings, missing key-ring persistence, and default feature flags (`true`).
  - Tests assert startup failure for each missing critical setting and successful startup for a complete local configuration.
  - No secret value, connection string, or key appears in logs or failure messages.
  - **Not in scope:** choosing the staging/production secret store (D-08).
- **Verification (2026-12-06, CI procedure):** backend with ephemeral PostgreSQL 18.6 and `BPLABORAL_REQUIRE_POSTGRES=1` — PASS 81/81, 0 skipped; TRX guard PASS; web — 31 passed, 1 PostgreSQL-dependent readiness skip; axe — PASS 1/1; Debug/Release builds and format — PASS. Hosted backend run [47704224045](https://github.com/acamposve/bp-laboral/actions/runs/47704224045) (81/81, 0 skipped) and web/accessibility run [47704224033](https://github.com/acamposve/bp-laboral/actions/runs/47704224033) (axe 1/1; web 31/32 with 1 readiness skip); artifacts expire 2026-12-20. `StartupConfigurationValidationTests` covers missing database/key-ring/storage/audit/telemetry, insecure cookies, HTTPS off, enabled feature flag, and successful local startup.

## T0-12 — Legacy route inventory and redirect/compatibility contract

- **Layer:** `Bplaboral.Web`; `tests/Bplaboral.WebTests`
- **Depends on:** T0-02 · **Parallel:** yes
- **Status:** **Done (2026-12-06)** — approved 100-route map implemented; redirects, query rules, Not Migrated/404, canonical HTTPS, and tests verified
- **Evidence:** `constitution.md:70` (explicit old→new map), `:141`; `layouts/menu.php`; plan §2.8/Appendix E; `docs/migration/ROUTE_INVENTORY.md` (100 entries: 92 route files, 3 static/upload paths, 5 stale menu variants; all target routes/redirect codes provisional); `tests/Bplaboral.WebTests/RouteInventoryTests.cs` validates 100 rows, unique IDs, provisional markers, disposition counts, redirect types, query/auth fields.
- **Gates:** G-NET resolved.
- **Tests:** D — route map value object; PG — n/a; W — every legacy route resolves/redirects; GM — n/a; ETL — n/a; SEC — redirects do not leak auth; A11Y — n/a.
- **Acceptance criteria:**
  - A checked-in route inventory lists every legacy URL and its new route/redirect/“not migrated” decision; `docs/migration/ROUTE_INVENTORY.md` is the approved T0-12-ROUTES-001 baseline.
  - A test fails when a legacy route is unmapped (catalog/inventory comparison).
  - 301/302 choices, query-string preservation, and policy-deferred routes are documented and tested.
  - No open redirect is introduced; canonical host/HTTPS is configuration-driven.
- **Verification (2026-12-06, CI procedure):** backend with ephemeral PostgreSQL 18.6 and `BPLABORAL_REQUIRE_POSTGRES=1` — PASS 102/102, 0 skipped; TRX guard PASS; web without PostgreSQL — 48 passed, 1 readiness skip; axe — PASS 1/1. Hosted backend run [47710034560](https://github.com/acamposve/bp-laboral/actions/runs/47710034560) (102/102, 0 skipped) and web/accessibility run [47710034558](https://github.com/acamposve/bp-laboral/actions/runs/47710034558) (axe 1/1; web 48/49 with 1 readiness skip); artifacts expire 2026-12-20. Route tests cover all 100 catalog entries, query rules, 404/deferred policy, auth-before-redirect, canonical host, and external-path rejection.
- **Formal route-test approval (2026-12-06):** [decision-t0-12-routes-approval.md](../decisions/decision-t0-12-routes-approval.md) — 19/19 route tests passed on `main` at `1135806`; approver Alex Campos Velazquez.

## T0-13 — Observability and privacy-safe logging baseline

- **Layer:** `Bplaboral.ServiceDefaults`, `Bplaboral.Web`, `Bplaboral.Infrastructure`
- **Depends on:** T0-05 · **Parallel:** yes
- **Status:** **Done (2026-12-05)** — PII-safe JSON logging, correlation IDs, health endpoints, and redaction tests
- **Evidence:** `constitution.md:22` (telemetry defaults), `:110` (non-sensitive errors), `:113` (no PII in logs); `docs/migration/OBSERVABILITY_SPEC.md`; `src/Bplaboral.ServiceDefaults` (`PiiRedaction`, `CorrelationIdMiddleware`, `RedactingConsoleLoggerProvider`, `Extensions`); `/alive`/`/health` in `Bplaboral.Web`; `PiiRedactionTests` and `HealthEndpointTests`.
- **Gates:** G-NET resolved.
- **Tests:** D — PII redaction/control-character tests; PG — n/a (no DB health check in baseline); W — `/alive`, `/health`, correlation ID; GM — n/a; ETL — n/a; SEC — PII redaction/log safety; A11Y — n/a.
- **Acceptance criteria:**
  - Structured logs, traces, and metrics with correlation IDs.
  - Redaction rules for names, documents, emails, salaries, tokens, connection strings.
  - Health endpoints do not reveal schema/secrets.
  - A test submits PII-like input and asserts it is absent from captured logs.
  - The rules in `docs/migration/OBSERVABILITY_SPEC.md` are followed; D-08 telemetry/retention choices remain open.

### T0-13b — Observability gaps from the 2026-12-06 audit

- **Status:** **Done (2026-12-06)** — allow-listed logs, W3C trace context, metric-label policy, exception sanitization, and EF logging verification delivered
- **Scope:** close the measured gap between the T0-13 specification and the delivered baseline. T0-13 stays Done for what it delivered; this task carries the remainder.
- **Acceptance criteria:**
  - Log schema extended to the required fields: `service`, `service_version`, `environment`, `trace_id`, `span_id`, `operation`, `outcome`, `duration_ms`, `count`, `error_code`, `dependency`; `event_id` emitted as a stable code, not a numeric id.
  - Redaction driven by an **allow-list** of emitted fields; unknown fields are dropped rather than pattern-matched.
  - Exception `Message` is never written when it may carry SQL or values; only the exception type and a sanitized code are logged.
  - `traceparent`/`tracestate` accepted and propagated; correlation id remains validated and echoed.
  - Verification: synthetic PII/secret injection across logs, traces, and metrics; EF Core sensitive-data logging disabled and SQL parameters absent; metric labels free of user/tenant identifiers; log-injection (control-character) test.
  - `/health` remains free of schema and secret detail.
- **Verification (2026-12-06, CI procedure):** backend with ephemeral PostgreSQL 18.6 and `BPLABORAL_REQUIRE_POSTGRES=1` — PASS 87/87, 0 skipped; TRX guard PASS; web — 33 passed, 1 PostgreSQL-dependent readiness skip; axe — PASS 1/1; Debug/Release builds and format — PASS. Hosted backend run [47707694117](https://github.com/acamposve/bp-laboral/actions/runs/47707694117) (87/87, 0 skipped) and web/accessibility run [47707694101](https://github.com/acamposve/bp-laboral/actions/runs/47707694101) (axe 1/1; web 33/34 with 1 readiness skip); artifacts expire 2026-12-20. Unit tests cover allow-list schema, safe scope fields, trace/span IDs, exception-message omission, log injection, and metric-label denial; integration covers EF sensitive-data logging off.

## T0-14 — Backup, restore, and rollback drill harness

- **Layer:** `Bplaboral.Infrastructure`; operations docs; CI/local scripts
- **Depends on:** T0-06 · **Parallel:** yes
- **Status:** **Done (2026-12-06, local/CI subset)** — synthetic backup/restore and rollback harness executed; production RPO/RTO/retention remains D-08
- **Evidence:** `constitution.md:97` (restoration drill), `:146` (rollback exercised; separate app/data plans); `docs/migration/BACKUP_ROLLBACK_SPEC.md`; `scripts/backup_restore_drill.py`; `tests/Bplaboral.TestHarness/Operations/RollbackDrillHarness.cs`; `.github/workflows/backend-quality.yml` backup/restore step.
- **Gates:** G-NET resolved; D-08 for production RPO/RTO.
- **Tests:** D — n/a; PG — backup/restore into a fresh database; W — n/a; GM — n/a; ETL — restore verification counts/checksums; SEC — backup access restricted; A11Y — n/a.
- **Acceptance criteria:**
  - Local backup/restore procedure executed and timed.
  - Application rollback and data rollback documented separately, including post-switch writes/files.
  - Restore verification compares counts/checksums.
  - No destructive production test; the rules in `docs/migration/BACKUP_ROLLBACK_SPEC.md` are followed and D-01/D-08 gaps remain explicit.
- **Verification (2026-12-06, local):** `python3 scripts/backup_restore_drill.py` — PASS; 5 synthetic rows before/after, checksum match, backup 0.366 s, restore 0.320 s, one post-switch row detected and not replayed (owner decision required). Writer-lease, file-manifest, and delta tests — 3/3.
- **CI verification (2026-12-06):** backend [47711446221](https://github.com/acamposve/bp-laboral/actions/runs/47711446221) — PASS, 105/105 tests, 0 skipped; backup/restore drill step PASS; artifact `backend-quality-47711446221-1` expires 2026-12-20. Frontend [47711446255](https://github.com/acamposve/bp-laboral/actions/runs/47711446255) — axe 1/1; web 48/49 with 1 readiness skip. No production data or credentials were used.

## T0-15 — Slice 0 acceptance review

- **Layer:** all
- **Depends on:** T0-01…T0-14 · **Parallel:** no
- **Status:** **Ready (2026-12-07)** — owner acceptance review pending; T0-04 is optional per D-01-FINAL-003 and is not a precondition. D-01 evidence is closed; this does **not** freeze S1 start (see T1-01).
- **Evidence:** plan §4.1 exit criteria; `constitution.md:137` (state checks/results).
- **Gates:** G-NET resolved; D-01 approved and closed for evidence; no open decision gate blocks the acceptance review.
- **Tests:** D — full unit; PG — full integration; W — smoke/routes; GM — harness; ETL — harness; SEC — baseline matrix; A11Y — smoke.
- **Acceptance criteria:**
  - All Slice 0 exit criteria pass with recorded commands/results.
  - Evidence register, gate status, and unresolved items are reviewed with the owner.
  - No business module is declared complete.

---

# Slice 1 — Company setup, authentication/authorization bridge, tenancy, reference catalogs

## T1-01 — Tenant domain model with explicit exceptional kinds

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T0-05, T0-06, T0-07, T0-10 · **Parallel:** no
- **Status:** **Done (2026-12-08)** — `Tenant`/`TenantKind`/`CatalogItem` domain model, factories, EF configuration and unit tests.
- **Evidence:** `constitution.md:64` (83 shared catalog, 0 unassigned); snapshot: 56 users/202 cargos/152 payroll/110 departments on `0`; 5 users/56 cargos/48 payroll/30 departments on `83`.
- **Gates:** **D-06**.
- **Tests:** D — invariants for `Customer`/`SharedCatalog`/`Unassigned`; PG — constraints; W — n/a; GM — n/a; ETL — classification rules; SEC — no cross-kind access; A11Y — n/a.
- **Acceptance criteria:**
  - `TenantKind` is explicit (`Customer` / `ReferenceTest`); `0`, `1` and `83` cannot be constructed as ordinary customers by accident.
  - Operations that require a customer reject shared/unassigned kinds with a clear domain error.
  - Tests cover every kind transition and forbid implicit conversion.
  - No seed data is created until the owner signs the policy.

## T1-02 — Tenant resolution, query filters, and cross-tenant test matrix

- **Layer:** `Bplaboral.Web`, `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T1-01 · **Parallel:** no
- **Status:** **Done (2026-12-08)** — claims-based tenant accessor, default filters, admin/reference isolation, PostgreSQL cross-tenant matrix.
- **Evidence:** `constitution.md:104-105` (resolve from principal; filters are safety net; raw SQL explicit constraint); legacy session-only tenant (`layouts/session.php:9-18`; `login/class.crud.php:63-64`).
- **Gates:** **D-06**; D-07 for role claims.
- **Tests:** D — tenant context invariants; PG — filters and raw SQL; W — 403/404; GM — n/a; ETL — n/a; SEC — full cross-tenant matrix; A11Y — n/a.
- **Acceptance criteria:**
  - Tenant is resolved per request from the authenticated principal, not trusted from a form/query.
  - Application queries/writes include explicit tenant scope; EF filters are defense-in-depth.
  - Cross-tenant read/create/update/delete/export/upload/background tests fail closed.
  - Raw SQL has an explicit tenant parameter and a test.
  - Unauthenticated requests never fall back to a default tenant.

## T1-03 — Transactional company onboarding

- **Layer:** `Bplaboral.Application`, `Bplaboral.Domain`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-02 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — atomic company onboarding, admin link, shared sector/product links and default matrices; scales remain T1-04.
- **Evidence:** `insert-empresa/class.crud.php:178-330` (company insert, user link, `tipo_sector_empresa`/`productos_servicios` inserts, `matriz_resultados` row, default `matriz_jerarquizacion` row); no transaction; scales intentionally not set.
- **Gates:** **D-06** (global catalog writes), **D-07** (trial), D-01 (import).
- **Tests:** D — onboarding invariants; PG — atomic rollback; W — form validation; GM — n/a; ETL — n/a; SEC — tenant isolation; A11Y — form labels/errors.
- **Acceptance criteria:**
  - Company, admin link, and required defaults commit atomically or not at all.
  - Onboarding does not write shared catalogs unless the D-06 policy allows it.
  - Scale assignment is validated; the user is guided to scales before jobs (legacy behavior).
  - Duplicate/blank/invalid inputs are rejected server-side with Spanish messages.
  - No partial company/user row on failure.

## T1-04 — Company profile and salary-scale assignment

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-03 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — tenant-scoped profile, audited name changes and server-validated salary-scale bands.
- **Evidence:** `empresa/class.crud.php:199-282` (tenant-scoped company update); `escalas/class.crud.php:206-256`; `empresas.id_escala_administrativo/planta` strings; 48/47 companies empty.
- **Gates:** **D-06**.
- **Tests:** D — scale-reference validation; PG — tenant-scoped update; W — profile form; GM — n/a; ETL — n/a; SEC — no cross-tenant ID; A11Y — labels/errors.
- **Acceptance criteria:**
  - Profile updates are scoped to the authenticated company.
  - Scale references are validated against the company/category scale catalog; missing/invalid references block save.
  - Changes are audited (actor/time/before-after without sensitive values).
  - No open redirect or mass-assignment vulnerability.

## T1-05 — Identity bridge: legacy verification, rehash, status, lockout

- **Layer:** `Bplaboral.Infrastructure` (isolated compatibility component), `Bplaboral.Application`, `Bplaboral.Web`
- **Depends on:** T1-02, T0-10 · **Parallel:** no
- **Status:** **Done (2026-12-08)** — PBKDF2 hashing, reset-only legacy gate (no reversible cipher or fixed key), status/lockout/trial enforcement and login/logout endpoints.
- **Evidence:** `login/class.crud.php:4-6` (hardcoded reversible constants; values not reproduced), `:43-139` (login), `:52-58` (no status check); `registration/class.crud.php:25-41`; snapshot password lengths 32/60/62 (legacy format indicators).
- **Gates:** **D-07** (policy); T0-11 (key custody/rotation) prerequisite; G-NET resolved (ADR 0002).
- **Tests:** D — bridge decision logic with fake clock/hasher; PG — user migration state; W — login/rehash/lockout; GM — n/a; ETL — account measurement; SEC — no reversible storage, no secret leakage; A11Y — login form.
- **Acceptance criteria:**
  - New credentials use supported password hashing only.
  - Legacy credentials are isolated in one component; when not verifiable they are reset-only; no reversible secret or fixed key is used, and modern hashes are upgraded immediately after success.
  - Inactive users are rejected; failed attempts are throttled/locked; messages are non-enumerating.
  - Remaining legacy accounts and sunset date are measurable; bridge removal is planned.
  - No legacy secret is printed, copied, or tested in documentation.

## T1-06 — Registration and trial workflow (owner policy)

- **Layer:** `Bplaboral.Application`, `Bplaboral.Web`, `Bplaboral.Domain`
- **Depends on:** T1-05 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — 30-day trial registration, least-privilege claims, server-side expiry/status and reference-tenant denial.
- **Evidence:** `registration/index.php:29-55`; `registration/class.crud.php:44-120` (user insert without `id_empresa`; 30-day `prueba`; all 29 flags granted; no email verification enforcement); `login/index.php:37-43` (tenant `0`/empty redirects to onboarding).
- **Gates:** **D-07**, D-06.
- **Tests:** D — trial state machine; PG — user/permission creation; W — signup/verify/login; GM — n/a; ETL — n/a; SEC — abuse/rate limit/permission default; A11Y — form.
- **Acceptance criteria:**
  - Written owner policy for trial length, default permissions, verification, and conversion to `Customer`.
  - New users receive least privilege, not all 29 flags, unless the owner explicitly approves otherwise.
  - Trial expiry is enforced server-side, not only by the legacy client-side alert/date column.
  - Duplicate email/weak password/abuse cases tested.

## T1-07 — Permission catalog and policy provider

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Web`
- **Depends on:** T1-01 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — explicit resource/action policy catalog, permission handler, default deny, and 30-flag mapping catalog.
- **Evidence:** `permisos` DDL (30 `p_*` columns); `layouts/session.php:13-18`; `layouts/menu.php:130-300`; `usuarios/class.crud.php:408-445` (21 editable flags); plan Appendix B.
- **Gates:** **D-07**.
- **Tests:** D — policy/resolution logic; PG — grants persistence; W — allow/deny per policy; GM — n/a; ETL — legacy grant mapping; SEC — default deny/cross-tenant; A11Y — n/a.
- **Acceptance criteria:**
  - All 30 columns are represented as a mapped policy, an explicit deferred target, or the scope-only disposition, with owners.
  - Default deny; unknown/legacy flags do not grant access.
  - Policies are enforced server-side on every route/action, not only menu visibility.
  - Policy tests cover allow, deny, missing grant, inactive user, and cross-tenant.

## T1-08 — Reconcile the 30 legacy permissions to resource/action policies

- **Layer:** documentation + `Bplaboral.Domain` policy catalog; `tests/Bplaboral.WebTests`
- **Depends on:** T1-07 · **Parallel:** no
- **Status:** **Done (2026-12-08)** — all 30 flags mapped (mapped/deferred/scope-only); no 22/8 partition; mapped policies exist and deny otherwise.
- **Evidence:** A-003 supersedes the 22/8 partition. Code taxonomy: **21 route guards + 3 save-endpoint guards + 1 data scope + 1 menu-only + 4 unenforced = 30**; snapshot 100 permission rows/91 users; 38 non-empty `p_departamentos`.
- **Gates:** D-07 resolved by A-003.
- **Tests:** D — mapping integrity (all 30 accounted); PG — legacy values preserved; W — matrix of 30 flags × allow/deny; GM — n/a; ETL — mapping report; SEC — no privilege escalation; A11Y — n/a.
- **Acceptance criteria:**
  - Every one of the 30 columns has a signed disposition: canonical resource/action policy, legacy compatibility claim, or explicit deny-only; no 22/8 partition is inferred.
  - Every flag has: policy name or explicit deferred/scope disposition, route/action scope, category applicability, default, and migration rule.
  - No flag is dropped; undocumented flags are preserved with explicit behavior.
  - A test enumerates all 30 columns and fails if one is unmapped.
  - Legacy values are preserved until the mapping is approved.

## T1-09 — Department-scope authorization as a relation

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`, `Bplaboral.Application`
- **Depends on:** T1-07 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — normalized user/department relation, tenant-consistent composite FKs, explicit policies and legacy comma-list quarantine.
- **Evidence:** `permisos.p_departamentos varchar(1000)` comma lists; `departamentos/class.crud.php:178-208` (append on create); `cargos/class.crud.php:504-515` and `:1231-1268` (`IN (...)` concatenation); snapshot 38 non-empty lists.
- **Gates:** **D-06**, **D-07**.
- **Tests:** D — scope intersection/union; PG — relation constraints and migration; W — visibility/deny; GM — n/a; ETL — comma-list parsing/quarantine; SEC — cross-tenant and department-scope matrix; A11Y — n/a.
- **Acceptance criteria:**
  - `UserDepartmentAccess` relation with unique user/department and tenant-consistent department.
  - Application queries use validated IDs/relations, never raw comma SQL.
  - Department visibility is the intersection of tenant scope and department grants; empty means no access, not all access.
  - Legacy comma lists are parsed, trimmed, deduplicated, and quarantined on invalid IDs.
  - Removing access takes effect on the next request.

## T1-10 — Tenant-scoped user administration

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-02, T1-07 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — tenant-scoped user CRUD, role ceiling/self-protection, explicit password reset and audit.
- **Evidence:** `usuarios/class.crud.php:121-184` (create with `id_parent=2`, empty permission row), `:186-248` (edit/delete by ID, no tenant predicate, password overwritten even when blank); snapshot 100 permission rows/91 users.
- **Gates:** **D-06**, **D-07**.
- **Tests:** D — user lifecycle invariants; PG — tenant-scoped CRUD; W — admin screens; GM — n/a; ETL — n/a; SEC — IDOR/cross-tenant/privilege escalation; A11Y — forms/tables.
- **Acceptance criteria:**
  - Create/edit/deactivate/delete are tenant-scoped and permission-checked.
  - IDs from another tenant return 404/403 without leaking existence.
  - Password reset is explicit; editing profile does not blank the password.
  - Role/permission changes are audited and take effect on the next request.
  - No user can grant permissions they do not hold (unless owner policy says otherwise).

## T1-11 — Shared catalog read path for tenant `83`

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-02 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — read-only shared catalog service/API limited to active shared rows owned by tenant 83; customer mutation path absent.
- **Evidence:** `cargos/class.crud.php:1284-1298` and `evaluacion_desempeno/class.crud.php:505-517` (`id_empresa = 83 OR ...`); `competencias` 70/72, `tipo_sector_empresa` 98/101, `productos_servicios` 14/20, `glosario` 55/57 on 83; `links_interes` 258 on 0.
- **Gates:** **D-06**.
- **Tests:** D — visibility predicate; PG — shared+customer query; W — catalog screens; GM — n/a; ETL — n/a; SEC — no shared-row mutation/cross-tenant leakage; A11Y — tables/selects.
- **Acceptance criteria:**
  - Shared rows are read-only for customers unless the owner approves mutation.
  - A customer never sees another customer’s catalog rows.
  - `83` is not treated as a login tenant/customer in authorization.
  - Visibility behavior is configurable/policy-driven and tested for all catalog types.
  - No copy-on-read duplication into the customer tenant.

## T1-12 — Reference catalog administration

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-11 · **Parallel:** yes
- **Status:** **Done (2026-12-08)** — admin-only reference catalog CRUD with normalized uniqueness, 83/0/1 isolation and explicit policies.
- **Evidence:** `actividades/`, `sectores/`, `productos-servicios/`, `frecuencias/`, `nivel-empresarial/`, `relacion-externa/`; `tipo_escala_trabajadores` vs `_copy` contradictory ranges (plan §2.6); `paises` 244.
- **Gates:** **D-06**.
- **Tests:** D — catalog validation/uniqueness; PG — tenant/shared constraints; W — CRUD screens; GM — n/a; ETL — import/export; SEC — cross-tenant; A11Y — forms/tables.
- **Acceptance criteria:**
  - Catalogs are tenant-scoped or shared per signed policy; no `83`-or-tenant SQL concatenation.
  - Duplicate/invalid names and inactive rows are handled server-side.
  - Company-size bands use one authoritative source; the contradictory copy is not silently trusted.
  - Spanish labels and accessible tables.

## T1-13 — Glossary, links, documents, and upload hardening

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-11 · **Parallel:** yes
- **Status:** **Delivered (2026-12-10)** — glossary/links/documents domain+services+APIs, hardened upload policy (path traversal, allowlist, magic bytes, size), random stored names outside the web root, tenant-scoped queries, antiforgery, `AddContentTables` migration and unit/PG/web tests. Legacy `uploads/` mapping/quarantine remains for T1-15 (ETL).
- **Evidence:** `glosario/class.crud.php:28`; `links_interes`; `leyesdocumentos/class.crud.php:58-82` (client filename, public web root, no validation); `archivos_subidos` (6 rows).
- **Gates:** **D-06**, **D-07**.
- **Tests:** D — file-name/type/size policy; PG — metadata/tenant; W — upload/download/delete; GM — n/a; ETL — legacy file mapping; SEC — malware-ish name/path traversal/IDOR; A11Y — file input/list.
- **Acceptance criteria:**
  - Files stored outside the public web root with randomized names; original name kept only as metadata.
  - Size/type/content validation; authorization on download/delete; tenant ownership checked.
  - No path traversal or executable upload; safe logging.
  - Existing `uploads/` files are mapped/quarantined, not bulk-copied.

## T1-14 — Slice 1 web shell, screens, and accessibility

- **Layer:** `Bplaboral.Web` (MVC/Razor), `Bplaboral.Application`
- **Depends on:** T1-03…T1-13 · **Parallel:** no
- **Status:** **Delivered (2026-12-10)** — Slice 1 MVC screens (glossary, links, documents, shared catalogs, users, reference data, profile) with policy-derived navigation, antiforgery on all forms, Spanish UI, `lang="es"`, skip link with 44px target, semantic tables with captions/scopes, loading/empty/success/error states, and axe WCAG 2.2 AA scan passing. Legacy Slice 1 routes redirect per T0-12.
- **Evidence:** `constitution.md:116-122` (task workflows, Spanish, WCAG 2.2 AA); legacy `layouts/` presentation not to be copied.
- **Gates:** **D-06, D-07**; prerequisites T1-03…T1-13.
- **Tests:** D — n/a; PG — n/a; W — auth/company/user/catalog flows; GM — n/a; ETL — n/a; SEC — authz/antiforgery; A11Y — full scans.
- **Acceptance criteria:**
  - Spanish UI; responsive desktop/tablet/mobile; loading/empty/success/error states.
  - Admin vs workshop context visible, not only in a query string.
  - Keyboard-operable controls, visible focus, associated labels/errors, no color-only meaning.
  - Automated axe scan and manual keyboard check pass for key flows.
  - Legacy routes for Slice 1 redirect per T0-12.

## T1-15 — Slice 1 legacy ETL and quarantine

- **Layer:** `Bplaboral.Infrastructure` (import), `Bplaboral.Application`; `tests/Bplaboral.IntegrationTests`
- **Depends on:** T1-01…T1-13 · **Parallel:** no
- **Status:** **Delivered (2026-12-10, staged synthetic ETL)** — staged import pipeline (hash → parse → validate → stage → merge) with explicit quarantine of every rejected row (missing/duplicate row id, unknown/reference tenant 83/0/1, zero date, malformed number, unknown category, orphan reference, invalid encoding), idempotent replay by source-table + SHA-256, deterministic reports with counts/checksums and no PII in logs or reports. Production data load remains gated by G-EVID + production authorization.
- **Evidence:** snapshot 91 companies/users, 100 permissions, 244 countries, 101 sectors, 314 links, 57 glossary; 56 users on 0; 38 comma lists; 100 perms/91 users.
- **Gates:** **D-01**, **D-06**, **D-07**.
- **Tests:** D — n/a; PG — staged import; W — n/a; GM — n/a; ETL — counts/checksums/idempotency/zero dates/encoding/orphans; SEC — PII-safe logs; A11Y — n/a.
- **Acceptance criteria:**
  - Staging → validation → merge with row counts and checksums per table.
  - Deterministic rerun produces identical target state; restart is safe.
  - Users/companies on `0` are quarantined per D-06; permission duplicates reconciled with a report.
  - No password/name/email in logs or committed fixtures; secrets handled per T0-11.
  - Quarantine report reviewed and signed.

## T1-16 — Slice 1 acceptance review

- **Layer:** all
- **Depends on:** T1-01…T1-15 · **Parallel:** no
- **Status:** **Delivered (2026-12-10)** — end-to-end acceptance review of T1-01…T1-15: all 11 exit criteria pass (see `docs/migration/SLICE1_CLOSURE_2026-12-10.md`). Residual fixes applied: atomic document replace with compensating file cleanup (T-5) and upload limit bound to `UploadPolicy.DefaultMaxFileSizeBytes` (T-6). Open items: T-3 glossary/D-06 owner decision; retention deferred to D-08. Gates D-04/D-05/D-08/G-EVID remain open.
- **Evidence:** plan §4.2 exit criteria; `constitution.md:137`, `:144`.
- **Gates:** **D-01, D-06, D-07**; T1-15 prerequisite.
- **Tests:** D — full unit suite; PG — full integration suite; W — full web suite; GM — n/a; ETL — import report; SEC — full tenancy/security suite; A11Y — full scans.
- **Acceptance criteria:**
  - All Slice 1 exit criteria pass with recorded evidence.
  - Owner signs tenancy, permission, and catalog policies.
  - No unresolved critical/high security finding in the slice.
  - Legacy writer ownership documented; rollback possible.

---

# Slice 2 — Departments, salary scales, jobs, descriptions, valuation

## T2-01 — Department aggregate and category policy

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T1-16 · **Parallel:** no
- **Status:** **Delivered (2026-12-10)** — `DepartmentCategory` explicit (Administrative/Workshop), uniqueness tenant+category+normalized-name, category immutable after creation, tenant 0 quarantined by ETL.
- **Evidence:** `departamentos` (8 columns; `categoria` 1/2; 110 on tenant 0); `tipo_categoria`; `cargos/class.crud.php:493-515`; `constitution.md:60`.
- **Gates:** D-06 (tenant 0), D-01 (import).
- **Tests:** D — category invariants/name uniqueness; PG — tenant/category constraints; W — n/a; GM — n/a; ETL — classification; SEC — cross-tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Department category is explicit (`Administrative`/`Workshop`); no boolean `ca`.
  - Uniqueness is tenant+category+normalized-name.
  - Category cannot be silently changed when dependent jobs exist.
  - Tenant `0` rows are quarantined per D-06, not assigned to a customer.

## T2-02 — Department CRUD with tenant scope and delete policy

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T2-01 · **Parallel:** yes
- **Status:** **Delivered (2026-12-10, API + security tests)** — tenant-scoped admin service with explicit predicates, rename/deactivate with duplicate and in-use guards, antiforgery-protected endpoints, Spanish errors; Razor screens deferred to the next Slice 2 cycle.
- **Evidence:** `departamentos/class.crud.php:46-160` (create appends permission; update/delete by ID without tenant); `save.php`.
- **Gates:** D-06, D-07.
- **Tests:** D — delete rules; PG — tenant-scoped CRUD; W — screens; GM — n/a; ETL — n/a; SEC — IDOR/cross-category; A11Y — forms/tables.
- **Acceptance criteria:**
  - Create/update/delete are tenant- and category-authorized.
  - Deleting a department with jobs/valuations/descriptions is blocked or requires an explicit reassignment workflow with owner approval.
  - Creating a department no longer silently appends access to the actor’s permission list.
  - Spanish validation and accessible tables.

## T2-03 — Salary scale aggregate and validation

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T1-16 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; Slice 2 acceptance recorded in T2-16. Evidence: `CompanySalaryScale`/`SalaryScale`, `CompanyProfileService`, `SalaryScaleValidationTests`, `CompanyProfileScalesTests`.
- **Evidence:** `tipo_escala_empresarial` (9 columns; 148 rows; 15 scale IDs); `empresas.id_escala_administrativo/planta` strings; 3 missing admin/5 missing plant refs; 3 gaps/3 overlaps; `cargos/class.crud.php:517-549`.
- **Gates:** D-06/D-07 via T1-16; D-01/D-03 resolved.
- **Tests:** D — range validation (gap/overlap/duplicate grade); PG — constraints/import; W — scale screen; GM — n/a; ETL — reference reconciliation; SEC — tenant scope; A11Y — tables/forms.
- **Acceptance criteria:**
  - Scale identity is a typed value, not a collated string join.
  - Validation reports gaps, overlaps, duplicate grades, and missing company references.
  - No silent repair of legacy ranges; corrections are audited.
  - Category is explicit in the scale model.

## T2-04 — Scale-change and re-grade workflow

- **Layer:** `Bplaboral.Application`, `Bplaboral.Domain`, `Bplaboral.Web`
- **Depends on:** T2-03, T2-05 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; Slice 2 acceptance recorded in T2-16. Evidence: `ValuationDetailService.RecalculateGradeAsync`, scale-version/stale path, `GradeDerivationServiceTests`, `ValuationAndBandsTests`.
- **Evidence:** `escalas/class.crud.php:206-256` (UPDATE `cargos.grado` by score range for both categories; valuation copies untouched); snapshot 156/298 admin and 31/72 workshop grade disagreements.
- **Gates:** **D-02**; D-03 approved, dependencies T2-03/T2-05.
- **Tests:** D — re-grade policy/preview; PG — transaction/audit; W — preview/apply; GM — before/after grade cases; ETL — n/a; SEC — tenant scope; A11Y — confirmation.
- **Acceptance criteria:**
  - Owner-approved policy: always re-derive, manual override, or hybrid.
  - Preview lists affected jobs and old→new grades before apply.
  - Apply is transactional and audited; valuation copies are either updated per policy or explicitly left with provenance.
  - Stale/manual grades cannot be silently overwritten.
  - Rollback path documented.

## T2-05 — Job (`cargo`) aggregate and category/uniqueness rules

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T2-02, T2-03 · **Parallel:** yes
- **Status:** **Delivered (2026-12-10, CRUD base)** — `JobRole` aggregate with tenant+department+category+normalized-name uniqueness, composite tenant FK to departments, optional validated score/grade (no derivation: D-02 untouched), tenant-scoped service with explicit predicates, Razor screens in Spanish, antiforgery-protected endpoints; orphan quarantine belongs to the ETL slice. **Extended (2026-12-10): reporting line** — `ParentJobRoleId` with composite tenant FK, self-reference/cycle rejection and hierarchy editor.
- **Evidence:** `cargos` (12 columns; 409 rows; 326 admin/83 workshop; 62 zero score; 69 blank grade; 26 orphan department; 14 category mismatch); `cargos/class.crud.php:72-240`.
- **Gates:** D-02, D-06; D-01/D-03 resolved.
- **Tests:** D — category/dept consistency and uniqueness; PG — constraints; W — n/a; GM — n/a; ETL — orphans; SEC — tenant scope; A11Y — n/a.
- **Acceptance criteria:**
  - Job belongs to one tenant, one department, one category; department category must match.
  - Uniqueness is tenant+department+category+normalized name.
  - Score/grade are optional at creation but validated when present.
  - Orphan/inconsistent legacy rows are quarantined, not auto-repaired.

## T2-06 — Structured job-description model and legacy mapping

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T2-05 · **Parallel:** yes
- **Status:** **Delivered (2026-12-10, model)** — `JobDescription`/`JobDescriptionItem` with 8 structured sections replacing the 109/111 flat columns, ordered collections preserving legacy order, single-value sections capped at 1 item, plain text only (legacy rich-text generation quarantined, not merged); flat→structured ETL mapping belongs to the ETL slice.
- **Evidence:** `descripcion_cargos_admin` (109 columns; 260 rows), `descripcion_cargos_taller` (111 columns; 77 rows); `descripcion_cargos_admin`/`_taller` current code (`cargos/class.crud.php:551-583`, `:684`, `:995`); old `descripcioncargos*` all rows on one `id_cargo`; 23/12 orphans.
- **Gates:** T2-05 prerequisite; D-01 resolved.
- **Tests:** D — section/field rules; PG — persistence; W — n/a; GM — n/a; ETL — flat→structured mapping; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Description is modeled as sections (purpose, functions, activities, competencies, requirements, environment, risks, approvals) rather than 109 flat columns.
  - Every legacy field is mapped or explicitly `not migrated` with owner approval; no data loss.
  - Repeated fields (10 functions, 15 activities, etc.) become ordered collections, preserving order.
  - Old description generation is quarantined, not merged.

## T2-07 — Job-description UI and save

- **Layer:** `Bplaboral.Web`, `Bplaboral.Application`
- **Depends on:** T2-06 · **Parallel:** yes
- **Status:** **Delivered (2026-12-10)** — Razor editor in Spanish rendering only category-relevant sections, transactional per-section save, explicit draft/complete state with server-side required-section enforcement, Jobs.Read/Jobs.Manage policies with antiforgery, WCAG 2.2 AA labels; audit trail deferred to the observability slice.
- **Evidence:** `cargos/descripcion-cargo-administrativo.php` (3,709 lines), `descripcion-cargo-taller.php` (3,353 lines); `savedescripcion.php:4`, `savedescripciontaller.php:4` (generic `p_descripcion`).
- **Gates:** D-07, T2-06 prerequisite; D-01 resolved.
- **Tests:** D — n/a; PG — save/load round-trip; W — form/validation/authz; GM — n/a; ETL — n/a; SEC — tenant/category permission; A11Y — labels/keyboard/errors.
- **Acceptance criteria:**
  - Admin/workshop forms render only relevant sections.
  - Server-side validation; long text limits; no HTML injection.
  - Save is tenant- and category-authorized, transactional, and audited.
  - Draft/complete state is explicit; required fields per category are enforced.

## T2-08 — Valuation factor catalog and server-authoritative score service

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T2-05 · **Parallel:** yes
- **Status:** **Done (2026-12-06)** — pure service plus canonical PostgreSQL persistence under T2-08-SCORE-PURE-001 and T2-08-PERSISTENCE-001; D-02/D-04 remain partially open outside T2-08 *(historical; D-02 resolved 2026-12-08, D-04 proposals in `constitution.md` §12)*
- **Evidence:** `constitution.md:61`; `docs/decisions/decision-t2-08.md` (T2-08-SCORE-PURE-001); `docs/decisions/decision-t2-08-persistence-001.md` (T2-08-PERSISTENCE-001); `src/Bplaboral.Domain/Valuation`; `src/Bplaboral.Infrastructure/Persistence/ValuationScoreSnapshot*`; migration `AddValuationScoreSnapshots`.
- **Verification (2026-12-06):** Domain: 16 unit tests pass (14/12 sets, null/missing, zero, negative/unknown, 1001 per factor, total >1000, decimal rejection). PostgreSQL: persistence test proves calculated/direct/incomplete provenance, legacy retention, and 14-factor JSON detail. Backend 114/114 with PostgreSQL, 0 skipped; axe 1/1.
- **CI verification (2026-12-06):** backend [47718498576](https://github.com/acamposve/bp-laboral/actions/runs/47718498576) — PASS, 114/114, 0 skipped, including migration apply/rollback/idempotency and canonical persistence; web/accessibility [47718498636](https://github.com/acamposve/bp-laboral/actions/runs/47718498636) — axe 1/1; web 48/49 with 1 readiness skip.
- **Gates:** D-02 for canonical persistence; D-04 if weights change.
- **Tests:** D — 14/12 sum, zero/null, 1001 per factor, total >1000, decimal rejection; PG — calculated/direct/incomplete provenance persistence; W — n/a; GM — arithmetic cases; ETL — n/a; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Factor set is typed per category; admin has 14, workshop 12; no shared mutable list.
  - Score is computed server-side from validated integer inputs; client totals are ignored.
  - Null/zero/negative/max (1000) behavior is documented and tested.
  - `acreditacion` is not an input to the sum.
  - The service is pure Domain logic with no EF/HTTP dependency.
  - The canonical snapshot persists score, validated factors, provenance, and legacy reference; direct and incomplete states never invent a factor breakdown.

## T2-09 — Detailed valuation save with provenance

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T2-08 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — `JobValuation` detailed save with server-recomputed score, derived ordinal grade, `FactorsJson`, actor/time, explicit `Detailed` provenance and `Acreditacion` independent; Payroll base (PER/NOM/FRE) also delivered. Legacy job score/grade are not overwritten.
- **Evidence:** `cargos/class.crud.php:253-347` (detail adm), `:376-463` (detail taller); `formatodetallado=1`; only 9/409 cargos detailed; 277/73 all-zero factor rows.
- **Gates:** D-02 (resolved 2026-12-08).
- **Tests:** D — provenance state; PG — atomic factor+score+grade save; W — form/authz; GM — detailed score/grade; ETL — n/a; SEC — tenant; A11Y — form.
- **Acceptance criteria:**
  - Factors, computed score, derived/entered grade, `formatodetallado`, actor, and timestamp persist atomically.
  - Recomputing score from factors is possible and matches the approved rule.
  - Score and grade copies in job/valuation tables are consistent or explicitly versioned with provenance.
  - Direct-format rows are not mislabeled as detailed.

## T2-10 — Direct-format valuation with explicit provenance

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T2-09 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — direct-format `JobValuation` with `Direct` provenance, no fabricated factor breakdown and derived grade from the company/category scale.
- **Evidence:** `cargos/class.crud.php:349-374` (direct adm; updates only `cargos.puntaje/grado`, does not set `formatodetallado`), `:465-491` (direct taller); JS `validargrado` clamps 1–1000 and blanks grade below 230/290 (`valoracion-adm.js:849-866`, `valoracion-taller.js:746-763`).
- **Gates:** D-02 (resolved 2026-12-08).
- **Tests:** D — direct-format invariants; PG — persistence/provenance; W — form/authz; GM — direct vs detailed cases; ETL — n/a; SEC — tenant; A11Y — form.
- **Acceptance criteria:**
  - Direct format stores score/grade with an explicit `Provenance = Direct` marker (or approved equivalent).
  - Missing factor breakdown is not fabricated; detail remains “not captured”.
  - Clamping/threshold behavior follows the owner-approved rule and is tested.
  - Switching formats preserves prior provenance/history.

## T2-11 — Grade derivation and stale-grade policy

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T2-09/T2-10 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — scale version persisted on JobValuation; stale state and audited re-derivation implemented.
- **Evidence:** `cargos/class.crud.php:1300-1336` (`minimo <= puntaje <= maximo`, category); `escalas/class.crud.php:206-256` (re-derive `cargos.grado` only); snapshot 156/298 + 31/72 grade disagreements.
- **Gates:** D-02 and D-03 approved (D-03 Option A: derived-only, no manual override). Base derivation service exists; persistence/re-grade integration waits only on T2-09/T2-10.
- **Tests:** D — lookup boundaries/staleness; PG — persisted vs derived; W — grade display; GM — threshold cases; ETL — n/a; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Grade lookup uses the company+category scale and inclusive bounds; no match is explicit.
  - Stored vs derived grade is distinguishable; UI warns when stale.
  - Manual override (if approved) is audited and cannot masquerade as derived.
  - Boundary scores (min, max, exact threshold, above max) are tested.

## T2-12 — `acreditacion` handling

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Web`
- **Depends on:** T2-08 · **Parallel:** yes
- **Status:** **Done (2026-12-10)** — acreditacion remains independent; RES-1…RES-7 delivered with the results service/view.
- **Evidence:** `acreditacion char(1)`; `cargos/class.crud.php:275-281` (`radio_Edu[0]=="999"` sets 1); 0/323 and 0/84 set in snapshot; excluded from score.
- **Gates:** D-02 (resolved 2026-12-08).
- **Tests:** D — boolean semantics independent of score; PG — persistence; W — form; GM — score unchanged; ETL — n/a; SEC — n/a; A11Y — control.
- **Acceptance criteria:**
  - `acreditacion` is a boolean with clear label/help text, independent of the factor sum.
  - Changing it never changes the score or grade.
  - Legacy `0`/`1` values are preserved; the odd radio-code mapping is not copied into the new UI.
  - Tests prove score invariance.

## T2-13 — Slice 2 legacy ETL and quarantine

- **Layer:** `Bplaboral.Infrastructure`, `Bplaboral.Application`
- **Depends on:** T2-01…T2-12 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — deterministic staged ETL for departments/jobs/valuations with explicit quarantine, idempotent replay and synthetic tests; production load remains unauthorised under G-EVID/D-08.
- **Evidence:** snapshot 242 departments, 409 cargos, 323/84 valuations, 260/77 descriptions; 25/12 valuation orphans, 26 cargo orphans, 1 duplicate admin valuation, 26 category mismatches.
- **Gates:** D-02 (resolved 2026-12-08); D-01/D-03 resolved. Production load: G-EVID.
- **Tests:** D — n/a; PG — staged import; W — n/a; GM — imported score/grade samples; ETL — counts/checksums/idempotency/encoding/orphans; SEC — PII-safe; A11Y — n/a.
- **Acceptance criteria:**
  - Departments, scales, jobs, descriptions, valuations import deterministically with staging and checksums.
  - Orphans/duplicates/category mismatches are quarantined with reasons; no silent repair.
  - Source score/grade copies are preserved in raw columns alongside canonical fields.
  - Re-run produces identical state; partial failure restarts safely.

## T2-14 — Score/grade golden-master campaign

- **Layer:** `tests/Bplaboral.UnitTests`, `tests/Bplaboral.IntegrationTests`
- **Depends on:** T2-08…T2-12 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — structured golden-master score/grade boundaries, direct/incomplete/gap cases.
- **Evidence:** `constitution.md:68`, `:131`; observed thresholds 230/290 and max 1000.
- **Gates:** D-02 (resolved 2026-12-08); D-03 approved.
- **Tests:** GM — 14/12 sums, boundaries, direct/missing detail, stale grade; D — same rules; PG — persisted values; W — n/a; ETL — capture reproducibility; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Owner-approved cases cover zero, null, min/max, threshold, above-max, direct, detailed, stale.
  - Structured comparison of inputs/intermediates/outputs with rounding metadata.
  - Every exception has owner + rationale.
  - No pixel comparison is used as parity evidence.

## T2-15 — Jobs/valuation/description UI and accessibility

- **Layer:** `Bplaboral.Web`
- **Depends on:** T2-07, T2-09, T2-10, T2-11 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — category context, provenance/stale indicators, Spanish labels, tenure field and semantic accessibility; authenticated axe remains a documented gap.
- **Evidence:** legacy screens (`cargos/index.php` 627 lines; valuation 2,582/1,974 lines); `constitution.md:116-122`.
- **Gates:** D-02, D-07 (resolved 2026-12-08); D-03 approved.
- **Tests:** D — n/a; PG — n/a; W — flows; GM — n/a; ETL — n/a; SEC — authz; A11Y — scans/keyboard.
- **Acceptance criteria:**
  - Category context visible; admin/workshop factor sets rendered correctly.
  - Score/grade explain their provenance; stale/direct states are clear.
  - Keyboard-operable, labeled, error-associated, responsive; Spanish.
  - Legacy routes redirect per T0-12.

## T2-16 — Slice 2 acceptance review

- **Layer:** all
- **Depends on:** T2-01…T2-15 · **Parallel:** no
- **Status:** **Done (2026-12-10)** — owner accepted Slice 2 in `docs/migration/SLICE2_CLOSURE_2026-12-10.md`; the OPS-10 residuals were resolved on 2026-12-13 by amendment A-005.
- **Evidence:** plan §4.3 exit criteria; `constitution.md:137`, `:144`.
- **Gates:** D-02 (resolved 2026-12-08); D-01/D-03 resolved.
- **Tests:** D — full unit suite; PG — full integration suite; W — full web suite; GM — all slice masters; ETL — import report; SEC — full tenancy/security suite; A11Y — full scans.
- **Acceptance criteria:**
  - All exit criteria pass with evidence.
  - Owner signs canonical score/grade and re-grade policy.
  - Golden masters and exceptions signed.
  - No critical/high security finding; rollback documented.

---

# Slice 3 — Payroll, salary bands, results, indicators, percentiles

## T3-01 — Payroll record model and PII classification

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T2-16 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `PayrollEntry` model and FKs, `PayrollDomainTests`, `PayrollTests`, `PiiRedactionTests`. Caveat: retention fixed by D-08 (7 days); production purge not executed. G-01 A: job-level payroll accepted; worker-level identity is out of scope. **Remediation 2026-12-13 (H-02):** `PayrollEntry.BaseSalary` now persists the legacy `sueldo_base` apart from the monthly income, validated as `base ≤ monthly ≤ annual` and snapshotted at evaluation finalize (DES-6).
- **Evidence:** `matriz_nomina` 23 columns; `nombre`, `documento`, `genero`, `fecha_ingreso`, `sueldo_base`, `sueldomensual`, `paqueteanual`, `factor`, `id_tipodivisa`, `montodivisa`, `periodo`; 315 rows; 152 on tenant 0; 155 orphan company refs.
- **Gates:** **D-01**, **D-06**; D-05 for components.
- **Tests:** D — PII classification/invariants; PG — constraints/encryption; W — n/a; GM — n/a; ETL — n/a; SEC — PII access/logging; A11Y — n/a.
- **Acceptance criteria:**
  - Sensitive fields are classified; access is permissioned and audited.
  - No PII in logs, fixtures, or docs; test data synthetic.
  - Worker record links to tenant, department, job, and period; orphan links rejected/quarantined.
  - Retention/deletion policy recorded (D-08 for production).

## T3-02 — Payroll period model distinct from benefit periods

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T3-01 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `Period`/`PeriodKind` and `PeriodService`, `PayrollDomainTests`. **Remediation 2026-12-13 (H-09/M-14):** payroll entries require a `Payroll`-kind period, and every close/reopen appends an actor-stamped `period_audits` row exposed at `GET /api/v1/periods/{periodId}/audits`.
- **Evidence:** `periodo` lookup (`id_meses`, `meses`; 31 rows; `24248`=Ago 2020); `periodos` benefits table (10 rows; company/date ranges); `matriz_nomina.periodo` values 0/24248…/24279; no PHP reads payroll `periodo`.
- **Gates:** **D-04** (historical periods), D-01.
- **Tests:** D — period code/range invariants; PG — FK/lookup; W — period selector; GM — n/a; ETL — code mapping; SEC — n/a; A11Y — selector.
- **Acceptance criteria:**
  - Payroll period is a month code with a typed value object, separate from benefit periods.
  - Unknown codes are quarantined, not mapped to a default month.
  - Historical periods are queryable; current/default selection is explicit.
  - Naming (`periodo` vs `periodos`) is unambiguous in code/DB.

## T3-03 — Salary components, frequency, and currency semantics

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T3-01 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: monthly/annual/foreign components and server-derived factor (FRE/NOM rules), `PayrollTests`. **Remediation 2026-12-13 (H-02/H-08):** base salary is a first-class field, and all money is normalized half-up at 2 dp before the factor is derived so the stored factor matches the stored amounts.
- **Evidence:** `matriz-nomina/assets/js/nomina.js:1330-1355` (`factor = paqueteanual/sueldomensual`, 2 dp, comma); `:1547-1635` (client-only validation; zero bypass); `matriz-nomina/class.crud.php:243-302` (server strips `.` and stores float); `paises` EUR=68/USD=233; snapshot 90/315 factor mismatches.
- **Gates:** **D-05**; D-04 for rounding.
- **Tests:** D — monthly/annual/factor invariants; PG — decimal persistence; W — form; GM — conversion cases; ETL — n/a; SEC — n/a; A11Y — form.
- **Acceptance criteria:**
  - Monthly income, annual package, factor, currency, and amount semantics are owner-defined.
  - Factor is computed server-side with approved precision; comma decimal input is parsed correctly.
  - Base ≤ monthly ≤ annual is enforced (or the approved rule); no silent acceptance of invalid rows.
  - Currency amounts and conversions are explicit; no hardcoded currency IDs in Domain.

## T3-04 — Payroll validation rules

- **Layer:** `Bplaboral.Application`, `Bplaboral.Domain`
- **Depends on:** T3-03 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `PayrollService` validation and import quarantine reasons, `PayrollTests`, `PayrollImportTests`. **Remediation 2026-12-13 (H-08/H-09/H-10/M-12):** the rule matrix enforces base ≤ monthly ≤ annual, rejects non-payroll periods, freezes closed benefit periods and replaces the legacy delete with logical deactivation.
- **Evidence:** snapshot 44/315 ordering violations; 90/315 factor mismatches; client-only validation; `matriz-nomina/class.crud.php:333-399`.
- **Gates:** **D-05**.
- **Tests:** D — rule matrix; PG — constraints; W — validation messages; GM — n/a; ETL — invalid-row quarantine; SEC — tampering; A11Y — errors.
- **Acceptance criteria:**
  - Server validates ordering, positivity, factor, dates, currency, and required links.
  - Invalid imports are quarantined with row-level reasons, not silently corrected.
  - Validation messages are Spanish, field-associated, and non-sensitive.
  - Client validation is UX only; bypassing it cannot persist invalid data.

## T3-05 — Payroll import with staging, idempotency, and checksums

- **Layer:** `Bplaboral.Infrastructure`, `Bplaboral.Application`
- **Depends on:** T3-04 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `PayrollImportService` staging and SHA-256 idempotent replay, `PayrollImportTests`. Caveat closed by G-07 A: streaming without archive accepted; no salary CSV at rest.
- **Evidence:** `matriz-nomina/importar.php:7-22` (client JSON, no transaction); `class.crud.php:1075-1330` (auto-creates departments/cargos; partial writes; factor comma string).
- **Gates:** **D-01**, **D-05**.
- **Tests:** D — n/a; PG — staged import; W — upload; GM — n/a; ETL — idempotency/counts/checksums/orphans; SEC — upload/PII; A11Y — upload form.
- **Acceptance criteria:**
  - Raw file/JSON lands immutably; validation and merge are separate.
  - Per-row errors and quarantine; no partial company/department/job creation.
  - Re-run is identical; checksums and counts are reported.
  - Uploaded payroll files are stored securely and deleted per retention policy.

## T3-06 — Payroll UI and accessibility

- **Layer:** `Bplaboral.Web`
- **Depends on:** T3-01, T3-02…T3-05 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: React `/app/operaciones` payroll/period forms (`frontend/src/pages/DomainPages.tsx`), `Mutations.test.tsx`, authenticated axe in CI (F11).
- **Evidence:** `matriz-nomina/index.php` 1,835 lines; `constitution.md:116-122`.
- **Gates:** **D-01, D-04, D-05, D-06**.
- **Tests:** D — n/a; PG — n/a; W — CRUD/import/filter; GM — n/a; ETL — n/a; SEC — PII access/export; A11Y — scans/keyboard.
- **Acceptance criteria:**
  - List/edit/import screens are tenant-scoped and permissioned.
  - Sensitive values are masked where appropriate; no PII in URL/query logs.
  - Empty/loading/error/success states; responsive; Spanish.
  - WCAG 2.2 AA checks pass.

## T3-07 — Salary-band model and default policy

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T3-01 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `SalaryBandParameter` per tenant/category, `SalaryBandService`, `SalaryBandAudit` (append-only actor/action/old-new snapshot, additive migration `AddSalaryBandAudit`), `ValuationAndBandsTests`, `SalaryBandAuditTests` (unit + PostgreSQL). PR-1 closed the former audit caveat.
- **Evidence:** `matriz_jerarquizacion` 20 columns/91 rows; `index.php:47-73` defaults (min salary −20%, 50% grade, 90% step); `get_sueldomin` (`MIN(salary) - 20%`); `insert-empresa/class.crud.php:297` default row.
- **Gates:** **D-04**.
- **Tests:** D — band state/invariants; PG — tenant/category uniqueness; W — n/a; GM — n/a; ETL — n/a; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Band inputs (minimum, grade %, step %, monthly/annual, assignment) are typed and tenant/category-scoped.
  - Defaults are explicitly labelled as defaults; the −20/50/90 values are not presented as approved policy.
  - One band per tenant/category/assignment; edits audited.
  - No zero/negative band silently renders.

## T3-08 — Salary-band calculation service

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T3-07, T2-03 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: pure `SalaryBandCalculator`, `SalaryBandCalculatorTests`. Caveat closed 2026-12-13: golden masters delivered under T3-12 (PR-2).
- **Evidence:** `matriz-jerarquizacion/index.php:691-745` (min/med/max formulas; round 2); `class.crud.php:24-136` (save; annual branch binds wrong parameter names); `constitution.md:68`.
- **Gates:** **D-04**.
- **Tests:** D — grade/step/rounding/zero/negative; PG — persistence; W — n/a; GM — band cases; ETL — n/a; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Approved formula produces grade min/med/max for monthly and annual assignments.
  - Rounding is explicit (midpoint rule, decimal places) and matches golden masters.
  - Zero/negative/max-grade boundaries behave per approved spec.
  - The service is pure Domain logic; no DB/HTTP dependency.
  - The legacy annual-parameter bug is not reproduced.

## T3-09 — Results matrix queries and real-vs-band comparison

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T3-01, T3-08 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T3-16). Evidence: `CompensationResultCalculator`, results projection, `CompensationResultCalculatorTests`, `CompensationResultsTests`. Caveat closed 2026-12-13: indicators and quartiles are delivered under T3-10 (PR-4) and T3-11 (PR-5).
- **Evidence:** `matriz-resultados/class.crud.php` (2,936 lines; aggregates by grade/dept/category); `matriz_resultados` 91 rows; `matrizresultados` 144 orphan rows; `matriz_jerarquizacion`.
- **Gates:** **D-04**.
- **Tests:** D — aggregation rules; PG — query correctness/tenant scope/plan; W — n/a; GM — aggregate cases; ETL — n/a; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Aggregates are defined (headcount, sum, average, min/max, real vs band) and tenant-scoped.
  - No full-table scan on large tenant data; query plan reviewed with representative synthetic volume.
  - Orphan/duplicate rows are excluded with an explicit rule, not silently.
  - Results are reproducible from payroll+bands.

## T3-10 — Indicators

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`, `frontend`
- **Depends on:** T3-09 · **Parallel:** yes
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — approved eight-indicator job-level catalog (headcount; monthly salary sum/avg/min/max; annual cost total; unweighted compa-ratio average; average captured tenure), pure calculator with half-up 2/4/2 decimals and explicit null reasons, `GET /api/v1/indicators/{periodId}` requiring `Results.Read` and `Payroll.Read`, tenant/claims resolution, reference refusal, period-end as-of date, VEF-only monetary totals excluding foreign currency, and a React indicator table with Vitest/axe; no schema change. Caveat: T3-06 masking remains open; the indicators are job-level and contain no worker identity.
- **Evidence:** `matriz-resultados/class.crud.php:2728-2805` (`SUM`, `AVG`, headcount, `TIMESTAMPDIFF` tenure, currency sums 233/68, `FORMAT(...,'de_DE')`). Implementation: `src/Bplaboral.Domain/Payroll/IndicatorCalculator.cs`, `src/Bplaboral.Application/Payroll/IIndicatorService.cs`, `src/Bplaboral.Infrastructure/Payroll/IndicatorService.cs`, `src/Bplaboral.Web/Controllers/ApiV1DomainController.cs`, `tests/Bplaboral.UnitTests/Payroll/IndicatorCalculatorTests.cs`, `tests/Bplaboral.IntegrationTests/Persistence/IndicatorServiceTests.cs`, `tests/Bplaboral.WebTests/IndicatorEndpointTests.cs`, `frontend/src/components/domain/IndicatorTable.tsx`.
- **Gates:** **D-04**; T3-06 masking remains open.
- **Tests:** D — formulas, rounding, nulls and catalog; PG — tenant, period kind, as-of date and queries; W — 401/403/cross-tenant/reference; GM — n/a; ETL — n/a; SEC — tenant; A11Y — indicator table.
- **Acceptance criteria:**
  - Each indicator has an approved definition, unit, null policy, and rounding rule.
  - Currency totals do not mix currencies without conversion policy.
  - Tenure uses a documented as-of date, not ambient server time.
  - Locale formatting is explicit and does not corrupt stored values.

## T3-11 — Percentile/quartile views and labeling

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`, `frontend`
- **Depends on:** T3-09 · **Parallel:** yes
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — the PR confirmed that the legacy cuts are **percentages of the maximum annual package**, not population quartiles (`max = MAX(paqueteanual)`; 75/50/25 % cuts; `99 = todos`), and kept them under G-05 B/RES-1 B with RES-2 B edges. Pure `QuartileCalculator` classifies `[0 %, 25 %)`, `[25 %, 50 %)`, `[50 %, 75 %)` and `[75 %, 100 %]` (top edge closed at the scoped maximum) with exact decimal comparisons and half-up 2-decimal display percentages; `no_jobs` and `zero_maximum` are explicit null reasons (no division by zero). `GET /api/v1/quartiles/{periodId}` requires `Results.Read` + `Payroll.Read`, resolves the tenant from claims, refuses reference/test tenants, and accepts an optional tenant-validated `departmentId` that recomputes the maximum inside the scope, so no maximum leaks across scope. Labels are **“Cuartil 1…4”**, never “percentil”; the `99 = todos` legacy selector is represented by the complete four-bucket response. React table with labelled bars and per-job rows, Vitest/axe and OpenAPI/TypeScript regeneration; no schema change. Caveat: job-level rows only (no worker identity); T3-06 masking remains open; no production data or `Legacy/` access.
- **Evidence:** `matriz-resultados/class.crud.php:2486-2575` (max `paqueteanual`, 75/50/25 % buckets, `99` = all); `percentiles.php` 651 lines; `D-04A_D-05_EVIDENCE_2026-12-10.md` §3.2 confirms fraction-of-maximum semantics. Implementation: `src/Bplaboral.Domain/Payroll/QuartileCalculator.cs`, `src/Bplaboral.Application/Payroll/IQuartileService.cs`, `src/Bplaboral.Infrastructure/Payroll/QuartileService.cs`, `src/Bplaboral.Web/Controllers/ApiV1DomainController.cs`, `tests/Bplaboral.UnitTests/Payroll/QuartileCalculatorTests.cs`, `tests/Bplaboral.IntegrationTests/Persistence/QuartileServiceTests.cs`, `tests/Bplaboral.WebTests/QuartileEndpointTests.cs`, `frontend/src/components/domain/QuartileTable.tsx`.
- **Gates:** **D-04**; T3-06 masking remains open.
- **Tests:** D — exact edges, max=0, empty, rounding and negatives; PG — tenant, department scope, period kind, reference and query correctness; W — 401/403/cross-tenant/reference/labels/empty; GM — n/a (boundaries are pinned by D; no approved legacy capture is used); ETL — n/a; SEC — tenant/department scope; A11Y — quartile table and labelled bars.
- **Acceptance criteria:**
  - Owner decides whether to keep quartile buckets and what to call them; the UI does not say “percentile” if it is not one. **G-05 B/RES-1 B: keep the legacy fraction-of-maximum buckets and label them “Cuartil”.**
  - Boundaries are exact and non-overlapping; empty buckets are explicit. **RES-2 B uniformly half-open edges; `no_jobs` and `zero_maximum` are explicit.**
  - Department-scope and tenant scope are applied; no max leaks across scope. **The optional `departmentId` is validated in the tenant and the maximum is recomputed inside it.**
  - Charts/tables are accessible and not color-only. **Semantic tables plus labelled SVG bars; Vitest/axe.**

## T3-12 — Golden-master capture harness and campaign

- **Layer:** `tests/Bplaboral.TestHarness` (comparator + fixtures), `tests/Bplaboral.UnitTests`; no production code change
- **Depends on:** T3-08…T3-11 · **Parallel:** no
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — synthetic-only golden masters for payroll factors, salary bands and payroll results in `tests/Bplaboral.TestHarness/GoldenMaster/PayrollBandsResultsGoldenMasterTests.cs` with fixtures `t3-12-payroll.json`, `t3-12-salary-bands.json` and `t3-12-results.json`; test-only, no schema or runtime change. Owner sign-off of the expected outputs remains pending (T3-16).
- **Evidence:** `constitution.md:68` (capture inputs/intermediates/outputs/rounding/nulls), `:131`; fixtures and tests above.
- **Gates:** **D-04**, **D-05**.
- **Tests:** GM — payroll factor/rounding/range, salary-band boundaries, results buckets/compa-ratio/sales/budget/tenure and nulls; D — same; PG — persisted; W — n/a; ETL — capture rerun; SEC — no PII; A11Y — n/a. Indicators and quartiles are delivered under T3-10 (PR-4) and T3-11 (PR-5).
- **Acceptance criteria:**
  - Capture template records inputs, intermediates, outputs, rounding, null behavior, currency, period, role.
  - At least one case per branch/boundary; owner signs expected outputs.
  - Stored fixtures are synthetic/anonymized; no names/salaries from production.
  - Exceptions are explicit and time-bounded.

## T3-13 — Historical periods and backfill

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`, `tests/Bplaboral.SeedTool`
- **Depends on:** T3-02, T3-09 · **Parallel:** yes
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — tenant-scoped `legacy_month_codes` mapping, local `PeriodBackfillService` (creates/reuses payroll periods only), SeedTool `backfill-periods` command and deterministic unresolved-code report; additive migration `AddLegacyMonthCodeMapping`; no HTTP write endpoint and no production execution (T3-14/G-EVID remain out of scope). Caveat: period close/reopen remains the existing PER-2 authorization policy; PR-7 does not add a persisted period-audit table.
- **Evidence:** `matriz_nomina.periodo` month codes; no PHP reads; `matrizcalculo`/`matrizresultados` orphan snapshots; `periodos` benefits. Implementation: `src/Bplaboral.Domain/Payroll/LegacyMonthCode.cs`, `src/Bplaboral.Infrastructure/Payroll/PeriodBackfillService.cs`, `tests/Bplaboral.SeedTool/BackfillCommand.cs`, `tests/Bplaboral.IntegrationTests/Persistence/PeriodBackfillTests.cs`, fixture `tests/Bplaboral.IntegrationTests/TestData/Backfill/legacy-periods.csv`, migration `20261213121100_AddLegacyMonthCodeMapping`.
- **Gates:** **D-04**.
- **Tests:** D — month-code validation and inclusive range; PG — multi-period backfill, idempotent re-run, unresolved/zero/negative codes, benefit/payroll separation, tenant isolation, reference refusal, overlap/name conflicts, payroll→period FK; W — n/a (no endpoint); GM — n/a; ETL — SeedTool rerun; SEC — reference tenant refusal and cross-tenant isolation; A11Y — n/a.
- **Acceptance criteria:**
  - A payroll row belongs to exactly one period; period is required or explicitly `unassigned`.
  - Historical views are reproducible; closing/opening periods is audited.
  - No benefit period is reused as a payroll period.
  - Backfill report lists counts and unresolved codes.

## T3-14 — Payroll/bands/results legacy ETL

- **Layer:** `Bplaboral.Infrastructure`
- **Depends on:** T3-01…T3-13 · **Parallel:** no
- **Status:** **Deferred (2026-12-12, G-08 B)** — bands/results production ETL is out of the approved scope; reviving it requires option C plus G-EVID/cutover authorization.
- **Evidence:** 315 payroll rows (152 on 0), 44 ordering violations, 90 factor mismatches, 155 orphan company refs; 91 band rows; `matriz_resultados` 91; old snapshots 144/152/210.
- **Gates:** **D-01**, **D-04**, **D-05**, **D-06**.
- **Tests:** D — n/a; PG — staged import; W — n/a; GM — imported sample parity; ETL — idempotency/counts/checksums/zero dates/encoding/orphans; SEC — PII-safe; A11Y — n/a.
- **Acceptance criteria:**
  - Raw payroll/bands/results land in staging; validation/quarantine precedes merge.
  - Tenant `0` rows are quarantined per D-06; orphan company/cargo/dept refs reported.
  - Invalid salary ordering/factor rows are preserved in quarantine with reasons.
  - No PII in logs/artifacts; rerun is deterministic.

## T3-15 — Reports and exports with tenant and PII controls

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`, `frontend`
- **Depends on:** T3-09…T3-14 · **Parallel:** yes
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — tenant-scoped CSV exports for results and payroll as antiforgery-protected POST actions (`Results.Read`/`Payroll.Read`), explicit column allowlists, deterministic RFC 4180 escaping and formula-injection protection, streaming response, one append-only `export_audits` row per download, React export actions with Vitest/axe, and regenerated OpenAPI/TypeScript types; additive migration `AddExportAudit`; no XLSX/PDF and no guessable anonymous download URL. Caveat: the T3-06 masking policy remains open; the exports are job-level only and expose no worker identity.
- **Evidence:** legacy matrices/exports; `constitution.md:105` (exports tested for tenant), `:111` (uploads/downloads). Implementation: `src/Bplaboral.Domain/Exports/ExportAudit.cs`, `src/Bplaboral.Application/Exports/*`, `src/Bplaboral.Infrastructure/Exports/ExportService.cs`, `src/Bplaboral.Web/Controllers/ApiV1ExportsController.cs`, `tests/Bplaboral.UnitTests/Exports/CsvExportWriterTests.cs`, `tests/Bplaboral.IntegrationTests/Persistence/ExportServiceTests.cs`, `tests/Bplaboral.WebTests/ExportEndpointTests.cs`, `frontend/src/api/exports.ts`, `frontend/src/components/domain/ExportCsvButton.tsx`, `frontend/src/pages/Exports.test.tsx`, migration `20261213124357_AddExportAudit`.
- **Gates:** **D-04**; D-08 for retention; T3-06 masking remains open.
- **Tests:** D — CSV escaping/formula injection; PG — projection allowlist and tenant-scoped audit; W — 401/403/CSRF/reference guard and real CSV download; GM — n/a; ETL — n/a; SEC — cross-tenant export/PII; A11Y — export action.
- **Acceptance criteria:**
  - Exports are tenant-scoped and permissioned; no cross-tenant rows.
  - PII columns are minimized/masked per policy; export is audited.
  - Large exports stream and do not time out; no secrets in file metadata.
  - Download links are authorized and non-guessable.

## T3-16 — Slice 3 acceptance review

- **Layer:** all
- **Depends on:** T3-01…T3-15 · **Parallel:** no
- **Status:** Blocked by gates
- **Evidence:** plan §4.4 exit criteria; `constitution.md:137`, `:144`.
- **Gates:** D-01, D-04, D-05, D-06.
- **Tests:** D — full unit suite; PG — full integration suite; W — full web suite; GM — all slice masters; ETL — import report; SEC — full tenancy/security suite; A11Y — full scans.
- **Acceptance criteria:**
  - All exit criteria pass; formulas/rounding owner-signed.
  - Golden masters and exceptions approved.
  - PII/tenant/security checks pass.
  - Rollback and writer ownership documented.

---

# Slice 4 — Benefits by organizational level and period

## T4-01 — Organizational-level model

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T1-16 · **Parallel:** yes
- **Status:** **Delivered (2026-12-13)** — implementation and tests in the work branch; slice acceptance pending (T4-09). Evidence: tenant-scoped `OrganizationalLevel` with normalized-name and order uniqueness, activation lifecycle, `BenefitLevelService`, `OrganizationalLevelTests`, `BenefitLevelTests`, `BenefitLevelsPanel`.
- **Evidence:** `nivel_organizativo` (7 columns; 16 rows; 7 on 83); `matriz-beneficios/class.crud.php:197-225`; tenant-scoped.
- **Gates:** **D-06**.
- **Tests:** D — ordering/uniqueness; PG — tenant constraints; W — n/a; GM — n/a; ETL — n/a; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Levels are tenant-scoped, ordered, and unique by name/order.
  - Shared/`83` levels are read-only unless approved.
  - Inactive levels cannot receive new benefits.
  - No cross-tenant level reference.

## T4-02 — Benefit catalog model

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T4-01 · **Parallel:** yes
- **Status:** **Deferred (2026-12-12, G-02 A; level axis authorized 2026-12-13)** — the owner authorized benefits by level (T4-01/T4-04), but the independent cross-period catalog is still not implemented; period rows remain the benefit identity.
- **Evidence:** `beneficios` (7 columns; 36 rows; 34 Fijo/2 Ocasional; 17 on 83); `matriz-beneficios/class.crud.php:182-195`.
- **Gates:** **D-06**, D-04 (calculation).
- **Tests:** D — type/status rules; PG — tenant uniqueness; W — n/a; GM — n/a; ETL — n/a; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Benefit has name, type (`Fijo`/`Ocasional`), active status; tenant-scoped.
  - Duplicate active names per tenant are rejected.
  - Inactive benefits are excluded from new calculations.
  - Old benefit generations are not conflated.

## T4-03 — Benefit period model and lifecycle

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T4-01 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T4-09). Evidence: benefit `Period` lifecycle, overlap rejection and explicit close/reopen, `PayrollTests`. **Remediation 2026-12-13 (H-10):** benefit create/update now reject a closed benefit period.
- **Evidence:** `periodos` (6 columns; 10 rows; 83 has 6); `matriz-beneficios/class.crud.php:45-72`, `:213-270` (max period logic); `periodo` is payroll, not this.
- **Gates:** **D-04**, **D-06**.
- **Tests:** D — period overlap/close rules; PG — constraints; W — period screen; GM — n/a; ETL — n/a; SEC — tenant; A11Y — forms.
- **Acceptance criteria:**
  - Period has name/start/end/tenant; overlaps rejected or explicitly allowed by policy.
  - Closed periods reject edits or require audited reopen.
  - “Current/latest period” is explicit, not `MAX(id)` magic.
  - Payroll `periodo` is not reused.

## T4-04 — Benefit-to-level assignment per period

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`
- **Depends on:** T4-02, T4-03 · **Parallel:** no
- **Status:** **Delivered (2026-12-13)** — implementation and tests in the work branch; slice acceptance pending (T4-09). Evidence: `BenefitLevelAssignment` with unique (tenant, benefit, level), atomic `SetLevelsAsync`, inactive-level and closed-period rejection, cross-tenant rejection, `BenefitLevelTests`. Legacy-link quarantine remains with the deferred legacy ETL (G-08).
- **Evidence:** `beneficios_nivel_organizativo` (3 columns; 103 rows; period 6 has 47); `matriz-beneficios/class.crud.php:229-305`; 14 orphan level refs, 24 orphan benefit refs.
- **Gates:** **D-06**.
- **Tests:** D — assignment invariants; PG — unique/foreign keys; W — n/a; GM — n/a; ETL — orphan quarantine; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Unique (benefit, level, period); all three belong to the same tenant.
  - Assignment changes are audited; removing a level removes only that assignment.
  - Orphan legacy links are quarantined.
  - No implicit “all levels” fallback.

## T4-05 — Benefit calculation and budget difference

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T4-04 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T4-09). Evidence: `BenefitItem` server-derived total/difference, `BenefitsTests`, `BenefitItemTests`.
- **Evidence:** `matriz-beneficios/index.php:545-580` (`total = monto * cantidad_trabajadores * frecuencia`, `diferencia = presupuesto - total`); `calculos_beneficios` `total`/`diferencia` all zero; `frecuencia` int.
- **Gates:** **D-04**.
- **Tests:** D — multiplication/rounding/zero; PG — persistence; W — n/a; GM — benefit cases; ETL — n/a; SEC — n/a; A11Y — n/a.
- **Acceptance criteria:**
  - Owner-approved formula, frequency unit, and rounding are implemented.
  - `total` and `diferencia` are either persisted or explicitly derived at read time; no dead columns.
  - Negative difference and zero/blank values are handled per spec.
  - Calculation is pure Domain logic and testable without DB.

## T4-06 — Benefit matrix UI and accessibility

- **Layer:** `Bplaboral.Web`
- **Depends on:** T4-01, T4-02, T4-03, T4-04, T4-05 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T4-09). Evidence: React benefit matrix (`/app/beneficios`), `Mutations.test.tsx`, axe in CI. G-02 A: level axis was out of scope; **2026-12-13 (H-07):** the level axis is now rendered (levels column and per-benefit assignment checkboxes), while the independent T4-02 catalog remains deferred.
- **Evidence:** `matriz-beneficios/index.php` 1,383 lines; `constitution.md:116-122`.
- **Gates:** D-04, D-06, D-07.
- **Tests:** D — n/a; PG — n/a; W — flows; GM — n/a; ETL — n/a; SEC — authz/tenant; A11Y — scans.
- **Acceptance criteria:**
  - Matrix shows level/period/type clearly; totals reconcile.
  - Fixed vs occasional benefits are distinguishable without color alone.
  - Responsive, keyboard-operable, Spanish; empty/error states.
  - Legacy route redirects.

## T4-07 — Legacy benefit ETL and old-model quarantine

- **Layer:** `Bplaboral.Infrastructure`
- **Depends on:** T4-01…T4-06 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T4-09). Evidence: `BenefitsImportService`, old-model archive without activation (BEN-8), `BenefitsImportTests`.
- **Evidence:** current 36/10/42 rows; old 52 matrices/10,185 detail/1,227 calculations keyed by 32-char `codempresa`; 10 orphan benefit/4 orphan period refs.
- **Gates:** **D-01**, **D-06**.
- **Tests:** D — n/a; PG — staged import; W — n/a; GM — sample parity; ETL — idempotency/counts/checksums/orphans/encoding; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Old hash-keyed model is quarantined unless an owner-approved mapping exists.
  - Current model imports with counts/checksums; orphan links reported.
  - No silent conversion of hash `codempresa` to numeric tenant.
  - Rerun deterministic; no PII in logs.

## T4-08 — Benefit golden masters

- **Layer:** `tests/Bplaboral.TestHarness`, `tests/Bplaboral.IntegrationTests`
- **Depends on:** T4-05 · **Parallel:** no
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — synthetic-only golden masters for the **current** benefit formula (`total = amount × headcount × frequency`; `difference = budget − total`) under G-02 A (no level axis). `t4-08-benefits.json` records provenance, formula, no-intermediate-rounding, null/zero policy, pending approval, empty exceptions and 12 cases covering all eight BEN-3 frequencies, both BEN-6 kinds, zero amount/budget, exact and cent differences, positive/negative/zero differences, a 99-headcount case and a 2-decimal-scale case; 7 rejection cases pin negative amount/budget, zero/negative headcount, unknown frequency/kind and blank name. A PostgreSQL test persists the same cases and reads them back through `BenefitService`, comparing `numeric(18,2)` amounts and derived totals with `GoldenMasterComparer`. Test-only; no production formula change and no schema change. Caveat: owner sign-off of the expected outputs remains pending at T4-09; T4-01/T4-02/T4-04 remain deferred and the level axis is still absent.
- **Evidence:** `constitution.md:68`, `:131`; `BenefitItem` (BEN-1…BEN-6); existing `BenefitItemTests`/`BenefitsTests`; observed total/difference formula only on screen. Implementation: `tests/Bplaboral.TestHarness/TestData/GoldenMaster/t4-08-benefits.json`, `tests/Bplaboral.TestHarness/GoldenMaster/BenefitGoldenMasterTests.cs`, `tests/Bplaboral.IntegrationTests/Persistence/BenefitGoldenMasterPersistenceTests.cs`.
- **Gates:** **D-04**.
- **Tests:** GM — 12 fixed/occasional/zero/frequency/budget cases and 7 rejections; D — same; PG — persisted rows reproduce the fixture through `BenefitService`; W — n/a; ETL — deterministic capture rerun; SEC — n/a (synthetic fixture guard); A11Y — n/a.
- **Acceptance criteria:**
  - Owner-approved expected outputs for every branch/boundary. **Expected values are derivable from the inputs and pinned in the fixture; owner sign-off remains pending at T4-09.**
  - Rounding and null/zero behavior explicit. **No intermediate rounding; negative amount/budget rejected; zero is valid; money fields are non-null.**
  - Exceptions signed. **`exceptions: []`; any future exception must be added explicitly, never by broad suppression.**
  - No real company/worker data in fixtures. **`provenance: synthetic-only`; the synthetic fixture guard passes.**

## T4-09 — Slice 4 acceptance review

- **Layer:** all
- **Depends on:** T4-01…T4-08 · **Parallel:** no
- **Status:** Blocked by gates
- **Evidence:** plan §4.5 exit criteria.
- **Gates:** D-01, D-04, D-06.
- **Tests:** D — full unit suite; PG — full integration suite; W — full web suite; GM — all slice masters; ETL — import report; SEC — full tenancy/security suite; A11Y — full scans.
- **Acceptance criteria:**
  - Exit criteria pass; owner signs formula/period/level policy.
  - Old/new benefit disposition recorded.
  - No critical/high security finding.

---

# Slice 5 — Performance matrix and per-worker evaluations

## T5-01 — Competency catalog with shared `83` policy

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T1-16 · **Parallel:** yes
- **Status:** **Deferred (2026-12-12, G-03 A)** — competency catalog out of scope; per-evaluation competencies accepted.
- **Evidence:** `competencias` (7 columns; 72 rows; 70 on 83); `evaluacion_desempeno/class.crud.php:505-517`; `cargos/class.crud.php:1284-1298`.
- **Gates:** **D-06**.
- **Tests:** D — visibility/uniqueness; PG — tenant/shared; W — n/a; GM — n/a; ETL — n/a; SEC — no cross-tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Competencies are tenant-scoped; shared rows read-only per policy.
  - Duplicate names per scope rejected.
  - Inactive competencies excluded from new evaluations.
  - No copy-on-read.

## T5-02 — Evaluation aggregate linked to a payroll row

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`
- **Depends on:** T3-01 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: `PerformanceEvaluation` aggregate and Restrict FKs, `DomainRuleVerificationTests`.
- **Evidence:** `matriz_desempeno` 16 cols/43 rows; `evaluacion_desempeno` 4 cols/1 row; `id_matriz_nomina`; 35 links only in matrix; 1 orphan payroll link.
- **Gates:** **D-01**, **D-06**.
- **Tests:** D — lifecycle/invariants; PG — FK/tenant; W — n/a; GM — n/a; ETL — orphan quarantine; SEC — tenant; A11Y — n/a.
- **Acceptance criteria:**
  - Evaluation belongs to one worker payroll record and one tenant.
  - One active evaluation per worker/period (or approved rule).
  - Payroll record cannot be deleted while evaluations exist (or approved cascade).
  - Legacy orphan links quarantined.

## T5-03 — Objectives and 200-point weights

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Web`
- **Depends on:** T5-02 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: objectives with 200-point weights and limits, `PerformanceScoreCalculatorTests`.
- **Evidence:** `objetivo` (6 cols; 45 rows); `evaluacion_desempeno/class.crud.php:274-296`; UI `evaluacion.php:147-233, 489-499` (weights must total 200); `matriz_desempeno` categories placeholder.
- **Gates:** **D-04**.
- **Tests:** D — weight sum/bounds; PG — constraints; W — form; GM — n/a; ETL — n/a; SEC — tenant; A11Y — form.
- **Acceptance criteria:**
  - Weights are integers/decimals per approved rule; total must equal 200 (or approved tolerance).
  - Editing weights revalidates; evaluation cannot finalize with invalid total.
  - Objective count limit (legacy UI says 10) is enforced or owner-overridden.
  - Weights are audited.

## T5-04 — Tasks, three revisions, and quality/logro capture

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T5-03 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12; completed 2026-12-13)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: tasks, quality/`rango`, normalized evaluation revisions, `PerformanceRevisionTests`, `PerformanceImportAndRevisionTests`. **Remediation 2026-12-13 (H-04):** the legacy task fields (`fecha_inicio`, `fecha_entrega`, `logrado`, `opinion`, `opinion2`, `plan`) and the three per-task dated reviews are now persisted in `performance_task_revisions` (sequence 1–3) with objective/task add-edit-delete commands under the draft lock; covered by `PerformanceTaskDetailsTests`, `PerformanceTaskEditingTests` and the React `PerformanceTaskEditor`. `PerformanceRevision` keeps its separate role as the finalize snapshot.
- **Evidence:** `tarea` (17 cols; 91 rows; 3 revision dates/comments; `logrado`, `calidad`); `revision` table 0 rows; `evaluacion_desempeno/class.crud.php:399-499`; `edit_revison` concatenates column name.
- **Gates:** **D-04** (scoring), D-01.
- **Tests:** D — revision state/quality bounds; PG — history; W — edit/revise; GM — n/a; ETL — n/a; SEC — tenant/no column injection; A11Y — forms.
- **Acceptance criteria:**
  - Tasks belong to objectives; revisions preserve history (no overwrite without audit).
  - Quality/logro scales are validated; no arbitrary integers.
  - Revision edits use a fixed column whitelist/typed commands, not string concatenation.
  - Unused `revision` table is not recreated without a decision.

## T5-05 — Objective score computation

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`
- **Depends on:** T5-03, T5-04 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: server-recomputed objective score, `PerformanceScoreCalculatorTests`, `PerformanceEvaluationTests`.
- **Evidence:** `evaluacion_desempeno/class.crud.php:223-247` (`SUM((peso / tarea_count) * calidad)`); `:320-342` (finalize stores client `sumanPuntaje`); snapshot 33/43 null objective scores.
- **Gates:** **D-04**.
- **Tests:** D — formula/zero tasks/rounding; PG — persistence; W — finalize; GM — cases; ETL — n/a; SEC — tamper-resistance; A11Y — n/a.
- **Acceptance criteria:**
  - Score is computed server-side from approved inputs; client totals ignored.
  - Zero tasks, zero weight, null quality, and rounding are defined and tested.
  - Finalization is idempotent and audited.
  - Observed formula is not treated as approved until D-04.

## T5-06 — Competency scoring and weights

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Application`, `Bplaboral.Web`
- **Depends on:** T5-01, T5-02 · **Parallel:** yes
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: competency scoring (DES-5 option A), `PerformanceScoreCalculatorTests`.
- **Evidence:** `evaluacion_competencias` (6 cols; 4 rows; `rango`, `peso`); `competencias.php` 871 lines; 42/43 null competency scores; categories only placeholder.
- **Gates:** **D-04**, **D-06**.
- **Tests:** D — weight/score rules; PG — persistence; W — form; GM — cases; ETL — n/a; SEC — tenant; A11Y — form.
- **Acceptance criteria:**
  - Competency weights total 200 (or approved rule); scoring formula approved.
  - Scores are server-computed; categories derived from approved bands.
  - No placeholder category values copied.
  - Competency sharing policy honored.

## T5-07 — Score categories and bands

- **Layer:** `Bplaboral.Domain`, `Bplaboral.Web`
- **Depends on:** T5-05, T5-06 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: half-open categories (DES-4), `PerformanceScoreCalculator.Categorize`, `PerformanceScoreCalculatorTests`.
- **Evidence:** `matriz_desempeno.categoria_objetivo/categoria_competencias`; only literal `Categoria`/`Categoria2` values (1 row each); no category lookup table.
- **Gates:** **D-04**.
- **Tests:** D — band boundaries; PG — n/a; W — label/empty; GM — boundary cases; ETL — n/a; SEC — n/a; A11Y — labels/colors.
- **Acceptance criteria:**
  - Owner defines category labels, score ranges, and rounding.
  - Unknown/unscored evaluations show “not evaluated”, not a default category.
  - UI does not invent labels from placeholders.
  - If not approved, the feature remains explicitly not migrated.

## T5-08 — Salary-increase proposal/approval workflow

- **Layer:** `Bplaboral.Application`, `Bplaboral.Infrastructure`, `Bplaboral.Web`
- **Depends on:** T5-05, T5-07 · **Parallel:** no
- **Status:** **Deferred (2026-12-12, G-04 A)** — salary-increase workflow out of scope; DES-6 snapshot plus manual payroll step accepted.
- **Evidence:** `matriz_desempeno` (`aumento_propuesto`, `aumento_aprobado`, `nuevo_sueldo_base_*`, `efectivo_a_partir`, `bonos`, `moneda_bono`); `matriz-desempeno/class.crud.php:1446-1516` (raw SQL string echoed; wrong return); UI `index.php:435-466`.
- **Gates:** **D-04**.
- **Tests:** D — state machine/rounding; PG — audit/persistence; W — propose/approve; GM — cases; ETL — n/a; SEC — privilege/self-approval; A11Y — forms.
- **Acceptance criteria:**
  - Proposed → approved/rejected workflow with actor/time/effective date and audit.
  - No raw SQL string construction/echo; parameterized updates.
  - Self-approval is prevented or explicitly allowed by policy.
  - Amounts are validated and never exposed in logs.
  - Payroll update ownership is explicit; no silent dual write.

## T5-09 — Evaluation UI and accessibility

- **Layer:** `Bplaboral.Web`
- **Depends on:** T5-03…T5-08 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: React evaluation flow (`/app/desempeno`), `Mutations.test.tsx`, axe in CI.
- **Evidence:** `evaluacion_desempeno/evaluacion.php` 995 lines; `competencias.php` 871; `tareas.php` 1,156; `constitution.md:116-122`.
- **Gates:** D-04, D-06, D-07.
- **Tests:** D — n/a; PG — n/a; W — flows; GM — n/a; ETL — n/a; SEC — authz/tenant; A11Y — scans.
- **Acceptance criteria:**
  - Worker/period/objective/task/competency flow is coherent and Spanish.
  - Weight totals, errors, and finalization states are visible and accessible.
  - Keyboard-operable dialogs/tables; no color-only category.
  - Legacy routes redirect.

## T5-10 — Legacy evaluation ETL and quarantine

- **Layer:** `Bplaboral.Infrastructure`
- **Depends on:** T5-01…T5-08 · **Parallel:** no
- **Status:** **Delivered (2026-12-12, RC-2026-12-12)** — implementation and tests in `main`; slice acceptance pending (T5-12). Evidence: `PerformanceImportService` quarantine of placeholders/orphans, `PerformanceImportAndRevisionTests`.
- **Evidence:** 43 matrix/1 evaluation/4 competency/45 objective/91 task/0 revision rows; 33 null objective, 42 null competency; 1 orphan payroll link; 35 links only in matrix.
- **Gates:** **D-01**, **D-04**, **D-06**.
- **Tests:** D — n/a; PG — staged import; W — n/a; GM — sample; ETL — idempotency/counts/checksums/orphans; SEC — PII-safe; A11Y — n/a.
- **Acceptance criteria:**
  - Thin data imports with a completeness report; missing scores stay null.
  - Orphans/placeholder categories quarantined.
  - No invented scores/categories for missing rows.
  - Rerun deterministic.

## T5-11 — Performance golden masters (limited)

- **Layer:** `tests/Bplaboral.TestHarness`, `tests/Bplaboral.IntegrationTests`
- **Depends on:** T5-05…T5-08 · **Parallel:** no
- **Status:** **Delivered (2026-12-13, RC-2026-12-13)** — synthetic-only golden masters for the approved DES-1…DES-6 rules. `t5-11-performance.json` records provenance, formula, one-step half-up rounding, null/zero policy, weight boundaries, explicit no-production-parity evidence (43 matrix rows / 1 evaluation; 42/43 competency scores null; placeholder categories), pending approval and empty exceptions. 7 objective cases (max 1000, mixed/uneven task counts, half-up 797.13, zero-weight objective), 6 competency cases (max 1000, zero-weight, 10-row boundary), 10 category edges (0…1000 with just-below/at boundaries) and 7 rounding cases; 13 rejection cases pin weight totals, empty task lists, quality/rango bounds, count limits and out-of-range categories. The TestHarness campaign recomputes every expected value and proves deterministic capture; a PostgreSQL test seeds unique synthetic payroll entries, creates/rates/finalizes each objective and competency case through `PerformanceEvaluationService`, and compares the persisted scores/labels with `GoldenMasterComparer` (DES-2 unrated blocking included). Test-only; no production formula change and no schema change. Caveat: owner sign-off of expected outputs and exceptions remains pending at T5-12; the legacy data is too thin to claim production parity.
- **Evidence:** `constitution.md:68`, `:131` (golden-master and no-inferred-formula requirements); `PerformanceScoreCalculator` (DES-1…DES-6); `PerformanceEvaluationService`; `PerformanceScoreCalculatorTests`/`PerformanceEvaluationTests`; snapshot data thinness (43 matrix rows / 1 evaluation; 42/43 competency scores null; categories are placeholders). Implementation: `tests/Bplaboral.TestHarness/TestData/GoldenMaster/t5-11-performance.json`, `tests/Bplaboral.TestHarness/GoldenMaster/PerformanceGoldenMasterTests.cs`, `tests/Bplaboral.IntegrationTests/Persistence/PerformanceGoldenMasterPersistenceTests.cs`.
- **Gates:** **D-04**.
- **Tests:** GM — 7 objective + 6 competency + 10 category + 7 rounding cases and 13 rejections; D — same; PG — persisted/finalized evaluations reproduce the fixture, with unrated blocking; W — n/a; ETL — deterministic capture rerun; SEC — n/a (synthetic fixture guard); A11Y — n/a.
- **Acceptance criteria:**
  - Cases are explicitly synthetic where legacy data is insufficient; this is stated, not hidden. **`provenance: synthetic-only` and `legacy_evidence` state the thinness and the no-production-parity claim.**
  - Owner signs expected outputs and any exception. **`exceptions: []`; owner sign-off remains pending at T5-12.**
  - No claim of production parity from a single legacy evaluation. **Stated in the fixture and in this entry.**

## T5-12 — Slice 5 acceptance review

- **Layer:** all
- **Depends on:** T5-01…T5-11 · **Parallel:** no
- **Status:** Blocked by gates
- **Evidence:** plan §4.6 exit criteria.
- **Gates:** D-01, D-04, D-06.
- **Tests:** D — full unit suite; PG — full integration suite; W — full web suite; GM — all slice masters; ETL — import report; SEC — full tenancy/security suite; A11Y — full scans.
- **Acceptance criteria:**
  - Exit criteria pass or explicitly deferred with owner decision.
  - Scoring/category/approval behavior signed.
  - No critical/high security finding.
  - Thin-data limitation documented.

---

## Traceability summary

| Legacy area | Tables | Slice | Primary gates |
|---|---|---|---|
| Company/users/permissions/catalogs | `empresas`, `usuarios`, `permisos`, `paises`, `tipo_*`, `glosario`, `links_interes`, `documento` | S1 | D-06, D-07, D-01 |
| Departments/scales/jobs/valuation | `departamentos`, `tipo_escala_empresarial`, `cargos`, `descripcion_cargos_*`, `valoracioncargos*` | S2 | D-02, D-06/D-07; D-01/D-03 approved |
| Payroll/bands/results | `matriz_nomina`, `periodo`, `matriz_jerarquizacion`, `matriz_resultados` | S3 | D-04, D-05, D-06, D-01 |
| Benefits | `beneficios`, `periodos`, `beneficios_nivel_organizativo`, `nivel_organizativo`, old `matriz_beneficios_*` | S4 | D-04, D-06, D-01 |
| Performance | `competencias`, `objetivo`, `tarea`, `evaluacion_*`, `matriz_desempeno` | S5 | D-04, D-06, D-01 |

## Summary backlog status board

| Slice | Tasks | Ready (pending prerequisites/owner input) | Blocked (gate) | Done |
|---|---:|---:|---:|---:|
| S0 | 15 | 0 | 4 | 11 |
| S1 | 16 | 0 | 16 | 0 |
| S2 | 16 | 0 | 15 | 1 |
| S3 | 16 | 0 | 16 | 0 |
| S4 | 9 | 0 | 9 | 0 |
| S5 | 12 | 0 | 12 | 0 |
| **Total** | **84** | **0** | **72** | **12** |

> Counts cover the 84 top-level tasks only; child tasks created by splits (`T0-05b`, `T0-06a`, `T0-06b`, `T0-11b`, `T0-13b`) are tracked inside their parent and do not change the totals. **T0-06 is counted under Done** because its D-01-independent scope (`T0-06a`) is complete and verified; `T0-06b` remains Blocked on D-01 and is tracked as a child. **Done:** T0-01 (toolchain pin/ADR — SDK `11.0.100` per ADR 0002), T0-02 (solution scaffold/build/test), T0-05 (AppHost/ServiceDefaults + Web startup; readiness follow-up `T0-05b` Done), T0-06a (EF Core/PostgreSQL persistence baseline, 2026-12-06), T0-07 (all seven harness axes, 2026-12-06), T0-08 (synthetic fixture generator and PostgreSQL test load, 2026-12-06), T0-09 (CI/security/dependency/migration gates, 2026-12-06), T0-12 (approved route map and redirects, 2026-12-06), T0-14 (local backup/restore and rollback drill, 2026-12-06), and T0-13 (observability baseline; T0-13b Done). **Ready:** none. **Blocked:** tasks whose named gates/prerequisites remain open, including D-01/D-07/D-08 and all later-slice work. T0-15 (Slice 0 acceptance) remains blocked by D-01 evidence.
