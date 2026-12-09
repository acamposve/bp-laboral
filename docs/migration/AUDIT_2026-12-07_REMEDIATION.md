# Audit 2026-12-07 — Remediation and Decision Readiness

| Field | Value |
|---|---|
| Status | **Executed remediation and decision-preparation audit — no decision gate signed, no business functionality implemented, PR #27 not merged** |
| Date | 2026-12-07 |
| Scope | Repository/Git state, backlog and plan reconciliation, legacy dump resolution, .NET SDK environment, untracked governance files, independent PR #27 review, D-06/D-07/D-02/D-08 decision dossiers |
| Governing documents | [`constitution.md`](../../constitution.md) (binding; amendments A-001, A-002); ADR [`0001`](../adr/0001-pin-dotnet-lts.md) and ADR [`0002`](../adr/0002-sdk-11-0-100-pin.md); [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md); [`TASK_BACKLOG.md`](./TASK_BACKLOG.md) |
| Authorities | Prior audit [`AUDIT_2026-12-06.md`](./AUDIT_2026-12-06.md); owner decisions D-01-FINAL-003, D-03-GRADE-DERIVATION-001, T2-08-SCORE-PURE-001, T2-08-PERSISTENCE-001, T0-12-ROUTES-001 |
| Changes made | Documentation reconciliation, dump-path resolution hardening and tests, local-SDK documentation note, this report. **No source/business code, schema, package version, gate, task acceptance, or legacy evidence was changed; no SQL dump was added to Git.** |
| Branch | `chore/audit-2026-12-07-remediation`, created from `fed1c53` (PR #27 head). PR #27 and `main` were not modified. |

> **No PII or secrets.** This report contains schema names, aggregate counts, hashes, file/line citations, and configuration key names only. No worker/company names, salaries, documents, passwords, keys, connection strings, or dump row values are reproduced. `Legacy/` remains untracked (`git ls-files Legacy` → 0 files; `.gitignore:496`).

---

## 1. Executive summary

**Bottom line.** The project is internally consistent after the corrections in §13, builds cleanly, and passes its full backend suite against PostgreSQL. It is **not** ready to start Slice 1: the critical path is still two owner decisions (D-06 tenant policy and D-07 permission mapping), plus a third decision (D-02) to finish valuation/grade persistence. Production remains unsafe and unauthorised (D-08). PR #27 is a correct, in-scope implementation of the approved D-03 lookup semantics and can be approved, but it was not merged and the approval is the owner's.

**Verified facts**

- Task units: **84 top-level + 6 child = 90**. **16 Done (17.8%)**, **71 Blocked**, **2 Ready** (T0-06b, T0-15), **1 Split** (T0-06). Slice 0: **15 of 21 units (71.4%)**; business slices S1–S5: **1 of 69 (1.4%)**, only T2-08. **No slice has owner-signed acceptance.**
- All 16 Done units are merged into `origin/main`; **zero** task completions exist only on an unmerged branch. PR #27 is a **change set awaiting review**, not a completed task.
- `main` = `386af8d`; PR branch head = `fed1c53` (one commit ahead; PR #27 open, mergeable, both required checks pass).
- Build: 0 warnings / 0 errors. Backend tests with PostgreSQL: **130 passed, 0 failed, 0 skipped**. Format, secret/PII scans, disposition check, and evidence `--check` pass.
- Legacy dump: `Legacy/u790948797_sidecoms (2).sql`, **3,790,236 bytes**, SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`, 74 tables, 19,078 parsed rows; untracked and ignored.
- SDK: system `dotnet` resolves only **10.0.115**; the pinned **11.0.100** is installed user-locally at `$HOME/.dotnet` and is not on `PATH`.

**Findings summary**

| Severity | Count | Items |
|---|---:|---|
| Critical | 0 | — |
| High | 2 | Stale D-01 blockers masked Slice 0 readiness (corrected); untracked agent-governance files conflict with the constitution's mandatory report format (open recommendation) |
| Medium | 4 | Hardcoded dump filename broke the evidence check locally (corrected); local SDK/PATH mismatch (open, environment-only); PR #27 lacks scale-invariant validation (follow-up); D-08 validation checks subsystems that do not exist (open, by design of T0-11b) |
| Low | 4 | Child-count and `char(1)` column-count inaccuracies (corrected); PR #27 test gaps at score 0 / single-match overlap; no-newline-at-EOF; tool-specific naming in governance files |

**Recommendations (not approvals)**

1. Owner merges or rejects PR #27 (auditor recommendation: **APPROVE**, no blocking defect).
2. Owner signs **D-06** and **D-07** first; they block Slice 1 and therefore every later slice.
3. Owner signs **D-02** to unblock T2-09/T2-10/T2-11, and separately approves the T0-06b data conventions and the T0-15 acceptance review.
4. Owner decides what to do with `.github/copilot-instructions.md` and `.github/prompts/auditar-ciclo.prompt.md`; do not commit them unchanged.
5. D-08 should **not** be approved yet; the evidence supports local/CI only.

---

## 2. Repository and Git state

**Verified fact.** The working tree is the PR #27 branch, so the remediation work was moved to a separate local branch before any commit.

| Item | Value |
|---|---|
| Current branch | `chore/audit-2026-12-07-remediation` (created from `fed1c53`) |
| `HEAD` | The remediation commit on this branch (`docs: reconcile 2026-12-07 status and harden dump resolution`); parent `fed1c53` (the D-03 commit) |
| `origin/main` | `386af8d096bc37e1bb9d177e812eb22bdacf289c` — merge of PR #26 |
| Divergence | Branch is **2 commits ahead** of `origin/main` (`fed1c53` plus this remediation commit); `main` has no commits missing from the branch |
| PR #27 | `D-03: pure grade derivation and explicit lookup states`; base `main`, head `feat/d-03-grade-derivation`; +324/−29, 7 files; `MERGEABLE` / `CLEAN`; review decision empty; both checks pass |
| Legacy tracking | `git ls-files Legacy` → **0**; `git check-ignore -v "Legacy/u790948797_sidecoms (2).sql"` → `.gitignore:496:/Legacy/` |
| Unintended changes | None identified. The only untracked paths before remediation were `.github/copilot-instructions.md` and `.github/prompts/`; the remediation adds `scripts/test_reconcile_evidence.py` and this report. |

**Inference.** Because the remediation branch is based on PR #27's head, a pull request from it would include the D-03 commit. That is intentional: the reconciled documentation already incorporates D-03's approved status. It is not merged or pushed, and PR #27's own refs are untouched.

---

## 3. Backlog reconciliation

The following inconsistencies were verified against the files and corrected in [`TASK_BACKLOG.md`](./TASK_BACKLOG.md) (v0.26 → **v0.27**) and [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md) (v0.26 → **v0.27**). No task scope, acceptance criterion, or gate was changed.

### 3.1 Child-task count

- **Verified fact:** the backlog contains **6** child tasks — T0-05b, T0-06a, T0-06b, T0-07a, T0-11b, T0-13b — not 5. The header said "plus 5 child tasks".
- **Correction:** header now states **6 child tasks … = 90 units**; the completion accounting uses 90.

### 3.2 Slice 0 accounting (15/21)

- **Verified fact:** Slice 0 has 15 top-level tasks + 6 child tasks = **21 units**; 15 are Done (10 top-level: T0-01, T0-02, T0-03, T0-05, T0-07, T0-08, T0-09, T0-12, T0-13, T0-14; 5 children: T0-05b, T0-06a, T0-07a, T0-11b, T0-13b).
- **The 6 open units were not accounted for.** They are now listed explicitly in the new "Slice 0 remainder" table:

| Unit | Status | Remaining blocker | Next action |
|---|---|---|---|
| T0-04 | Blocked | Production authorization; optional per D-01-FINAL-003 | Owner may waive the refresh |
| T0-06 | Split | Parent closes only when **T0-06b is Done** (both children Done; first business migration exists). T0-06b exists as a task; its existence does not close the parent | Complete T0-06b after owner approval of the conventions |
| T0-06b | Ready | Owner approval of data conventions; no migration written | Approve conventions, schedule migration |
| T0-10 | Blocked | D-07 | Owner decision D-07 |
| T0-11 | Blocked | D-08; T0-11b subset Done | Owner decision D-08 |
| T0-15 | Ready | Owner acceptance review | Schedule/record acceptance; T0-04 is not a precondition |

### 3.3 T0-06b and D-01

- **Verified fact:** T0-06b said "Blocked (D-01 schema content)", but D-01-FINAL-003 signed all 74 dispositions (41 keep / 0 owner-confirmation / 33 dead/archive) and closed D-01 on 2026-12-06.
- **Correction:** T0-06b is now **Ready**, with the remaining prerequisite stated precisely: owner approval of the data conventions that T0-06a explicitly deferred to T0-06b (`PERSISTENCE_BASELINE.md`; `TASK_BACKLOG.md` T0-06a). T0-06, T2-06 and T2-07 were corrected the same way; no task was marked Done.

### 3.4 T0-15 acceptance

- **Verified fact:** T0-15 was "Blocked (T0-04 optional operational refresh)". D-01-FINAL-003 records T0-04 as **optional**, not a precondition, and T0-15's own criteria require an owner acceptance review.
- **Correction:** T0-15 is **Ready (owner acceptance review)**. It is **not** accepted, and Slice 0 remains unaccepted until the owner signs it.

### 3.5 Completion accounting (the five categories)

A unit is Done only when the backlog records evidence; implementation on an unmerged branch does not count. The full table is now in the backlog; summary:

| Category | Units | Basis |
|---|---:|---|
| Done **and merged into `main`** | **16 / 90 (17.8%)** | All 16 Done units are ancestors of `origin/main` |
| Done **only in a working branch** | **0** | PR #27 adds the D-03 service/decision but marks no task Done |
| **Awaiting review** | **0 tasks; 1 change set** | PR #27 (green, unmerged) |
| **Blocked by an open decision gate** | **65** | Status cites D-02, D-04, D-05, D-06, D-07 or D-08 |
| **Blocked by an unmet prerequisite only** | **6** | T0-04, T2-06, T3-16, T4-09, T5-09, T5-12 |
| **Accepted as complete** | **4 owner-signed tasks; 0 slices** | T0-01 (ADRs), T0-03 (D-01), T0-12 (route approval), T2-08 (T2-08 decisions) |
| Ready (owner input/acceptance) | 2 | T0-06b, T0-15 |
| Split parent | 1 | T0-06 |

**Inference.** "Accepted as complete" is used narrowly: a signed owner artifact exists for the four tasks listed. The other 12 Done units are supported by recorded command evidence and CI runs, but do not have a separate slice-acceptance signature. **No slice has been accepted.**

### 3.6 Other documentation corrections

- `MIGRATION_PLAN.md` §0 and §2.3 still described the table map as missing/Open; both are now explicitly superseded by a dated note pointing to D-01-FINAL-003 and T0-03 Done.
- §1.4 (recommended actions) and §8 (wave status) were updated for the same reason.
- §6.2 G-EVID was corrected from "36/11/27" to "signed and closed 41/0/33; migration reports still absent".
- §2.9 said the 30 permission columns are "29 `char(1)` plus `p_departamentos`"; the DDL has **28 `char(1)`, `p_editarcompe char(11)`, `p_departamentos varchar(1000)`**. The sentence was corrected and a dated note records the separate code-classification correction (21 route guards, 3 save-only guards, 1 scope, 1 menu-only, 4 unused — see §9).
- The backlog's "Changes made" row was prepended with the 0.27 entry; no historical entry was removed.

---

## 4. Legacy evidence reconciliation

### 4.1 Actual file

| Check | Result |
|---|---|
| Disk path | `Legacy/u790948797_sidecoms (2).sql` |
| Documented path | `Legacy/BPlaboral_database_dump.sql` (does not exist on this workstation) |
| SHA-256 | `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a` — **matches** the recorded value |
| Size | 3,790,236 bytes |
| Tables | 74 `CREATE TABLE`; 19,078 parsed rows |
| Git | Untracked; `git check-ignore` matches `.gitignore:496:/Legacy/` |

**Verified fact.** Content is identical to the documented snapshot; only the filename differs locally. **Inference.** The rename recorded in `AUDIT_2026-12-06.md` was performed on a different workstation (the audit was executed on Windows); this Linux checkout still has the phpMyAdmin export name.

### 4.2 Resolution mechanism (implemented)

`scripts/reconcile_legacy_evidence.py` v1.1.0 now resolves the dump in this order:

1. explicit `--dump <path>`;
2. `BPLABORAL_LEGACY_DUMP` environment variable;
3. canonical `Legacy/BPlaboral_database_dump.sql`;
4. documented export alias `Legacy/u790948797_sidecoms (2).sql`.

If none exists, the error names the tried paths, the environment variable, and `--dump`. The generated template records the **canonical evidence label** and the content **SHA-256**, so `--check` stays stable whichever alias supplied the bytes; an explicitly supplied non-alias path is recorded as given. Unknown filenames are not accepted by default. The dump is never written, moved, or tracked.

### 4.3 Tests and guarantees

- New `scripts/test_reconcile_evidence.py` covers 7 cases: explicit > env; env used when no explicit; canonical preferred; alias fallback; missing → canonical; alias keeps canonical label; explicit path keeps its label. **7/7 pass.**
- CI's backend job now runs both `test_scanners.py` and `test_reconcile_evidence.py` (`.github/workflows/backend-quality.yml`; `CI_GATES.md` §2).
- `python3 scripts/reconcile_legacy_evidence.py --check` — **PASS** (`74 tables, 19078 rows, all UNRESOLVED; dump resolved from Legacy/u790948797_sidecoms (2).sql`).
- Explicit `--dump` and env-var invocations — **PASS**.
- `python3 scripts/check_table_dispositions.py` — **PASS** (74 tables; keep=41, dead/archive=33; template unchanged).
- No existing guarantee was weakened: all-`UNRESOLVED` generator, canonical template bytes, digest, and 74-table expectation are unchanged.

**Recommendation (owner).** Either leave the alias in place (supported) or rename the file to the canonical name; both are content-preserving. Do **not** add it to Git.

---

## 5. SDK and environment findings

### 5.1 Verified facts

| Check | Result |
|---|---|
| `dotnet --version` (PATH) | **FAIL** — `A compatible .NET SDK was not found … Requested: 11.0.100` |
| `dotnet --list-sdks` (PATH) | `10.0.115 [/usr/lib64/dotnet/sdk]` only |
| `readlink -f /usr/bin/dotnet` | `/usr/lib64/dotnet/dotnet` |
| `~/.dotnet/dotnet --version` | **11.0.100** |
| `~/.dotnet/dotnet --list-sdks` | `11.0.100 [/home/alexcampos/.dotnet/sdk]` only |
| `PATH` | `~/.npm-global/bin:~/.local/bin:~/bin:/usr/local/bin:/usr/bin` — **no `~/.dotnet`** |
| `global.json` | `sdk.version = 11.0.100`, `rollForward = latestPatch`, `allowPrerelease = false` |
| CI | `.github/workflows/backend-quality.yml` uses `actions/setup-dotnet` with `11.0.x`; CI is unaffected |
| `/etc/dotnet/install_location` | `/usr/lib64/dotnet` (system install only) |

**Inference.** The repository is correct; the workstation has two installs. The system muxer only looks under its own root, so it cannot satisfy a `global.json` pin that exists only in `$HOME/.dotnet`. The prior audit's `dotnet --version → 11.0.100` statement was true on the machine where the audit ran, not here.

### 5.2 Smallest reproducible solution

- **Per-shell (recommended, no system change):** `export PATH="$HOME/.dotnet:$PATH"` (optionally `export DOTNET_ROOT="$HOME/.dotnet"` for tools), then verify `dotnet --version` → `11.0.100`.
- **Persistent, user-level:** add the same `export` to `~/.bashrc` after the existing `PATH` block. This is user configuration, not a repository or system change.
- **Do not** install/symlink into `/usr/local/bin` or downgrade `global.json`; either would hide the pin or change an approved decision.
- **Repository-level correction:** only documentation was justified. [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md) §2.1 now states the requirement, the `PATH` command, the verification, and that `global.json` must not be edited.
- **Alternative (not recommended):** a wrapper `scripts/dotnet` that prefers `$HOME/.dotnet/dotnet`; it adds a non-standard invocation path and hides the environment issue from tooling.

---

## 6. Governance file review

### 6.1 `.github/copilot-instructions.md` (untracked)

**Content.** General quality criteria (scope, regressions, security, tests) and a mandatory audit output format (`DECISIÓN: APROBAR|AJUSTAR|BLOQUEO` plus `SIGUIENTE_PROMPT_DEEPSEEK`) activated only by `/auditar-ciclo`.

**Consistency.** The quality criteria are compatible with the constitution. The mandatory output format **conflicts** with `constitution.md` §9, which requires every planning/implementation report to end with the structured `## Verification & Blockers` section. The file does not mention the constitution, ADRs, decision gates, A-002 (synthetic-only fixtures, `Legacy/` never committed), or the no-PII/no-secret rules. It names one vendor/tool ("DeepSeek") as the agent.

**Recommendation.** **Do not commit as-is.** Either keep it local as a personal workflow aid, or amend it before versioning: declare `constitution.md` binding and superior, require the §9 section **in addition to** the audit decision block, add the A-002/PII rules, and replace "DeepSeek" with "the implementation agent". This is an owner decision; it is not required to progress the migration.

### 6.2 `.github/prompts/auditar-ciclo.prompt.md` (untracked)

**Content.** Copilot agent-mode prompt that audits `#changes`/`#problems` and mandates the same two output sections.

**Consistency.** Same conflict as §6.1, plus a hard dependency on Copilot-specific `#changes`/`#problems` context that no other agent can resolve, and a role restriction ("exclusively as auditor") that does not match the root agent's remediation duties.

**Recommendation.** Keep untracked, or generalize it (explicit file list, constitution reference, §9 section, no tool-specific placeholders). Do **not** commit unchanged; it would be unusable outside Copilot and could override the constitutional report contract.

**No conflict with security requirements was found** in either file, but both omit the constitution's security/PII rules; omission is a risk if they become the default instructions.

---

## 7. PR #27 independent review

**What was reviewed.** `git diff origin/main...HEAD` (7 files, +324/−29): the D-03 decision record, two Domain files, one test file, and documentation updates (`constitution.md`, plan, backlog). CI status was checked but not treated as proof.

### 7.1 Findings

| ID | Severity | Finding | Evidence | Required action |
|---|---|---|---|---|
| P-1 | Medium | `GradeScale`/`GradeBand` have no invariants: `Minimum > Maximum`, empty grade token, or bands outside `0..1000` are accepted. A malformed scale can silently yield `ScaleGap`/`NoGrade` instead of a data error. | `GradeDerivation.cs:34-38`; `GradeDerivationService.cs:46-58` | Validate at the T2-03 scale aggregate (not in this pure service); add a T2-11 test that a malformed scale is rejected before derivation. **Not blocking PR #27**: D-03 has no `InvalidScale` state and the service deliberately does not repair data. |
| P-2 | Medium | `GradeScale.Bands` is dereferenced without a null guard; a `null!` list throws `NullReferenceException` instead of a domain result. | `GradeDerivationService.cs:39` | Add a guard/constructor invariant when the scale aggregate exists. Non-blocking for the same reason. |
| P-3 | Medium | Company/tenant identity is absent from `GradeScale`; the service cannot prove it is using the cargo's company scale, although D-03 specifies "la escala vigente de la empresa". | `GradeDerivation.cs:37`; D-03 decision record | T2-11 must pass a scale loaded for the cargo's company+category and persist the scale identity/fingerprint; add an integration test. Non-blocking for a pure function. |
| P-4 | Low | Precedence: `InvalidCategory` is checked before `NotCalculable`, so an incomplete valuation with an invalid category reports `InvalidCategory`. Not specified by D-03. | `GradeDerivationService.cs:16-24` | Document the precedence or reorder; add a test. |
| P-5 | Low | Test gaps: no case for a valid score of `0`, and no case where overlapping bands match only one band (must still derive). | `GradeDerivationServiceTests.cs:22-129` | Add both cases. |
| P-6 | Low | Both new C# files end without a newline. | `GradeDerivation.cs:44`; `GradeDerivationService.cs:75` | Cosmetic; fix when touched. |
| P-7 | Low | `GradeScoreSource.Incomplete` mixes "source" with "calculability state"; future persistence mapping must not treat it as a score source. | `GradeDerivation.cs:19-24` | Resolve the enum contract in T2-11. |

**Positive verification**

- Inclusive bounds (`230`, `615`, `616`, `1000`) and the two documented gaps (`679` admin; `524–526` workshop) are tested and correct.
- Overlapping bands return `AmbiguousGrade`; no row-order/ID tie-break exists.
- `ScaleMissing`, `InvalidCategory` (including scale/category mismatch), `NoGrade` for null/out-of-range, and `NotCalculable` for incomplete detail all return `Grade` = null and `Provenance` = `None`.
- Direct scores derive with `DerivedFromDirectScore`; no factor breakdown is invented.
- Integer-only contract; no arithmetic, EF, HTTP, or Aspire dependency; Domain architecture test still passes.
- Scope discipline: no persistence, no UI, no re-grade, no task marked Done; T2-11 remains Blocked on D-02. D-03's re-grade clause is explicitly out of scope in the signed decision.
- Documentation changes are limited to D-03 status/evidence; no unrelated backlog status was altered.

### 7.2 Recommendation

**APPROVE** — no Critical or High defect, and the implementation matches D-03's signed scope. P-1…P-3 are follow-ups for T2-03/T2-11, not reasons to block a pure lookup service. P-4…P-7 are polish. **Do not merge** in this cycle; the owner decides. If the owner prefers zero follow-ups on the branch, only P-5 (two tests) is cheap enough to request before merge.

---

## 8. D-06 decision dossier — Tenant model

**Status: OPEN. Prepared, not approved.** Evidence: dump/legacy code; aggregate counts only.

### 8.1 Verified facts

- `empresas` is the only company registry: 91 rows, IDs 2–104, **no rows 0 or 1**; `id_empresa` is `NOT NULL` in 18 tables; the dump declares **no foreign keys and no tenant index**.
- **83 is hybrid.** Of 467 kept rows on 83, 237 are in four shared-read catalogs (`competencias` 70, `tipo_sector_empresa` 98, `productos_servicios` 14, `glosario` 55) and **230 are ordinary operational rows** (5 users, 56 cargos, 30 departments, 48 payroll, 17 benefits, 6 periods, 7 levels, 10 documents, 49 links, 2 hierarchy/results). The 83 company row is a complete 33-column profile.
- **0 is unassigned.** 784 kept rows on 0; 778 are operational (202 cargos, 110 departments, 152 payroll, 258 links, 56 users, …); no company row exists; login redirects a 0 user to onboarding. Registration omits `id_empresa` (implicit 0) and onboarding creates a new company.
- Shared read is implemented as the literal predicate `id_empresa = 83 OR <session tenant>` in exactly six queries (`actividades`, `cargos`, `competencias`, `evaluacion_desempeno`, `glosario`, `productos-servicios`). The glossary **view** uses own-tenant only, so the two screens already disagree.
- UI hides edit/delete for foreign rows, but server update/delete statements are by bare `id` (IDOR); `sectores`/`frecuencias` global-catalog writes require only `p_setup`, with an 83-only **UI** gate.
- Tenant context comes from the login session; no request parameter sets it. Department scope is ANDed with tenant scope in main queries and is not a substitute.
- Tenant 1 has 3 payroll rows and no company/users; 11 permission rows reference missing users, including one `id_usuario=0` row with all flags.

### 8.2 Inference and gaps

- **I-1:** 0 means "account without a company yet", not a customer tenant.
- **I-2:** 83 is the catalog-owner account that also accumulated operational data; "shared catalog tenant" is true per catalog, not per tenant. A blanket `SharedCatalog ⇒ visible to all` rule would expose 230 operational 83 rows.
- **I-3:** The `83 OR` predicate is an undocumented sharing hack; no table records "this row is shared".
- **Gaps:** owner intent for 83's operational rows; tenant 1; the 11 orphan permission rows; fresh production snapshot (all 2024-04-26); whether 83 needs a platform role.

### 8.3 Candidate models

| Model | Shape | Trade-offs |
|---|---|---|
| **A. `TenantKind`** | `Tenant(kind = Customer/SharedCatalog/Unassigned)`, all rows `TenantId NOT NULL` | Simple, preserves IDs/counts, matches T1-01; makes 0 a tenant row; a kind alone cannot express per-catalog sharing |
| **B. Nullable tenant + row scope** | `TenantId NULL` plus `RowScope` | Explicit "no tenant"; nullable FK weakens integrity; scope duplicated per row |
| **C. Catalog registry** | `Catalog(scope = Global/Shared/Customer)`; rows FK `TenantId`; sharing declared per catalog | Models reality; more joins/migration work; 83 operational rows still need a kind |
| **D. Quarantine schema** | 0 rows into `legacy_unassigned_*` | Strongest isolation; loses live parity for 0 payroll/links |

### 8.4 Recommendation

**A + C-lite:** `TenantKind` plus a small catalog registry with `Global/Shared/Customer` scope. Keep 83 as `SharedCatalog` (platform-role login only) and 0 as `Unassigned` (no customer login); share only the four observed catalogs read-only; keep every business row `TenantId NOT NULL`; do **not** implement `kind == SharedCatalog ⇒ globally visible`.

### 8.5 Required decisions

| ID | Decision |
|---|---|
| D-06.1 | What 83 is; whether its 5 users may log in and to what |
| D-06.2 | What 0 is; whether its 784 rows are imported, quarantined, or archived |
| D-06.3 | Which catalogs are shared and read-only; exclusion of 83's 230 operational rows |
| D-06.4 | Who may mutate shared rows; whether customers may create private rows; no copy-on-read |
| D-06.5 | Tenant identity vs company profile; FK target; retain IDs 83/0 |
| D-06.6 | Per-table disposition for 0/83, tenant 1, orphan permissions, documents/links/benefits |

**Constraints until signed:** shared 83 rows read-only; 0 denied in customer flows; no 83-as-customer login; no deletion of exceptional rows.

---

## 9. D-07 decision dossier — Permission catalog and mapping

**Status: OPEN. Prepared, not approved.**

### 9.1 Verified facts

- `permisos`: 34 columns = `id_permiso`, `id_usuario`, **30 `p_*`**, timestamps. The 30 are **28 `char(1)`**, `p_editarcompe char(11)`, `p_departamentos varchar(1000)`; 100 rows, 91 users, 3 roles, 11 orphan permission rows, 2 users without a row.
- Login copies every flag into `$_SESSION['permisos']`; `layouts/session.php` redirects unless the section flag equals 1; missing keys fail closed. **Page-level only**, no object-level authorization.
- **Fail-open:** `/cargos/` and `/departamentos/` without `ca` leave `$seccion` unset and bypass the gate.
- **Session-stale grants:** editing another user's permissions does not refresh their session; revocation applies at next login.
- **Only 21 flags + `p_departamentos` are writable** by user administration; `p_setup`, `p_cargos`, `p_descripcion`, `p_valoracion`, `p_matrices`, `p_tablas`, `p_perfiles`, `p_editarcompe` are never updated. Registration grants all 29 non-`p_editarcompe` flags `1`, including `p_setup` and `p_departamentos='1'`.
- **Generic save gates** permit cross-category writes; `p_departamentos` gates `departamentos/save.php`, so a scope column acts as a write permission; department update/delete have no tenant predicate.
- **No RBAC:** `roles` has 3 rows, 5 columns, no role column anywhere, and zero PHP references; `usuarios.id_parent` and `menuacceso` have no authorization use. Grants are per user; permissions are not tenant-scoped.
- **Department scope** is a comma string: 62 empty, 38 non-empty, only 15 contain commas, 21 are literal `'1'`, 1 `'257'`, 1 corrupted `'p_documentos'`; 80 invalid tokens; one resolves to another tenant. It is concatenated into `IN (...)`, an injection surface; creating/importing a department self-grants its ID.
- **Trial/registration:** 30-day `prueba` user, no company, all flags; no email verification, plan, subscription, or server-side expiry (client-side alert only); login ignores `status`, `verificado`, and `prueba`.
- **Passwords:** reversible AES-256-CBC with hard-coded key/IV; 44 reversible, 38 bcrypt-prefixed, 9 other; no `password_hash`/`password_verify`; no CSRF; PDO errors echo.
- **The 22+8 split is not traceable.** Only `constitution.md:65` asserts it. Three different partitions fit the arithmetic; none is authoritative. The plan itself says the split is not in the workspace.

### 9.2 Complete 30-column inventory

Classification: **E-route** = page `$seccion` gate; **E-save** = write-endpoint only; **Scope** = data filter; **Menu** = menu visibility only; **Unused** = no authorization reference.

| # | Column | Refs | Class | Evidence (representative) |
|---:|---|---:|---|---|
| 1 | `p_setup` | 26 | E-route (super-flag) | `actividades/index.php:2`; `layouts/menu.php:132` |
| 2 | `p_usuarios` | 11 | E-route | `usuarios/index.php:2` |
| 3 | `p_departamentos_adm` | 22 | E-route | `departamentos/index.php:3` |
| 4 | `p_departamentos_taller` | 22 | E-route | `departamentos/index.php:6` |
| 5 | `p_cargos` | 3 | E-save | `cargos/save.php:2`; `cargos/buscar_grado.php:2` |
| 6 | `p_cargos_adm` | 22 | E-route | `cargos/index.php:4` |
| 7 | `p_cargos_taller` | 22 | E-route | `cargos/index.php:15` |
| 8 | `p_descripcion` | 3 | E-save | `cargos/savedescripcion.php:4` |
| 9 | `p_descripcion_adm` | 22 | E-route | `cargos/index.php:7` |
| 10 | `p_descripcion_taller` | 22 | E-route | `cargos/index.php:18` |
| 11 | `p_escalas` | 22 | E-route | `escalas/index.php:2` |
| 12 | `p_valoracion` | 1 | Unused | registration insert list only |
| 13 | `p_valoracion_adm` | 22 | E-route | `cargos/index.php:10` |
| 14 | `p_valoracion_taller` | 22 | E-route | `cargos/index.php:21` |
| 15 | `p_matrices` | 1 | Unused | registration insert list only |
| 16 | `p_nomina` | 34 | E-route | `matriz-nomina/index.php:2` |
| 17 | `p_jerarquizacion` | 26 | E-route | `matriz-jerarquizacion/index.php:2` |
| 18 | `p_resultados` | 28 | E-route | `matriz-resultados/index.php:2` |
| 19 | `p_beneficios` | 24 | E-route | `beneficios/index.php:2` |
| 20 | `p_tablas` | 1 | Unused | registration insert list only |
| 21 | `p_links` | 22 | E-route | `links/index.php:2` |
| 22 | `p_glosario` | 22 | E-route | `glosario/index.php:2` |
| 23 | `p_perfiles` | 2 | E-save | `empresa/save.php:2` |
| 24 | `p_perfil_organizacion` | 21 | E-route | `empresa/index.php:2` |
| 25 | `p_perfil_usuario` | 22 | E-route | `perfil-usuario/index.php:2` |
| 26 | `p_view_links` | 16 | E-route | `view-links/index.php:2` |
| 27 | `p_view_glosario` | 21 | E-route | `view-glosario/index.php:2` |
| 28 | `p_departamentos` | 166 | Scope | `usuarios/class.crud.php:259-270`; `cargos/class.crud.php:42-56` |
| 29 | `p_documentos` | 18 | Menu-only | `layouts/menu.php:212,618`; pages require `p_setup` |
| 30 | `p_editarcompe` | 0 | Unused | `char(11)`; no reference |

Taxonomy: **21 E-route + 3 E-save + 1 Scope + 1 Menu + 4 Unused = 30.**

### 9.3 Modeling alternatives

| Option | Advantages | Costs |
|---|---|---|
| A. Flag-per-policy 1:1 | Maximum traceability, cheap migration | Preserves super-flags/coarse grants; still needs resource/tenant/department checks |
| B. Resource/action policies | Default-deny, testable matrix, category/object scope | Semantic decisions not evidenced by legacy; risk of over/under-grant |
| C. Role presets | Better admin UX | No legacy roles; invents them; not a mapping substitute |

**Recommendation (not approval): hybrid B + compatibility projection.** Canonical policies `Permisos.{Resource}.{Action}`; each legacy flag maps to zero/one/several policies; a derived `Legacy.Permiso.{flag}` claim is for migration/reporting only and never authorizes alone. `p_departamentos` becomes a relation, not a policy. A signed catalog row is required per policy/flag; CI should enumerate all 30 and fail on an unmapped column.

**Mandatory default-deny and test matrix:** unauthenticated → 401/redirect; cross-tenant read/write/export/upload/background → 403/404; 83 read allowed/write denied; 0 denied; department A1 ↛ A2; empty/forged department list denies; category mismatch denies; expired trial/inactive user denies every request; revoked permission denies on next request; missing/unknown/duplicate permission row denies; no self-escalation; legacy `ca`-less URL bypass denies; `p_documentos=1` without `p_setup` grants nothing.

### 9.4 Required decisions

1. The 22/8 partition (name every member) or a superseding partition.
2. Canonical 30-row mapping (resource.action, category, default, migration rule).
3. `p_setup`: keep as super-policy or split.
4. Department relation, empty-list semantics, migration/quarantine of 38 non-empty lists and 80 invalid tokens, grant authority.
5. Trial duration/default grants/verification/status/server-side expiry/tenant creation.
6. Legacy password bridge scope, forced rehash/reset, sunset, inactive/pending accounts.
7. Roles: retire or introduce presets; who may grant what; no self-escalation.
8. Unknown/`p_editarcompe` disposition and preservation of all 30 columns.
9. Audit events and sign-off of the cross-tenant/department matrix.

---

## 10. D-02 decision dossier — Grade and valuation persistence

**Status: PARTIALLY APPROVED for T2-08; remaining scope OPEN. Prepared, not approved.**

### 10.1 Verified facts

- `cargos`: `puntaje int`, `grado varchar(255)`, `categoria`, `formatodetallado`, timestamps — **no scale id, actor, or provenance**.
- `valoracioncargosadmon` (323 rows) and `valoracioncargostaller` (84) carry `grado`, `puntaje`, 14/12 factor columns, `acreditacion`, actor, timestamps. `tipo_escala_empresarial` (148 rows) stores bands **in place**, no version; `empresas` stores scale **codes as strings** (48/91 and 47/91 blank).
- Detailed save executes **two autocommit updates** with client-supplied hidden score/grade; the server never recomputes. Admin: 131 match / **192 mismatch**; workshop 45 / **39 mismatch**; 277/73 all-zero factor rows.

- Direct save updates only `cargos`, never the valuation copy, and does not set `formatodetallado`; a direct save over a detailed cargo leaves a stale factor copy with the flag still `1`.
- Grade lookup uses the **viewer's** company scale and `fetch()` without ordering; overlaps resolve arbitrarily. Re-grade updates `cargos.grado` only, in three autocommit statements, without history; every valuation grade copy and every out-of-band cargo stays stale. The join lacks a category predicate, so wrong-category bands can be assigned for codes 1–7.
- Consumers: `matriz-nomina` (filters/selects grade; ~20 hard-coded per-grade aggregates), `matriz-resultados` (filter/group by grade), `matriz-jerarquizacion` (group + lexicographic order + averages), percentile charts. Benefits do **not** consume grade.
- **T2-08 persists:** `Id`, `Category`, `CanonicalScore`, `DirectScore`, `LegacyScore`, `FactorsJson`, `Provenance`, `Status`, `ReasonCode`, `CreatedAt`. **Not persisted:** cargo/tenant, grade, scale identity/version, algorithm version, actor, staleness, history.
- No grade history exists; `auditoria` stores only login/logout text; scale bands are overwritten.
- `GradeDerivationService` (D-03) exists but is not wired to any table.

> **Dated numerical reconciliation (2026-12-07 follow-up).** The earlier figure pair **156/298** and **31/72** measures **grade-copy disagreement** (`cargos.grado` vs `valoracioncargos*.grado` on joined rows). The pair **131/192** and **45/39** measures **score agreement** (`valoracion*.puntaje` vs the unweighted factor sum, all valuation rows). They are different populations and different quantities, not competing counts. Recomputed with `scripts/audit_d02_metrics.py`: administrative grade copies **142 equal / 156 disagree of 298** joined rows; workshop **41 equal / 31 disagree of 72**; administrative score **131 match / 192 mismatch of 323** (277 all-zero-factor rows, of which 189 carry a non-zero stored score; only 3 mismatches involve non-zero factors); workshop score **45/39 of 84** (73 all-zero, all 39 mismatches have a non-zero stored score). Full table and definitions: [`AUDIT_2026-12-07_FOLLOWUP.md`](./AUDIT_2026-12-07_FOLLOWUP.md) §3. No historical number is replaced; this note defines it.

### 10.2 Alternatives

| Option | Trade-offs |
|---|---|
| A. Derived-only on read | Always current, simplest; past reports silently change meaning; no as-of/stale display; repeated scale joins |
| **B. Stored canonical grade + append-only history** | Consistent with D-03; supports stale detection and reproducibility; one extra table, transactional write, re-grade job, invalid-scale rule |
| C. Stored grade + stale flag only | Cheapest; destroys prior grade and repeats the legacy failure mode |
| D. Event-sourced valuation | Strongest audit/as-of; high complexity; presumes open D-04/D-05 formulas |

### 10.3 Recommendation (evidence, not approval)

**B**, with an as-of view over its history. Extend the existing snapshot additively (`CargoId`, `EmpresaId`, `ScaleCode`, `ScaleCategory`, `ScaleFingerprint`, `AlgorithmVersion`, `ActorId`) and add append-only `valuation_grade_history` (`ScoreSnapshotId`, `GradeToken`, `GradeStatus` = the D-03 enum, `GradeProvenance`, scale identity/fingerprint, algorithm version, `DerivedAt`, `ActorId`, `SupersedesId`, `StaleReason`, `StaleSince`). Constraints: scores 0–1000; provenance/factors consistency; grade token non-null iff `Derived`; append-only; one head per snapshot; indexed by cargo/time. Keep `LegacyScore` and raw legacy grade untouched for ETL.

### 10.4 Required decisions

1. Canonical grade location (A/B/C) — blocks T2-09/T2-11.
2. Disposition of legacy `cargos.grado` / `valoracion*.grado` copies.
3. Stale policy: persisted flag, computed on read, or both; who sees/exports stale.
4. Re-grade ownership and transaction boundary; scope of "affected"; whether a scale publish can create `ScaleGap`/`AmbiguousGrade`.
5. History fields/retention and as-of display.
6. Direct/incomplete grade representation and the clamping rule.
7. Grade-token contract (roman tokens, ordering, no lexicographic authority, ambiguity surfaced).
8. Consumer rendering when `GradeStatus != Derived`; legacy history display.

---

## 11. D-08 decision dossier — Production deployment

**Status: OPEN. Recommendation: do not approve yet.** Evidence supports local/CI only.

### 11.1 Implemented vs unverified

| Area | Implemented / verified | Not implemented / unverified |
|---|---|---|
| Topology | One deployable modular monolith; Aspire is local orchestration only | No Dockerfile, compose, IaC, Helm, proxy, or deploy workflow; **no deployment artifact at all** |
| Environments | Local/CI/staging/production specified; fail-closed guards for non-Development/CI | No environment allowlist (unknown names pass); guards validate settings for subsystems that do not exist |
| Secrets | Env/user-secrets; no committed values; readiness does a key-ring round trip | No secret store/provider; 0 GitHub environments/secrets; key-ring path never applied; no rotation owner |
| Migrations | EF source of truth; locked restore; drift gate; apply/rollback/idempotent script tested on PostgreSQL 18.6 | No production-sized run, migration job/identity, backup-before-migrate, approval, or expand/contract plan |
| Backup/restore | T0-14 local drill executed (synthetic); delta detection; CI drill | No production backup job, PITR, offsite, encryption/key custody, retention, RPO/RTO, measured restore |
| Observability | `/alive`; `/health` with self/data-protection/postgres; redacted logs; OTel traces/metrics | `/health` unmapped by default in production; no migration check; no dashboards, alerts, SLOs, on-call, log export |
| Security | HSTS/HTTPS outside Development; canonical-host option; fail-closed validation | **No authentication scheme, cookie handler, authorization policy, CSRF, rate limit/lockout, security headers, forwarded-header trust, or upload isolation** |
| CI/CD | Two workflows, required checks, 14-day artifacts, strict branch protection | No deployment/promotion, image build/sign, SBOM, migration job, rollback automation |
| Data | No production data loaded | No staging, no restored copy, no privacy/retention decision |

### 11.2 Alternatives

| Option | Fit | Trade-offs |
|---|---|---|
| **A. Single VM/container + managed PostgreSQL** | Minimum viable | Cheapest; you patch OS/TLS proxy; single-instance outage; no platform probes |
| **B. Managed container platform/PaaS** | **Recommended** for one web container + jobs | Managed TLS/revisions/secrets/probes; platform lock-in; key ring must move to durable store; separate migration job |
| **C. Kubernetes** | Disproportionate | Strong probes/jobs but cluster, ingress, certs, RBAC, policy, and observability become the team's job; no evidenced scaling need |

### 11.3 Recommendation

Publish only `Bplaboral.Web` (not AppHost) to a managed container platform in one approved region; managed PostgreSQL with PITR and a separate migration-job identity; managed secret store with per-environment identities; data-protection keys in durable storage; object storage outside the web root; OTLP to a managed backend with alerts; a separate staging environment; `/alive` for liveness and internal `/health` with `Health:ExposeReadiness=true`; TLS/canonical host/headers at the edge; legacy read-only during cutover. **Do not approve D-08** until the decisions below are recorded and the gaps are scheduled.

### 11.4 Required decisions

1. Hosting model/provider/region/data residency/availability target.
2. Environment inventory and promotion authority.
3. PostgreSQL service/tier/HA/connection limits/PITR/maintenance window.
4. Secret store, identities, rotation owners; key-ring storage and sharing.
5. RPO/RTO, backup frequency/retention/offsite/encryption, restore capacity, drill cadence.
6. Post-switch delta policy (replay/forward-fix/accepted loss) and authorizer.
7. Telemetry backend/retention/access/sampling/alerts/on-call/severity model.
8. Edge security (TLS, canonical host, headers, WAF/rate limits, bastion access).
9. Document storage/retention/backup.
10. Migration execution model (job identity, approval, expand/contract, backup-before-migrate).
11. Change management (required reviews are currently **0**, deployment approval, rollback authority, versioning).
12. Legacy coexistence and decommission criteria.
13. Privacy (IP logging, telemetry PII, audit/backup retention).

---

## 12. Verification results

All commands were executed from `/home/alexcampos/projects/bp-laboral` unless noted. `dotnet` means `$HOME/.dotnet/dotnet` (SDK 11.0.100).

| Command | Result |
|---|---|
| `~/.dotnet/dotnet build BPlaboral.slnx -warnaserror` | **PASS** — 0 warnings, 0 errors, 11 projects |
| `docker run … postgres:18.6` + `BPLABORAL_TEST_POSTGRES=… BPLABORAL_REQUIRE_POSTGRES=1 ~/.dotnet/dotnet test BPlaboral.slnx --filter "Category!=Accessibility" --no-build` | **PASS** — **130 passed, 0 failed, 0 skipped** (Unit 32, TestHarness 24, Integration 25, Web 49) |
| `~/.dotnet/dotnet format BPlaboral.slnx --verify-no-changes --no-restore` | **PASS** (exit 0) |
| `python3 scripts/scan_secrets.py` | **PASS** — 164 paths inspected |
| `python3 scripts/scan_pii.py` | **PASS** — 164 paths inspected |
| `python3 scripts/test_scanners.py` | **PASS** — 6 tests |
| `python3 scripts/test_reconcile_evidence.py` | **PASS** — 7 tests |
| `python3 scripts/check_table_dispositions.py` | **PASS** — 74 tables; keep=41, dead/archive=33 |
| `python3 scripts/reconcile_legacy_evidence.py --check` | **PASS** — 74 tables, 19,078 rows, all `UNRESOLVED`; resolved from the alias |
| `python3 scripts/reconcile_legacy_evidence.py --check --dump 'Legacy/u790948797_sidecoms (2).sql'` | **PASS** |
| `BPLABORAL_LEGACY_DUMP='Legacy/u790948797_sidecoms (2).sql' python3 scripts/reconcile_legacy_evidence.py --check` | **PASS** |
| `sha256sum "Legacy/u790948797_sidecoms (2).sql"` | **PASS** — matches `aaf49d36…c301a` |
| `dotnet --version` (PATH) | **FAIL** — SDK `11.0.100` not found; system install is `10.0.115` |
| `~/.dotnet/dotnet --version` | **PASS** — `11.0.100` |
| `git ls-files Legacy` / `git check-ignore -v …` | **PASS** — 0 tracked; ignored by `.gitignore:496` |
| `gh pr checks 27` | **PASS** — both required contexts pass (external CI, not reproduced locally) |
| `gh pr view 27` | `MERGEABLE` / `CLEAN`; no review decision |

**Not executed (explicitly):** Playwright/axe accessibility scan (needs a running browser host); Aspire AppHost + PostgreSQL composition; `dotnet run`; production deployment/migration/backup; ETL against any real data; fresh production dump; release-configuration build; full clean-clone CI reproduction. Their status is unchanged from prior records and none is claimed as verified.

---

## 13. Changes made (file-level)

All changes are on `chore/audit-2026-12-07-remediation`; none touches `Legacy/`, source code, schema, package versions, PR #27's branch, or any decision record.

| File | Change | Reason |
|---|---|---|
| [`scripts/reconcile_legacy_evidence.py`](../../scripts/reconcile_legacy_evidence.py) | v1.1.0: `resolve_dump_path` (explicit → `BPLABORAL_LEGACY_DUMP` → canonical → alias), canonical evidence label, clearer error/help, version bump | Removes the fragile hardcoded filename without changing dump content or checks |
| [`scripts/test_reconcile_evidence.py`](../../scripts/test_reconcile_evidence.py) | New: 7 unit tests for resolution precedence/labels | Makes the resolver regression-tested |
| [`.github/workflows/backend-quality.yml`](../../.github/workflows/backend-quality.yml) | Run the new test file in the existing "scanner and evidence-tool tests" step | Keeps the new test enforced; no gate weakened or added |
| [`docs/migration/CI_GATES.md`](./CI_GATES.md) | Step 2 now names both Python test suites | Documentation matches CI |
| [`docs/migration/TASK_BACKLOG.md`](./TASK_BACKLOG.md) | v0.27: 6 children/90 units; completion accounting; Slice 0 remainder; T0-06b and T0-15 Ready; T2-06/T2-07 D-01 removed; T0-03 dump-resolution evidence | Corrects verified inconsistencies; no task marked Done |
| [`docs/migration/MIGRATION_PLAN.md`](./MIGRATION_PLAN.md) | v0.27: current-state reconciliation note; §0/§1.4/§2.3/§8 corrected; G-EVID row; 28 `char(1)`/`char(11)` correction; code-classification note | Removes stale D-01/table-map claims and factual column-count errors |
| [`docs/migration/ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md) | §2.1 note: pinned SDK must be first on `PATH`; verify `11.0.100`; `global.json` authoritative | Documents the smallest SDK fix without changing the repo pin |
| [`docs/migration/AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md) | This report | Deliverable |

**Deliberately not changed:** `constitution.md`, ADRs, decision records, any `src/`/`tests/` code, migrations, package versions, CI gate policy, `global.json`, `Legacy/` contents, and PR #27.

---

## 14. Remaining blockers

| Blocker | Impact | Type |
|---|---|---|
| **D-06** tenant policy | Blocks T1-01/T1-02/T1-11 and all Slice 1 tenancy | Owner decision |
| **D-07** permission mapping/trial | Blocks T0-10, T1-05, T1-07/T1-08 and all Slice 1 authorization | Owner decision |
| **D-02** remaining grade persistence | Blocks T2-09/T2-10/T2-11 and S2 acceptance | Owner decision |
| **D-04 / D-05** formulas and frequency semantics | Block S3/S4/S5 calculations | Owner decision |
| **D-08** production targets | Blocks staging/production, RPO/RTO, deployment | Owner decision |
| **T0-15** acceptance | Slice 0 remains unaccepted; does not freeze S1 | Owner signature |
| **T0-06b** data conventions | First business migration cannot be written | Owner approval |
| **PR #27** review/merge | D-03 service is not in `main` | Owner action |
| Local SDK `PATH` | `dotnet` on PATH cannot build the pinned repo | Environment (user fix) |
| Governance files | Conflicting agent instructions if committed unchanged | Owner decision |
| No deployment/IaC/secret store/auth/CSRF | Production unsafe | Task/decision gap (D-08) |

---

## 15. Owner decisions required

**A. Immediate review actions**

1. **PR #27:** APPROVE (auditor recommendation) / REQUEST CHANGES / hold. Do not merge without the owner.
2. **Remediation branch:** approve merging/pushing `chore/audit-2026-12-07-remediation` (documentation/script changes only).

**B. Slice 0 closure**

3. **T0-15:** schedule/record the Slice 0 acceptance review; decide whether T0-04 is waived (D-01 makes it optional).
4. **T0-06b:** approve or amend the data conventions in `PERSISTENCE_BASELINE.md` / plan §3.3.

**C. D-06 (six sub-decisions)**

5. Classification of 83; login/platform role.
6. Classification of 0; import/quarantine/archive its 784 rows.
7. Shared catalog list and read-only rule; exclusion of 83's 230 operational rows.
8. Shared-row mutation authority; private customer rows; no copy-on-read.
9. Tenant vs company-profile separation; FK target; retain IDs.
10. Per-table disposition for 0/83/tenant 1/orphans.

**D. D-07**

11. 22/8 partition (or superseding partition).
12. Signed 30-row policy catalog and traceability rule.
13. `p_setup` treatment.
14. Department relation/migration/self-grant policy.
15. Trial/registration defaults, verification, server-side expiry.
16. Legacy password bridge scope/sunset.
17. Role model (retire or presets); no self-escalation.
18. Unknown-flag/`p_editarcompe` handling; audit events.

**E. D-02**

19. Canonical grade persistence option (A/B/C).
20. Legacy grade copies disposition.
21. Stale policy and visibility.
22. Re-grade ownership/transaction/scale-publish rule.
23. History/retention/as-of scope.
24. Direct/incomplete/clamping/token/consumer contract.

**F. D-08**

25. Hosting/provider/region/availability.
26. Environment promotion authority.
27. PostgreSQL service/HA/PITR.
28. Secret store/key-ring/rotation.
29. RPO/RTO/backup/retention/offsite.
30. Delta policy and authorizer.
31. Telemetry/alerts/on-call.
32. Edge security/bastion.
33. Document storage.
34. Migration execution/approval.
35. Change management (currently 0 required reviews), rollback authority, versioning.
36. Legacy coexistence/decommission and privacy/retention.

**G. Environment and repository housekeeping**

37. Add `$HOME/.dotnet` to `PATH` (recommended) or accept using `~/.dotnet/dotnet` explicitly.
38. Decide whether to rename the dump to the canonical name or keep the supported alias.
39. Decide whether to commit/amend/delete the two untracked governance files.

**H. Not requested, but blocking later**

40. D-04 (bands/percentiles/indicators/rounding) and D-05 (monthly vs annual) must be scheduled before S3/S4/S5 calculation work.

---

## 16. Recommended next execution sequence

1. **Owner review of this report and PR #27.** Merge/approve PR #27; merge the remediation branch (or apply its changes) so `main` carries correct status.
2. **Owner signs D-06 and D-07.** These are the highest-leverage decisions: they unblock T0-10, T1-01, T1-02, T1-07/T1-08 and the entire S1→S5 chain. Prepare the signed catalogs (tenant classification table, 30-row policy map) as decision records, not code.
3. **Close Slice 0 administratively.** Record T0-15 acceptance; approve or amend T0-06b conventions; decide the T0-04 waiver.
4. **Start S1 only after D-06/D-07:** T1-01 tenant model, then T1-02 resolution/cross-tenant matrix, T1-07/T1-08 permission catalog, T0-10 security baseline. Keep the legacy app as fallback and writer-owner boundaries explicit.
5. **Sign D-02 in parallel** (it does not require S1), then schedule T2-09/T2-10/T2-11 after S1/T1-16; wire `GradeDerivationService` with scale identity/fingerprint and the history table recommended in §10.
6. **Do not start D-08 implementation yet.** Record the dossier decisions, add backlog tasks for IaC/deploy pipeline/migration job/backup automation/alerting (none exist today), and close T0-11/T0-14 production gaps before any staging cutover.
7. **Environment fixes:** `export PATH="$HOME/.dotnet:$PATH"`; optionally rename the dump; decide on governance files.
8. **Re-run the full suite** (build, PostgreSQL tests, format, scanners, dispositions, reconcile `--check`) after each merged change set; keep the legacy app untouched until a slice is accepted.

**Goal restated:** internal consistency, verified evidence, and informed owner decisions — not task-count maximization. The project is consistent now; the next progress comes from signatures, not code.

---

*Prepared as an independent audit. This report does not approve D-02, D-06, D-07 or D-08, does not merge PR #27, and does not authorise production access or data operations.*
