# Remediation of audit findings H-01…M-14 (2026-12-13)

| Field | Value |
|---|---|
| Status | **Engineering remediation complete; evidence and tests in this change set. No slice acceptance, no production action and no cutover.** |
| Scope | The nine technical findings of the static migration audit: H-01, H-02, H-04, H-05, H-08, H-09, H-10, M-12 and M-14 |
| Migrations | 4 additive migrations; the solution total becomes **35** |
| Verification | 968 backend tests (239 unit, 52 harness, 202 integration, 475 web; 0 failed, 0 skipped) and 96 frontend tests; format, drift, scanners and audit clean |
| Data | Synthetic fixtures only. No production data, no PII, no secrets and no `Legacy/` access in this change set |
| Owner sign-off | **Governance amendment A-005 (2026-12-13)** records the owner-approved OPS-1/6/7/10 parameters. No slice acceptance (T0-15/T3-16/T4-09/T5-12) or production authorization is claimed |

## 1. Scope and source

The audit reviewed the PHP→.NET/PostgreSQL migration and rejected production readiness on nine
technical findings plus three open product/governance items. This record covers only the nine
technical findings. It does not re-score any task unit, does not promote anything to `Done`, and
does not close the production-load/cutover authorization (H-03) or the G-02 benefits-by-level implementation (H-07); the OPS-1/6/7 governance contradiction is resolved separately by amendment A-005.

The three items left open for the owner are listed in §6 and were deliberately not implemented.

## 2. Findings and changes

| ID | Finding | Change | Evidence and tests |
|---|---|---|---|
| **H-01** | A rejected evaluation creation persisted the header and then blocked every retry through the DES-7 uniqueness check | `PerformanceEvaluationService.CreateAsync` wraps header, objectives, tasks and competencies in one transaction with `CreateExecutionStrategy`; validation failure rolls back | `Failed_create_does_not_leave_a_partial_evaluation_h1` (PostgreSQL) |
| **H-02** | The base salary was lost: the model stored only the monthly income, the NOM-4 rule was unenforceable and the DES-6 snapshot read `MonthlySalary` | `PayrollEntry.BaseSalary` is a first-class `numeric(18,2)` field; `base ≥ 0` and `base ≤ monthly ≤ annual` are validated; the evaluation snapshot and revision now use `BaseSalary`; the staging CSV and export carry the field | `Base_salary_is_preserved_apart_from_the_monthly_income`, `Base_salary_must_not_exceed_the_monthly_salary`, `Payroll_entry_derives_factor_and_rejects_closed_periods`, `Payroll_import_stages_valid_rows_and_quarantines_rule_violations` |
| **H-04** | The legacy task tracking was missing: planned dates, `logrado`, both opinions, the improvement plan, the three dated reviews and the objective/task edit-delete operations | `PerformanceTask` stores the legacy fields; `PerformanceTaskRevision` persists the three per-task slots (sequence 1–3, date and comment); six commands add/edit/delete objectives and tasks under the draft lock; the React editor exposes them | `PerformanceTaskDetailsTests`, `PerformanceTaskEditingTests`, `PerformanceTaskEditor` (Vitest + axe), `ApiV1CommandEndpointTests` |
| **H-05** | The legacy logout URL redirected to the SPA sign-in screen without ending the session, so the SPA bounced back to the panel | `LegacyRoute.SignsOut` marks `/layouts/logout` and `/destroy_session.php`; the middleware calls `SignOutAsync` before the 302 | `Legacy_logout_signs_out_before_redirecting_h5`, `Ordinary_legacy_redirect_does_not_sign_out` |
| **H-08** | The factor was derived from unrounded input, then the monthly amount was rounded, so the stored factor did not match the stored amounts | All money is normalized half-up at 2 dp before `DeriveFactor`; the stored factor is the factor of the stored amounts | `Amounts_are_normalized_before_the_factor_is_derived_h8`, `Money_is_normalized_half_up_at_two_decimals_h8` |
| **H-09** | A payroll entry could be created in a benefit or evaluation period | `PayrollService.CreateAsync` requires `PeriodKind.Payroll`; new `PayrollOutcome.InvalidPeriodKind` maps to HTTP 400 | `Payroll_entry_requires_a_payroll_period_h9` |
| **H-10** | Benefits could be created or edited in a closed benefit period | Create and update load the period and reject `PeriodStatus.Closed`; new `BenefitOutcome.PeriodClosed` maps to HTTP 409 | `Closed_benefit_period_rejects_create_and_update_h10` |
| **M-12** | The functional replacement for the legacy destructive payroll delete was missing | Logical deactivation (`IsActive`, `DeactivatedAtUtc`, `DeactivatedByUserId`) with explicit reactivation; closed periods reject both transitions; active-only reads exclude the row from indicators, results and exports, while the administrative read shows it; no physical delete | `Deactivation_is_logical_and_reversible_m12`, `Payroll_entry_is_deactivated_logically_and_reactivated_m12` |
| **M-14** | Reopening a period left no actor or event trail | `PeriodAudit` records close and reopen with actor, previous/new status and instant; `GET /api/v1/periods/{periodId}/audits` exposes the trail under `Payroll.Read` + `RolesManage` | `Period_audit_requires_a_real_status_change_and_a_known_action`, `Period_close_and_reopen_are_audited_m14`, `Period_audits_require_a_session`, `Period_audits_require_the_administration_permission` |

## 3. Schema changes

All four migrations are additive and reversible. The project total is **35** migrations.

