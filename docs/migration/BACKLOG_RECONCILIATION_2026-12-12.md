# Backlog reconciliation — 2026-12-12 (F4–F11 evidence)

| Field | Value |
|---|---|
| Status | **Proposal applied for owner review** — status lines updated to `Delivered`; no slice acceptance is implied |
| Scope | Technical backlog units whose implementation, tests and evidence are in `main` at `2d1fd42` (F4–F11) |
| Baseline | `main` `2d1fd42` (PR #70), F4–F11 merged as PR #63–#70, post-merge CI green |
| Governing rules | `constitution.md` §7/§9, A-004/UI-6, `TASK_BACKLOG.md` status legend |
| Inputs | `docs/migration/TASK_BACKLOG.md`, `PROGRESS_DASHBOARD.html`, merged PRs, code and test inventory |

> **No PII or secrets.** Every reference is a synthetic fixture, a code path, a test name or an
> aggregate count. No company, worker, salary, credential or production datum is reproduced.

## 1. Why this reconciliation exists

`TASK_BACKLOG.md` was last re-scored on 2026-12-11, before the F4–F11 programme closed the
React UI, the `/api/v1` command surface and the accessibility gates. Its Slice 3–5 rows still
read `Blocked (D-04/D-05/D-06)` although those gates were approved on 2026-12-10 and the
modules are implemented and covered by tests in `main`. The dashboard has carried that gap
explicitly since F9 instead of inflating the numbers.

This document records the evidence used to move the **technical** units to `Delivered`, the
caveats that remain, and the units that are deliberately **not** re-scored. It is the review
artefact for the owner: `Delivered` means “implemented and tested in `main`, slice acceptance
pending”, never “accepted”.

## 2. Method

1. Start from `TASK_BACKLOG.md` and list every unit whose status was `Blocked`/`Ready` but whose
   delivery is now evidenced in `main`.
2. Require three independent proofs for each proposed `Delivered` unit: a **code path**, a
   **test** that exercises it, and a **merged change** or CI run in `main` that ships it.
3. Record acceptance criteria that are not met as an explicit caveat; do not silently drop them.
4. Exclude anything that depends on owner acceptance (slice reviews), production authorization
   or cutover, and anything without implementation evidence.
5. Recompute the dashboard from the resulting ledger: `Done 39`, `Delivered 32`, `open 19`
   (`39 + 32 + 19 = 90`). `Done` is unchanged; nothing is promoted to `Done`.

## 3. Units moved to `Delivered`

| Unit | Was | Evidence in `main` | Caveat / remaining |
|---|---|---|---|
| T2-03 | Blocked | `CompanySalaryScale`/`SalaryScale` domain, `CompanyProfileService`, `SalaryScaleValidationTests`, `CompanyProfileScalesTests` | Delivered under T1-04 scope; no owner re-sign needed for the validation rules |
| T2-04 | Blocked | `ValuationDetailService.RecalculateGradeAsync`, scale version + stale-grade path, `GradeDerivationServiceTests`, `ValuationAndBandsTests` | Slice 2 acceptance already signed (T2-16) |
| T3-01 | Blocked | `PayrollEntry` with tenant/period/job/department links, EF model + `PayrollDomainTests`, `PayrollTests`, `PiiRedactionTests` | Retention now fixed by D-08 (7 days); production purge not executed |
| T3-02 | Blocked | `Period`/`PeriodKind` (payroll vs benefit vs evaluation), `PeriodService`, `PayrollDomainTests` | — |
| T3-03 | Blocked | Monthly/annual/foreign components, server-derived factor (FRE/NOM rules), `PayrollTests` | — |
| T3-04 | Blocked | `PayrollService` validation + `PayrollImportService` quarantine reasons, `PayrollTests`, `PayrollImportTests` | — |
| T3-05 | Blocked | `PayrollImportService` staging, SHA-256 idempotent replay, quarantine, `PayrollImportTests` | Uploaded CSV is processed in memory; no retained upload store was introduced |
| T3-06 | Blocked | React `/app/operaciones` payroll/period forms (`DomainPages.tsx`), `Mutations.test.tsx`, authenticated axe in CI (F11) | — |
| T3-07 | Blocked | `SalaryBandParameter` per tenant/category, `SalaryBandService`, `ValuationAndBandsTests` | `CreatedAt`/`UpdatedAt` only; no dedicated edit-audit table |
| T3-08 | Blocked | `SalaryBandCalculator` pure domain, `SalaryBandCalculatorTests` | Golden masters remain T3-12 (open) |
| T3-09 | Blocked | `CompensationResultCalculator`, `ApiV1DomainController` results projection, `CompensationResultCalculatorTests`, `CompensationResultsTests` | Indicators/percentiles remain T3-10/T3-11 (open) |
| T4-03 | Blocked | `Period` benefit lifecycle, overlap rejection, explicit close/reopen, `PayrollTests` | — |
| T4-05 | Blocked | `BenefitItem` server-derived total/difference, `BenefitsTests`, `BenefitItemTests` | — |
| T4-06 | Blocked | React benefit matrix in `/app/beneficios` (`DomainPages.tsx`), `Mutations.test.tsx`, axe in CI | Matrix has no organizational-level axis: T4-01/T4-02/T4-04 are not modelled |
| T4-07 | Blocked | `BenefitsImportService`, old-model archive without activation (BEN-8), `BenefitsImportTests` | — |
| T5-02 | Blocked | `PerformanceEvaluation` aggregate + Restrict FKs, `DomainRuleVerificationTests` | — |
| T5-03 | Blocked | Objectives with 200-point weights, limits, `PerformanceScoreCalculatorTests` | — |
| T5-04 | Blocked | Tasks, quality/`rango`, normalized revisions, `PerformanceRevisionTests`, `PerformanceImportAndRevisionTests` | — |
| T5-05 | Blocked | Server-recomputed objective score, `PerformanceScoreCalculatorTests`, `PerformanceEvaluationTests` | — |
| T5-06 | Blocked | Competency scoring (DES-5 option A), `PerformanceScoreCalculatorTests` | — |
| T5-07 | Blocked | Half-open categories (DES-4), `PerformanceScoreCalculator.Categorize`, `PerformanceScoreCalculatorTests` | — |
| T5-09 | Blocked | React evaluation flow in `/app/desempeno` (`DomainPages.tsx`), `Mutations.test.tsx`, axe in CI | — |
| T5-10 | Blocked | `PerformanceImportService`, quarantine of placeholders/orphans, `PerformanceImportAndRevisionTests` | — |

**Result of this table: 23 units moved from `Blocked` to `Delivered`.** Each line keeps the
original acceptance task open where one exists.

## 4. Units deliberately not re-scored

### 4.1 Acceptance / owner review (4)

| Unit | Why it stays open |
|---|---|
| T0-15 | Slice 0 acceptance review; owner signature pending |
| T3-16 | Slice 3 acceptance; formulas and golden masters not owner-signed |
| T4-09 | Slice 4 acceptance; level policy and old/new benefit disposition pending |
| T5-12 | Slice 5 acceptance; scoring/approval behavior and thin-data limitation not signed |

### 4.2 Production / cutover (2)

| Unit | Why it stays open |
|---|---|
| T0-04 | Fresh production dump intake; production authorization still absent |
| T0-11 | D-08 targets decided 2026-12-12, but production secret store/deployment execution remains cutover-gated |

### 4.3 No implementation evidence or only partial (13)

The technical diagnosis for these units (what exists, what is implementable with the current
model, and which decisions are missing) is in
[`BACKLOG_GAP_ANALYSIS_2026-12-12.md`](./BACKLOG_GAP_ANALYSIS_2026-12-12.md).

| Unit | Finding |
|---|---|
| T3-10 | Indicators (definitions/units/null policy) not implemented |
| T3-11 | Percentile/quartile views not implemented |
| T3-12 | Golden-master campaign for payroll/bands/results not run |
| T3-13 | Historical periods are queryable, but no backfill report/unresolved-code accounting exists |
| T3-14 | Payroll ETL exists; bands/results staging is absent (payroll-only delivery) |
| T3-15 | Reports/exports with streaming and PII controls not implemented |
| T4-01 | Organizational-level model not implemented |
| T4-02 | No standalone benefit catalog with active/inactive lifecycle; benefits are period rows |
| T4-04 | Benefit-to-level assignment not implemented |
| T4-08 | Benefit golden masters not run |
| T5-01 | Competency catalog with shared `83` policy not implemented (competencies live per evaluation) |
| T5-08 | Salary-increase proposal/approval workflow not implemented |
| T5-11 | Performance golden masters not run |

These rows keep their existing status. Changing them requires a scope decision or new work,
not a reconciliation.

## 5. Recalculated figures

| Category | Units | Share |
|---|---:|---:|
| `Done` | 39 | 43.3 % |
| `Delivered` | 32 | 35.6 % |
| Open (blocked/ready) | 19 | 21.1 % |
| **Total** | **90** | 100 % |
| `Done` + `Delivered` | 71 | 78.9 % |

Per slice:

| Slice | Units | Done | Delivered | Open |
|---|---:|---:|---:|---:|
| 0 Foundation | 21 | 18 | 0 | 3 |
| 1 Company/auth/tenancy/catalogs | 16 | 12 | 4 | 0 |
| 2 Structure/valuation | 16 | 9 | 7 | 0 |
| 3 Payroll/bands/results | 16 | 0 | 9 | 7 |
| 4 Benefits | 9 | 0 | 4 | 5 |
| 5 Performance | 12 | 0 | 8 | 4 |

The dashboard was updated to these figures with the same rule it already used: the headline
percentage counts only `Done`; `Delivered` is reported separately so implementation progress is
visible without claiming owner acceptance.

## 6. What this does not claim

- No slice is accepted; every acceptance review and owner signature listed in §4.1 remains open.
- No production action, ETL load or cutover is authorized; `Legacy/` was not read or written.
- No formula, rounding or tenant-policy decision is changed or reinterpreted.
- No test, migration or runtime behaviour is modified by this reconciliation.

## 7. Reproducing the counts

```bash
python3 - <<'PY'
import collections, re

lines = open("docs/migration/TASK_BACKLOG.md", encoding="utf-8").read().splitlines()
counts, slice_counts, unit = collections.Counter(), collections.Counter(), None
for line in lines:
    match = re.match(r"^#{2,3}\s+(T\d-\d+[a-z]?)\s+—", line)
    if match:
        unit = match.group(1)
        continue
    if unit and line.startswith("- **Status:**"):
        status = line[len("- **Status:**"):].strip()
        kind = ("Done" if status.startswith(("**Done", "Done"))
                else "Delivered" if status.startswith(("**Delivered", "Delivered"))
                else "Open")
        counts[kind] += 1
        slice_counts[(int(unit[1]), kind)] += 1
        unit = None

print(dict(counts), "total:", sum(counts.values()))
for index in range(6):
    print(f"Slice {index}:", {k: v for (s, k), v in sorted(slice_counts.items()) if s == index})
PY
```

The authoritative rule remains the one in the dashboard: a unit counts as `Done` only when its
`Status` line starts with `Done`; `Delivered` is counted separately; child units `T0-05b`,
`T0-06a`, `T0-06b`, `T0-07a`, `T0-11b`, `T0-13b` are included in the 90-unit denominator.
Expected output: `{'Done': 39, 'Delivered': 32, 'Open': 19}` and 90 total.
