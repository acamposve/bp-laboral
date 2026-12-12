# Backlog gap analysis — the 13 open items and declared caveats (2026-12-12)

| Field | Value |
|---|---|
| Status | **Technical diagnosis and proposal — no business logic changed** |
| Scope | The 13 units listed in `BACKLOG_RECONCILIATION_2026-12-12.md` §4.3, plus the caveats recorded in the backlog |
| Baseline | `main` `ab6a978` (PR #71 merged); F4–F11 evidence already reconciled |
| Audience | Owner review before any implementation slice is authorized |
| Rule | No schema, migration, endpoint, test or fixture is modified by this document |

> **No PII or secrets.** This report cites table/column names, code paths and aggregate
> counts only. No worker, salary, company, credential or production value is reproduced.

## 1. Executive summary

The 13 open units are not one kind of gap. They split into three technical classes:

| Class | Meaning | Items |
|---|---|---|
| **A — implementable now** | Existing model, patterns and tests are enough; at most an additive migration following an existing pattern | T3-12, T4-08*, T5-11, plus caveat T3-07 |
| **B — implementable after an owner decision** | The data and code paths exist; the missing piece is a policy/definition (formula, retention, format, masking) | T3-10, T3-11, T3-15, plus caveats T3-01, T3-05, T3-06 |
| **C — requires new design/aggregate** | A new domain aggregate, schema and UI are needed, and the owner must decide whether the capability is in scope | T3-13, T3-14, T4-01, T4-02, T4-04, T5-01, T5-08, plus caveat T4-06 |

\* T4-08 is A only for the current benefit formula; it becomes C if the organizational-level
model (T4-01/T4-02/T4-04) is adopted.

Two findings dominate the design decisions:

1. **Payroll is job-level, not worker-level.** `PayrollEntry` links tenant, period, department and
   `JobRole`; it stores no worker identity. T3-01's acceptance text speaks of a *worker record*.
   This is a scope difference, not a bug: the implemented model cannot support worker-level
   indicators, percentiles or salary-increase proposals without a new aggregate.
2. **The benefit matrix has no level axis.** `BenefitItem` is a period row (name, amount,
   headcount, frequency, kind, budget); there is no `nivel_organizativo` aggregate, no benefit
   catalog and no benefit-to-level assignment. T4-01/T4-02/T4-04 are genuinely new design, not a
   missing screen.

## 2. What exists in `main` today

| Capability | Existing artifact | Notes |
|---|---|---|
| Persistence | 27 EF Core migrations; 45 `DbSet`s | Last migration: `AddPayrollImportStagingAndQuarantine` (2026-12-11) |
| Payroll | `PayrollEntry`, `Period`, `CompensationPeriodInput` | Job-level rows; server-derived factor; closed-period lock |
| Results | `CompensationResultCalculator` (RES-1…RES-7), `/api/v1/results/{periodId}` | Cost, sales/budget difference, range bucket, compa-ratio, tenure |
| Bands | `SalaryBandParameter`, `SalaryBandCalculator`, `/api/v1/salary-bands/{category}` | No edit-audit table |
| Benefits | `BenefitItem` (period row), `BenefitsImportService`, `/api/v1/benefits` | Derived total/difference; old model archived (BEN-8) |
| Performance | `PerformanceEvaluation`, `PerformanceObjective`, `PerformanceTask`, `PerformanceCompetency`, `PerformanceRevision` | Competencies are per evaluation; the generic `CatalogItem` supports a Competency type but is not linked; `SalaryBaseSnapshot` exists (DES-6); no increase workflow |
| Imports | Four staged pipelines (Slice 2, payroll, benefits, performance) + `ApiV1ImportsController` | Multipart CSV read to memory; no file archive/retention |
| Golden harness | `GoldenMasterComparer`, `DeterministicEtlRunner` | Used by their own tests; the only domain boundary campaign is valuation (T2-14) |
| Audit pattern | `CompanyProfileAudit` (append-only, actor + action + old/new) | Used by company profile/scale changes; not by band parameters |
| File storage | `FileSystemDocumentStore` + `StoredDocument` | Documents only; random names, SHA-256, outside web root, no expiry job |
| UI | `/app/resultados`, `/app/bandas`, `/app/operaciones`, `/app/beneficios`, `/app/desempeno` | No levels, percentiles, indicators or exports |
| Legacy compatibility | `LegacyRouteCatalog` R-066/R-069/R-070/R-073 | Indicators/percentiles remain `Direct` → `501 Not Implemented` |

## 3. Classification key

- **A** — implementable with the current model and patterns; no new aggregate. May need an
  additive table/migration and tests, but no new business decision.
- **B** — implementable, but blocked on an owner decision: definition, rounding, label, format,
  retention, masking or scope. Coding before the decision would encode an unapproved rule.
- **C** — needs a new aggregate/schema/UI (design work) and an explicit scope decision. Not a
  backlog bookkeeping problem.
- **D** — cannot be closed by code alone: production ETL load, cutover or owner-signed evidence.
  Some C items also carry a D component (production backfill).

## 4. Item-by-item diagnosis

### T3-10 — Indicators · **B**

- **Exists:** `CompensationResultCalculator` already derives cost, sales difference/ratio,
  budget difference, range bucket, compa-ratio and tenure; `CompensationPeriodInput` stores
  sales/budget; payroll and bands provide the population.
- **Gap:** there is no indicator catalog with a definition, unit, null policy and rounding rule,
  and no aggregate endpoint for headcount/sum/average/min/max. The legacy indicator pages
  (R-066/R-070/R-073) remain unmapped (`501`).
- **Why B:** the arithmetic is straightforward; the *definitions* are not approved. D-04 approved
  NOM/BAN/RES/BEN/DES/PER rules, not a general indicator catalog. Coding now would invent
  meaning.
- **Next step:** owner approves a short indicator table (name, formula, unit, null policy,
  rounding); then a pure domain calculator + one read endpoint + tests. No schema change.
- **Size:** S–M (1 endpoint, 1 calculator, ~10 tests). **Dependencies:** none beyond the decision.

### T3-11 — Percentile/quartile views and labeling · **B**

- **Exists:** payroll cost and band data for the population; results buckets are already
  half-open and labelled.
- **Gap:** no percentile/quartile calculation, endpoint or view. The legacy page remains `Direct`
  → `501`. The acceptance criterion explicitly requires an owner decision on whether to keep
  quartile buckets and what to call them.
- **Why B:** computing percentiles is technically trivial; naming them “percentile” when the
  legacy screen was a quartile report is exactly the kind of decision the owner must make.
- **Next step:** owner decides bucket scheme (quartile vs percentile), labels and empty-bucket
  behaviour; then a pure calculator + table view + accessible chart with table alternative.
- **Size:** M (calculator + endpoint + UI + tests). **Dependencies:** T3-09 data; owner decision.

### T3-12 — Golden-master capture harness and campaign (payroll/bands/results) · **A**

- **Exists:** a structural JSON comparator (`GoldenMasterComparer`) with decimal comparison,
  null≠zero and approved-exception paths; a deterministic ETL runner; valuation boundary tests
  already follow the golden-master idea.
- **Gap:** no payroll/bands/results campaign, no synthetic expected-output fixtures, no
  owner-signed exception list.
- **Why A:** it is test-only work on top of an existing harness; no schema or runtime change.
- **Next step:** synthetic cases for factor derivation, band boundaries, half-open buckets,
  compa-ratio and n/d behaviour; owner signs the expected outputs; exceptions recorded by path.
- **Size:** M (fixtures + tests). **Dependencies:** owner sign-off of expected values, not code.

### T3-13 — Historical periods and backfill · **C** (plus **D** for production)

- **Exists:** `Period` is a tenant-scoped date range with `Open`/`Closed` lifecycle, overlap
  rejection and list-by-kind ordered by start date; payroll rows carry a required `PeriodId`.
- **Gap:** no month-code value object (legacy `periodo` month code), no backfill tool, no report
  of imported/unresolved codes. Historical periods are queryable but not reconstructable from
  legacy evidence.
- **Why C:** a backfill needs an explicit legacy month-code mapping and a staging/report design;
  the current model deliberately uses date ranges. The production execution is D (G-EVID).
- **Next step:** owner decision on the month-code mapping and backfill scope; then a local
  synthetic backfill tool + report, with production left unauthorized.
- **Size:** M–L. **Dependencies:** D-04 historical decision, G-EVID for production.

### T3-14 — Payroll/bands/results legacy ETL · **C** (payroll part exists)

- **Exists:** `PayrollImportService` (staging, SHA-256 idempotent replay, quarantine) and the
  Slice 2 importer (departments, jobs, valuations); benefits and performance importers exist.
- **Gap:** no staging/import for salary-band parameters or results inputs; the payroll ETL does
  not cover the bands/results evidence.
- **Why C:** new staging tables/entity types and mapping decisions (band sources, result inputs)
  are required; the existing pattern can be reused, but the schema is new.
- **Next step:** owner decides whether legacy bands/results are in migration scope; if yes,
  design staging rows + quarantine reasons + mapping, then implement with the existing pattern.
- **Size:** L. **Dependencies:** D-04/BAN/RES decisions; G-EVID for production.

### T3-15 — Reports and exports with tenant and PII controls · **B**

- **Exists:** tenant-scoped read endpoints and policies; CSV parsing/streaming primitives already
  used by imports; sanitized error handling.
- **Gap:** no export endpoint, no streaming CSV/Excel writer, no export audit, no column
  minimization or PII policy for downloads.
- **Why B:** the transport is simple; the columns, formats and masking rules are policy. Building
  it before that decision risks exporting salary data that should be masked.
- **Next step:** owner approves format (CSV vs XLSX), column set, masking and audit requirements;
  then a streaming export endpoint with `Results.Read`/`Payroll.Read` and tests.
- **Size:** M. **Dependencies:** PII/export policy; possibly D-08 retention rules.

### T4-01 — Organizational-level model · **C**

- **Exists:** nothing. No `nivel_organizativo` entity, table or reference in the 45 `DbSet`s.
- **Gap:** tenant-scoped ordered levels, uniqueness, inactive-level rule and reference-tenant
  handling are all absent.
- **Why C:** new aggregate + migration + policies + UI. The current BEN model does not use levels,
  so adopting them changes the benefit module's semantics.
- **Next step:** owner decides whether levels are in scope (and whether they replace or complement
  the current headcount-based matrix); then a design note before code.
- **Size:** M. **Dependencies:** T4-02/T4-04; D-06 reference policy.

### T4-02 — Benefit catalog model · **C**

- **Exists:** `BenefitItem` is a period row with a free-text name and a fixed/occasional enum.
  There is no separate catalog, no active/inactive lifecycle, no duplicate-name rule.
- **Gap:** the catalog entity, uniqueness, deactivation and “old generation” separation are absent.
- **Why C:** new aggregate + migration + service + UI; changes how benefits are created.
- **Next step:** owner decides whether to introduce a catalog (and migrate existing period rows)
  or to formally re-scope BEN-1…BEN-8 as period rows only.
- **Size:** M–L. **Dependencies:** T4-01, T4-04, D-04 benefit decisions.

### T4-04 — Benefit-to-level assignment per period · **C**

- **Exists:** nothing; benefits are assigned to a period, not to a level.
- **Gap:** the (benefit, level, period) relation, uniqueness, tenant consistency, orphan
  quarantine and audit are absent.
- **Why C:** depends entirely on T4-01/T4-02; cannot be implemented independently.
- **Next step:** only after T4-01/T4-02 are approved; then a relation table + service + tests.
- **Size:** M. **Dependencies:** T4-01, T4-02.

### T4-08 — Benefit golden masters · **A** (current formula) / **C** (if levels adopted)

- **Exists:** `BenefitItem` has a pure derived total (`amount × headcount × frequency`) and
  difference; unit/integration tests cover the formula.
- **Gap:** no golden-master campaign, no signed expected outputs, no boundary cases for
  zero/blank/negative difference.
- **Why A:** test-only work for the current formula; C only if the level model changes it.
- **Next step:** synthetic golden cases for the current formula now; re-run after any T4-01/02/04
  decision. Owner signs expected outputs.
- **Size:** S–M. **Dependencies:** owner sign-off; T4-01/02/04 for the re-scope case.

### T5-01 — Competency catalog with shared `83` policy · **C** (infrastructure partially exists)

- **Exists:** the generic shared-catalog infrastructure already models competencies:
  `CatalogType.Competency`, `CatalogItem`, `ISharedCatalogService` and `SharedCatalog.Read`.
  Separately, `PerformanceCompetency` stores a per-evaluation row (name, weight, rango).
- **Gap:** the two are not connected. An evaluation never references a `CatalogItem`, so
  duplicate-name rules, inactive exclusion and the shared/`83` selection policy are not enforced
  at evaluation time; there is no selector UI and no migration of existing names.
- **Why C:** linking evaluations to catalog rows changes the evaluation aggregate, the command
  contract and the UI; the decision is whether the catalog becomes authoritative or stays a
  suggestion list.
- **Next step:** owner decides whether evaluations must select from the catalog (and how
  existing per-evaluation names migrate) or keep the free-text model; then a catalog reference
  + selection UI + tests.
- **Size:** M. **Dependencies:** D-06; possibly T4-01 level model.

### T5-08 — Salary-increase proposal/approval workflow · **C**

- **Exists:** DES-6 already snapshots `SalaryBaseSnapshot` at finalize; the payroll write path and
  `PayrollEntry` are server-authoritative.
- **Gap:** no proposed/approved/rejected state, no actor/time/effective date, no audit, no
  payroll update hand-off, no self-approval rule. DES-6 explicitly says the increase is applied
  to payroll as a manual step today.
- **Why C:** new state machine + schema + permissions + payroll ownership decision. Changing
  payroll from a workflow without an owner decision would violate the no-silent-dual-write rule.
- **Next step:** owner defines the workflow, who approves, whether self-approval is forbidden,
  and whether approval writes payroll or only records the proposal.
- **Size:** L. **Dependencies:** DES-6, payroll ownership, security policy.

### T5-11 — Performance golden masters (limited) · **A**

- **Exists:** `PerformanceScoreCalculator` covers objective/competency scoring, half-open
  categories and unrated-task blocking; unit tests cover boundaries.
- **Gap:** no explicit synthetic golden-master campaign or owner-signed exceptions; the legacy
  data is thin (DES-5 evidence: 4/4 competency ratings null), so this must be stated.
- **Why A:** test-only work; no schema change.
- **Next step:** synthetic cases for weights, rango 1–5, zero/null/rounding and category edges;
  document that expected outputs are synthetic, not production parity; owner signs.
- **Size:** S–M. **Dependencies:** owner sign-off.

## 5. Declared caveats

### T3-01 — Worker identity, PII classification and retention · **B**

- **Exists:** `PayrollEntry` stores salary/factor/tenure and links a *job role*, not a worker;
  logging is PII-safe (`PiiRedactionTests`).
- **Gap:** the acceptance text speaks of a worker record and a retention/deletion policy. There is
  no worker aggregate and no purge job. D-08 fixed the backup retention (7 days) but not a
  payroll-record deletion policy.
- **Next step:** owner decides whether worker identity is in scope. If yes, this becomes a new
  aggregate (C) plus a retention policy; if no, T3-01 must be re-worded to job-level payroll.

### T3-05 — Uploaded CSV storage and retention · **B**

- **Exists:** multipart import endpoints stream the file to the pipeline; `FileSystemDocumentStore`
  already writes random-named files outside the web root with SHA-256.
- **Gap:** import bytes are not retained, so “raw file lands immutably” is not met. No retention
  or encryption policy for import archives.
- **Next step:** owner decides whether to archive import files (and for how long, with which
  access policy); then reuse the document-store pattern with an import-archive table and purge.

### T3-06 — Masking of sensitive values in the UI · **B**

- **Exists:** UI is permission-gated and read-only for reference tenants; no value masking.
- **Gap:** the acceptance criterion says “masked where appropriate”; that is a policy, not a bug.
- **Next step:** owner defines whether salary values are masked for any role; then a display
  policy/tests. No schema change.

### T3-07 — Salary-band edit audit · **A**

- **Exists:** `SalaryBandParameter` has `CreatedAt`/`UpdatedAt`; `CompanyProfileAudit` is an
  append-only audit pattern with actor/action/old/new.
- **Gap:** band edits have no actor or audit row; `SetAsync` does not accept an actor.
- **Why A:** additive audit table + actor parameter, following the existing company pattern.
- **Next step:** add `SalaryBandAudit` (or reuse a generic audit table), pass the authenticated
  actor and record old/new; tests for tenant scoping and redaction.

### T4-06 — Organizational-level axis in the benefit matrix · **C**

- **Exists:** the React benefit matrix shows benefit/period/type and reconciles totals.
- **Gap:** no level column because T4-01/T4-02/T4-04 are not modelled.
- **Next step:** blocked by the level/catalog decision; the matrix is correct for the implemented
  model (period rows) and must not display an invented level.

## 6. Reuse map (what a future slice can build on)

| Need | Reusable artifact |
|---|---|
| Structured expected/actual comparison | `tests/Bplaboral.TestHarness/GoldenMaster/GoldenMasterComparer.cs` |
| Deterministic ETL reruns | `tests/Bplaboral.TestHarness/Etl/DeterministicEtlRunner.cs` |
| Audit rows with actor/old/new | `src/Bplaboral.Domain/Companies/CompanyProfileAudit.cs` + `CompanyProfileService` |
| Secure file archive | `src/Bplaboral.Infrastructure/Content/FileSystemDocumentStore.cs`, `StoredDocument` |
| Period lifecycle and tenant scope | `src/Bplaboral.Domain/Payroll/Period.cs`, `PeriodService` |
| Result arithmetic and n/d rules | `src/Bplaboral.Domain/Payroll/CompensationResultCalculator.cs` |
| Shared catalog rows and read-only policy | `CatalogItem`, `ISharedCatalogService`, `SharedCatalog.Read` |
| Staged import + quarantine pattern | `ApiV1ImportsController`, `PayrollImportService` |
| Policy catalog and guards | `PolicyCatalog`, `ReferenceTenantWriteGuardMiddleware` |

## 7. Proposed sequence

1. **Wave 1 — A, low risk, no owner formula decision:** T3-07 band audit, T3-12 payroll/bands/
   results golden cases, T5-11 performance golden cases, T4-08 current-formula golden cases.
2. **Wave 2 — B, after owner decisions:** T3-10 indicators, T3-11 percentiles, T3-15 exports,
   T3-05 import archive, T3-06 masking, T3-01 worker/PII scope.
3. **Wave 3 — C, new design:** T4-01/T4-02/T4-04 (levels/catalog/assignment), T5-01 competency
   catalog, T5-08 salary-increase workflow, T3-13 backfill, T3-14 bands/results ETL.
4. **D — production:** T3-13/T3-14 execution stays behind G-EVID/cutover; nothing in waves 1–3
   authorizes a production load.

## 8. Decisions requested from the owner

| ID | Decision | Blocks |
|---|---|---|
| G-01 | Is payroll worker-level or job-level? If worker-level, add the aggregate and re-scope T3-01 | T3-01, T3-10, T3-11, T5-08 |
| G-02 | Adopt organizational levels + benefit catalog + assignment, or formally re-scope BEN-* to period rows | T4-01, T4-02, T4-04, T4-06, T4-08 |
| G-03 | Adopt a competency catalog (shared `83`), or keep per-evaluation names | T5-01 |
| G-04 | Salary-increase workflow scope: who proposes/approves, self-approval rule, whether payroll is written | T5-08 |
| G-05 | Indicator and percentile definitions, units, labels and null/rounding rules | T3-10, T3-11 |
| G-06 | Export formats, columns, masking and audit | T3-15 |
| G-07 | Import CSV retention/encryption (and whether files are archived at all) | T3-05 |
| G-08 | Historical backfill scope and legacy month-code mapping; bands/results ETL scope | T3-13, T3-14 |

## 9. What this PR does not do

- No domain, application, infrastructure, web or frontend code changes.
- No migration, no schema, no test fixture and no endpoint.
- No formula, rounding, tenancy or authorization decision is taken.
- No production access, ETL load or cutover; `Legacy/` is not read or written.

## 10. Reproducing the inventory

```bash
# Persistence surface
grep -c 'DbSet<' src/Bplaboral.Infrastructure/Persistence/BplaboralDbContext.cs          # 45
ls src/Bplaboral.Infrastructure/Migrations/*.cs | grep -v Designer | grep -v Snapshot | wc -l  # 27

# Results arithmetic and the current endpoints
grep -n 'HttpGet' src/Bplaboral.Web/Controllers/ApiV1DomainController.cs

# Absence of the level/catalog/percentile/export surfaces
grep -rn 'nivel_organizativo\|Percentile\|Indicator' src/Bplaboral.Domain src/Bplaboral.Application --include=*.cs

# Legacy indicators/percentiles still unmapped
grep -n 'R-066\|R-069\|R-070\|R-073' src/Bplaboral.Web/Routing/LegacyRouteCatalog.cs
```