| Migration | Change |
|---|---|
| `AddPayrollBaseSalary` | `payroll_entries.BaseSalary` and `payroll_import_staging_rows.BaseSalary`, `numeric(18,2)`, default `0` |
| `AddPerformanceTaskDetails` | Six task columns (`StartDate`, `DueDate`, `AchievedPercent`, `EvaluatedOpinion`, `SupervisorOpinion`, `ImprovementPlan`), the `performance_task_revisions` table and its `(TenantId, TaskId, Sequence)` unique index |
| `AddPeriodAudit` | `period_audits` table with the period FK, status columns, actor and `(TenantId, PeriodId, CreatedAtUtc)` index |
| `AddPayrollEntryDeactivation` | `payroll_entries.IsActive` (default `true` so existing rows stay active), `DeactivatedAtUtc` and `DeactivatedByUserId` |

No table or column was dropped, renamed or backfilled with invented values.

## 4. Contract and UI

- **API additions:** `POST/PUT/DELETE /api/v1/performance/{id}/objectives…`,
  `POST /api/v1/performance/{id}/objectives/{objectiveId}/tasks`,
  `PUT/DELETE /api/v1/performance/{id}/tasks/{taskId}`,
  `POST /api/v1/payroll/{entryId}/deactivate`, `POST /api/v1/payroll/{entryId}/reactivate`,
  `GET /api/v1/periods/{periodId}/audits` and the `includeInactive` query on the payroll read.
- **Contract updates:** `ApiPerformanceTaskView` (task fields and reviews), `ApiPayrollEntryView`
  (`baseSalary`, `isActive`) and `ApiPeriodAuditView`.
- **OpenAPI/TypeScript:** `frontend/openapi.json` and `frontend/src/api/schema.d.ts` were
  regenerated from the running application; no hand edits.
- **SPA:** base-salary input and column, task/objective editor and inactive-entry management
  in the operations screen.

## 5. Verification (2026-12-13)

| Check | Result |
|---|---|
| `dotnet restore BPlaboral.slnx --locked-mode` | PASS |
| `dotnet build BPlaboral.slnx -c Release --no-restore -warnaserror` | PASS, 0 warnings |
| `dotnet test BPlaboral.slnx --no-build -c Release --filter "Category!=Accessibility"` (PostgreSQL 18.6, `BPLABORAL_REQUIRE_POSTGRES=1`) | **968 passed, 0 failed, 0 skipped** (239 unit, 52 harness, 202 integration, 475 web) |
| `python3 scripts/verify_trx_results.py TestResults/pr-remediation` | PASS: 968 results, 0 `NotExecuted` |
| `dotnet format BPlaboral.slnx --verify-no-changes --no-restore` | PASS |
| `dotnet ef migrations has-pending-model-changes` | PASS: no pending model changes |
| Frontend `tsc --noEmit`, `eslint .`, `vitest run`, `vite build` | PASS; 96 tests |
| `npm audit --audit-level=high` | 0 vulnerabilities |
| `npm run generate:api` | PASS (no contract drift) |
| `scripts/test_scanners.py`, `scripts/scan_secrets.py`, `scripts/scan_pii.py`, `scripts/check_table_dispositions.py`, `scripts/test_reconcile_evidence.py` | PASS |
| `git diff --check` | PASS |

## 6. Status of the audit items outside the nine findings

These are tracked separately from the nine findings; none is claimed as an owner acceptance
beyond amendment A-005.

| Item | State | Reason |
|---|---|---|
| **H-03** — operational payroll import | Open | Production load/merge is deferred pending `G-EVID` authorization; the staging path exists but was not activated |
| **H-07** — benefits by level | **Delivered for the level axis (2026-12-13); T4-02 catalog open** | T4-01 (`OrganizationalLevel`) and T4-04 (`BenefitLevelAssignment`) are implemented with tenant scoping, ordered/unique levels, active-only assignment and a closed-period freeze; T4-06 renders the axis. The independent cross-period catalog (T4-02) remains deferred and is not claimed. No slice acceptance (T4-09) is claimed |
| **H-06/M-15** — governance | **Resolved by A-005 (2026-12-13)** | `constitution.md` now records OPS-1 (DigitalOcean, USD 20/month, named operator), OPS-6 (RPO 15 days / RTO 4 h) and OPS-7 (7-day retention, no WAL/PITR), and closes the OPS-10 budget/operator inputs. OPS-2/3/4 are marked superseded in effect pending a re-decision; the G-EVID evidence pack is distinguished from the open production-load/cutover authorization |

**H-07** was implemented on 2026-12-13 after the owner authorized the benefit level axis. The
period-row benefit model is preserved; levels and assignments are added around it. The change set
includes the 36th additive migration (`AddBenefitLevels`), OpenAPI/TypeScript regeneration, the
levels panel and per-benefit assignment UI with axe coverage, and unit, integration, web and frontend
tests. The independent catalog (T4-02) remains deferred, so H-07 is closed for the level/matrix
relation only.

**H-06/M-15** is resolved by the owner-approved amendment A-005: OPS-1/6/7/10 now match the runbook values, OPS-2/3/4 are explicitly superseded in effect pending a re-decision, and the G-EVID evidence pack is distinguished from the still-open production-load/cutover authorization. No slice acceptance, production authorization, cutover, ETL production load or `Legacy/` access is claimed or performed by this change set.

## 7. Residual technical notes

- The task reviews record `UpdatedAtUtc` but not the actor; an actor column is a small follow-up
  if the owner wants per-user traceability on task edits.
- `PerformanceImportService` imports evaluation scores only. Historical legacy task details
  (`logrado`, opinions, plans, reviews) are not part of the current synthetic ETL; production ETL
  remains deferred by G-08.
- Deactivation is logical: the row and its amounts remain queryable by administrators, which is
  the intended reconciliation behavior, and it is excluded from operational reads by default.
