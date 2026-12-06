# Synthetic-Only Test Fixture Specification (T0-08)

| Field | Value |
|---|---|
| Status | **Implemented — test-only deterministic generator and PostgreSQL fixture-load test** |
| Date | 2026-12-06 |
| Scope | Unit, PostgreSQL integration, web, ETL, golden-master, and accessibility test data |
| Related | `constitution.md:113`, `:135`; `MIGRATION_PLAN.md` §3.6/§5.1; `TASK_BACKLOG.md` T0-08 |
| Gate status | T0-07 prerequisite satisfied; real-data derivation is permanently excluded by amendment **A-002** (synthetic-only, no anonymization path); G-NET resolved (ADR 0002, SDK `11.0.100` / `net10.0`) |
| Changes authorised | Test-only generator, fixtures, and test project references; no production schema, production data, or legacy evidence |

> **Synthetic only.** Every fixture must be invented for testing. No fixture may be copied, sampled, transformed from, or reversibly or irreversibly anonymized from the 2024 dump, production exports, uploaded files, or any real person's data. Only synthetic data is permitted for this fixture set; no anonymization path is authorized by this specification.

> **No real PII or secrets.** The following are prohibited in every fixture, fixture name, comment, log, snapshot, and generated artifact: real names; national IDs or identity documents; real emails or phone numbers; addresses; salaries or compensation from real people; passwords; password hashes from production; API keys, signing keys, encryption keys, tokens, connection strings; session identifiers; and uploaded documents.

## 1. Purpose and non-goals

**Purpose:** define repeatable, deterministic, synthetic-only data for all test layers so tests can exercise category policy (`ca=1`/`ca=2`), exceptional tenants (`83`/`0`), and boundary behavior without touching production data.

**Non-goals:**

- Not a business-rule specification. Fixture values do not approve formulas, rounding, grade policy, tenant policy, or permission mappings.
- Not a table-disposition decision. No legacy table is kept, merged, or archived by this document.
- Not a claim that any legacy behavior is verified. Boundary values are *test inputs*, not approved expected outputs.
- Not a `.NET` implementation. No project, schema, or migration is created by this specification.

## 2. Hard prohibitions and allowed synthetic vocabulary

### 2.1 Prohibited

| Prohibited item | Rule |
|---|---|
| Real person/company names | Never use a name from the dump, uploads, or any real source. Only visibly synthetic labels are allowed. |
| National IDs / documents | Never use a realistic format. Use `SYNTH-DOC-<tenant>-<sequence>` only. |
| Emails | No real addresses. Where a legacy schema requires an email-shaped value, use only `<role>-<tenant>-<seq>@fixture.invalid` (reserved `.invalid` domain). |
| Phones / addresses | Use `SYNTH-PHONE-...` and `SYNTH-ADDRESS-...`, or omit. |
| Salaries | Only synthetic amounts declared in the scenario manifest (§5.1) and payroll schema (§5.5); never a real salary, payroll row, or dump value. |
| Passwords / hashes | Never store a password, production hash, or reused secret. Web tests use an ephemeral test-only credential generated per run; it is never committed and is invalid in deployed environments. |
| Keys / tokens | Never store a real or production key/token. Ephemeral test keys may be generated in-process and discarded. |
| Connection strings | Never commit a real connection string; tests use local/CI configuration and secret injection. |
| Uploaded documents | Never copy `Legacy/app/uploads/`, `down/`, or `escalas/*.zip` into fixtures. Generate synthetic file bytes if a file is required. |

### 2.2 Allowed synthetic vocabulary

| Element | Convention | Example |
|---|---|---|
| Company / tenant | `Empresa Sintética <tenant-id>` | `Empresa Sintética 9001` |
| Worker | `Trabajador Sintético <tenant>-<seq>` | `Trabajador Sintético 9001-001` |
| User | `Usuario Sintético <tenant>-<seq>` | `Usuario Sintético 9001-001` |
| Document | `SYNTH-DOC-<tenant>-<seq>` | `SYNTH-DOC-9001-001` |
| Email-shaped value | `<role>-<tenant>-<seq>@fixture.invalid` | `worker-<tenant>-<seq>@fixture.invalid` (placeholder, never a real mailbox) |
| Department | `Departamento Sintético <tenant>-<seq>` | `Departamento Sintético 9001-001` |
| Job (`cargo`) | `Cargo Sintético <tenant>-<seq>` | `Cargo Sintético 9001-001` |
| Competency | `Competencia Sintética <seq>` | `Competencia Sintética 001` |
| File | `synthetic-<scenario>-<seq>.bin` | `synthetic-upload-001.bin` |

All labels are identifiers, not claims of real organizational structure.

## 3. Determinism rules

1. **Fixed seed:** every scenario declares `seed: 20260115` (or a documented integer). A seeded PRNG is the only randomness source.
2. **Fixed clock:** every scenario declares `clock: "2026-01-15T12:00:00Z"`. No test may use `DateTime.Now`, `DateTimeOffset.UtcNow`, or a machine clock for fixture values.
3. **Stable identifiers:** IDs are allocated deterministically from the scenario manifest; no `Guid.NewGuid()` for fixture identity. If a GUID is required, derive it from the seed and a stable key.
4. **Stable ordering:** every collection has an explicit sort key; generated files are UTF-8 with LF line endings.
5. **No environment capture:** no host names, user names, machine paths, locale-dependent formatting, or ambient timezone in fixture output.
6. **Idempotent generation:** generating the same scenario twice produces byte-identical JSON/CSV (except explicitly excluded volatile fields, which must be absent).
7. **Reproducible expected values:** expected outputs are recorded, not computed from the implementation under test. Golden-master expected values remain `owner_approved: false` until D-02/D-04 sign-off.
8. **Isolation:** each PostgreSQL integration test uses an ephemeral database/schema and rolls back or drops it; fixtures never run against a shared or production database.

## 4. Scenario catalogue

| Scenario ID | Purpose | Required coverage |
|---|---|---|
| `FIX-AUTH` | Authentication/users/permissions | active/inactive user, missing permission, all 30 `p_*` columns represented, tenant `83` and `0` visibility, cross-tenant denial |
| `FIX-CATALOGS` | Reference catalogs | tenant-owned rows, shared `83` rows, unassigned `0` rows, duplicate names, inactive rows, cross-tenant isolation |
| `FIX-CA1-ADMIN` | Administrative job architecture | `ca=1`, 14-factor valuation, administrative scale, administrative permissions, direct and detailed valuations |
| `FIX-CA2-WORKSHOP` | Workshop/plant job architecture | `ca=2`, 12-factor valuation (no supervision/financiera), plant scale, workshop permissions, direct and detailed valuations |
| `FIX-EDGE-SCORE` | Valuation/grade boundaries | zero, negative, missing, 14/12 factors, score 0/1000, grade threshold bounds, stale grade, `acreditacion` true/false |
| `FIX-PAYROLL` | Payroll/period/currency | zero/negative/missing, base ≤ monthly ≤ annual violations, factor mismatch, period `0` and valid month code, synthetic currencies, orphan refs |
| `FIX-BANDS` | Salary bands | zero/negative minimum, grade/step percentages, monthly/annual assignment, max-grade boundary, rounding cases |
| `FIX-RESULTS` | Results/indicators/percentiles | empty groups, one-person groups, mixed grades/departments, currency separation, quartile-bucket boundaries |
| `FIX-BENEFITS` | Benefits by level/period | fixed/occasional, zero/negative budget, missing level, closed/overlapping period, old/new model boundary |
| `FIX-PERFORMANCE` | Performance evaluations | objectives totaling 200, zero tasks, missing quality, revisions, competency weights, null scores, placeholder categories |
| `FIX-ETL-DIRTY` | ETL robustness | duplicates, orphan IDs, zero dates, mixed encodings/mojibake, malformed numbers, unknown categories, partial batches |
| `FIX-GOLDEN` | Golden-master cases | one case per approved rule branch; expected values marked unapproved until owner sign-off |

## 5. Fixture schemas

### 5.1 Common manifest schema

Every scenario is represented by one JSON manifest with this shape (values are illustrative only):

```json
{
  "schema_version": "1.0",
  "scenario_id": "FIX-CA1-ADMIN",
  "synthetic": true,
  "contains_pii": false,
  "contains_secrets": false,
  "seed": 20260115,
  "clock": "2026-01-15T12:00:00Z",
  "tenants": [],
  "users": [],
  "departments": [],
  "jobs": [],
  "scales": [],
  "valuations": [],
  "salary_bands": [],
  "payroll": [],
  "benefits": [],
  "evaluations": [],
  "results": [],
  "expected": {},
  "owner_approved": false,
  "notes": []
}
```

| Field | Type | Rule |
|---|---|---|
| `schema_version` | string | fixed `1.0` for this spec |
| `scenario_id` | string | must match §4 |
| `synthetic` | boolean | emitted as `true`; generated fixtures are not imported from external sources |
| `contains_pii` | boolean | emitted as `false`; generated fixtures contain only invented test values |
| `contains_secrets` | boolean | emitted as `false`; generated fixtures contain no credentials or keys |
| `seed` | integer | fixed per scenario |
| `clock` | ISO-8601 UTC string | fixed per scenario |
| `scales` | array | synthetic scale inputs only; no approved grade formula is implied |
| `salary_bands` | array | synthetic amounts and boundaries only; no approved compensation formula is implied |
| `results` | array | optional synthetic group inputs; expected quartiles remain null until approved |
| `owner_approved` | boolean | `false` for every new golden-master case; cannot be set by the generator |
| `notes` | array of strings | no personal data or secrets |

### 5.2 Tenant schema

| Field | Type | Rule |
|---|---|---|
| `tenant_id` | integer | customer fixtures use `9001`–`9099`; `83` and `0` are reserved sentinels |
| `kind` | enum | `Customer`, `SharedCatalog`, `Unassigned` |
| `display_name` | string | `Empresa Sintética <id>`; `83`/`0` use `Catálogo Compartido Sintético` / `Datos No Asignados Sintéticos` |
| `active` | boolean | include both true/false |
| `notes` | string | explains the scenario, no real data |

**Tenant rules:**

- `83` is **shared catalog only** in fixtures. It must never be used as an ordinary customer login tenant. Mutation tests must assert the D-06 policy is enforced or blocked, not guessed.
- `0` is **unassigned/quarantine only**. It must never be silently assigned to a customer, and normal tenant flows must reject/contain it.
- Customer tenants `9001`/`9002` must never see each other's rows.
- `83` shared rows may be visible read-only to customers only when the policy says so; fixtures assert both allow and deny cases without deciding D-06.

### 5.3 User and permission schema

| Field | Type | Rule |
|---|---|---|
| `user_id` | integer | deterministic |
| `tenant_id` | integer | must exist in manifest |
| `display_name` | string | synthetic label |
| `email_shape` | string | `@fixture.invalid` only; never a real address |
| `active` | boolean | include inactive case |
| `permission_flags` | object | all 30 `p_*` columns represented as booleans/strings; **no approved 22/8 mapping is implied** |
| `department_scope` | array of integer | synthetic department IDs; empty means no access, never all access |
| `role` | string | synthetic role label, not a production role |

**Permission rules:**

- Fixtures exercise allow, deny, missing grant, unknown/inactive user, cross-tenant, and empty department scope.
- All 30 legacy `p_*` columns are represented, including `p_departamentos` (scope list) and the four unreferenced flags. The fixture generator must not decide which 22 are enforced; T1-08/D-07 does.
- No fixture grants `p_setup` by default; the trial/registration policy is blocked by D-07.

### 5.4 Job, valuation, and scale schema

| Field | Type | Rule |
|---|---|---|
| `job_id` | integer | deterministic |
| `tenant_id` | integer | customer, `83`, or `0` per scenario |
| `category` | enum | `Administrative` (`ca=1`) or `Workshop` (`ca=2`) |
| `department_id` | integer | must match category in positive cases; mismatches only in negative tests |
| `score` | integer | `0`–`1000`; include 0, 1, 1000, and out-of-range negative input |
| `grade` | string or null | include stale, null, and direct-format cases |
| `provenance` | enum | `Detailed`, `Direct`, `Missing` |
| `formatodetallado` | boolean | consistency with provenance in positive cases |
| `acreditacion` | boolean | true/false; must not alter score |
| `factors` | object | admin 14 factors; workshop 12 factors; no cross-category factor leakage |
| `scale` | object | administrative or plant scale; include gap/overlap fixtures |

**Valuation rules:**

- `ca=1` fixtures use the 14 administrative factors; `ca=2` use the 12 workshop factors (no `supervision`, no `financiera`).
- A negative test may mix factors deliberately; expected result is rejection/quarantine, not silent acceptance.
- Detailed valuation has a complete factor breakdown. Direct valuation has score/grade and `provenance=Direct` only; fixtures must not invent factor details.
- Stale-grade fixture: stored grade differs from the current scale lookup; test must expose the difference, not silently normalize.
- `acreditacion` true/false must produce the same score.

### 5.5 Payroll schema

| Field | Type | Rule |
|---|---|---|
| `payroll_id` | integer | deterministic |
| `tenant_id` | integer | customer, `83`, or `0` |
| `department_id` / `job_id` | integer | must be tenant-consistent in positive cases; orphan only in negative cases |
| `period_code` | integer or null | include `0`/missing and one valid legacy month code fixture; do not decide historical semantics |
| `base_amount`, `monthly_amount`, `annual_amount` | decimal string | synthetic amounts only; include 0, negative, and ordering violations |
| `factor` | decimal string | include matching and mismatching cases |
| `currency_code` | string | synthetic `CUR-A`/`CUR-B` or documented synthetic IDs; no real payroll |
| `worker_label` | string | `Trabajador Sintético ...`; document-shaped value uses `SYNTH-DOC-...` |

**Payroll rules:**

- Positive cases satisfy base ≤ monthly ≤ annual (if that is the approved rule; otherwise explicitly marked unapproved).
- Ordering violations, factor mismatches, zero/negative amounts, missing period, and orphan refs are negative/quarantine fixtures with expected counts — not corrected silently.
- No fixture contains a real salary, real worker, or real document.
- PII columns are populated only with synthetic vocabulary; tests must not log them.

### 5.6 Benefits schema

| Field | Type | Rule |
|---|---|---|
| `benefit_id` | integer | deterministic |
| `tenant_id` | integer | customer, `83`, or `0` |
| `type` | enum | `Fijo` or `Ocasional` |
| `period_id` | integer or null | include missing, closed, and overlapping-period cases |
| `level_id` | integer or null | include missing/orphan level case |
| `amount`, `headcount`, `frequency`, `budget` | decimal/integer | include zero, negative, and missing |
| `expected_total`, `expected_difference` | decimal or null | marked unapproved until D-04 |

### 5.7 Performance schema

| Field | Type | Rule |
|---|---|---|
| `evaluation_id` | integer | deterministic |
| `payroll_id` | integer | links to a synthetic payroll row |
| `objectives` | array | weights total 200 in positive cases; 0/199/201 in boundary cases |
| `tasks` | array | zero-task objective; three revisions; missing quality |
| `competencies` | array | weights total 200; missing/zero weight; unapproved category |
| `objective_score`, `competency_score` | integer/decimal or null | null is a valid fixture; do not invent a score |
| `category` | string or null | include null and a clearly synthetic placeholder; do not copy legacy placeholder semantics |
| `salary_increase` | object | zero/negative/missing, proposed vs approved, effective date |

### 5.8 ETL fixture schema

Each ETL case is a directory with:

```text
fixtures/synthetic/etl/<case-id>/
  manifest.json          # seed, clock, row counts, expected quarantine counts
  input.csv or input.json
  expected-report.json   # counts/checksums only; no row values
```

Required ETL cases:

- duplicate primary/reference IDs;
- orphan `id_empresa`, `id_cargo`, `id_departamento`, `id_periodo`, `id_beneficio`;
- zero dates and null/empty-string differences;
- accented UTF-8 values and a deliberate mojibake case;
- malformed decimals/comma-decimal inputs;
- unknown category/tenant values;
- partial batch interruption and restart;
- idempotent rerun with identical counts/checksums.

### 5.9 Golden-master case schema

```json
{
  "case_id": "GM-CA1-SCORE-001",
  "rule": "ca=1 score sum",
  "inputs": {},
  "intermediates": {},
  "expected": {},
  "rounding": {},
  "null_behavior": {},
  "owner_approved": false,
  "approved_by": null,
  "approved_at": null,
  "notes": []
}
```

Rules:

- Expected values are hypotheses until the owner signs the relevant decision (D-02/D-03/D-04/D-05).
- Comparison is exact decimal comparison at the approved precision; no pixel comparison.
- Every exception has an owner and rationale.
- Cases use synthetic inputs only; no real rows and no anonymization path (A-002).
- The generator never sets `owner_approved: true`.

## 6. Test-layer matrix

| Test layer | Fixture form | Isolation | Required synthetic coverage |
|---|---|---|---|
| Domain unit | In-memory objects/builders | none | categories, factors, boundaries, provenance, null/zero |
| PostgreSQL integration | Manifest-seeded rows + migrations | ephemeral DB/schema per test, rollback/drop | tenant 83/0, cross-tenant, constraints, ordering violations, orphans |
| Web | Manifest personas/session | test server, ephemeral DB | login/inactive, permissions, antiforgery, tenant `83`/`0`, route redirects |
| ETL | CSV/JSON + expected report | isolated target/staging | duplicates, orphans, zero dates, encoding, malformed values, idempotency |
| Golden-master | JSON input/intermediate/output | no production access | approved rule branches; unapproved expected values clearly marked |
| Accessibility/browser | Manifest UI data | test server | long labels, empty states, error states, category context |

## 7. Boundary and edge-case matrix

| Area | Positive cases | Negative/boundary cases | Expected test behavior |
|---|---|---|---|
| Category | `ca=1` with 14 factors; `ca=2` with 12 factors | missing/unknown category; mixed factors; department-category mismatch | reject or quarantine; never silently coerce |
| Tenant | customer `9001`; shared `83`; unassigned `0` | cross-tenant ID; `83` as customer login; `0` assigned to customer | deny/contain; D-06 policy explicit |
| Score | 0, 1, 1000; 14/12 factor sums | negative, missing, >1000, non-integer | validation/quarantine |
| Grade | exact threshold; stale copy | missing scale; below/above range; direct format | explicit no-match/stale behavior; no invented grade |
| Provenance | detailed with factors; direct without factors | detailed flag with missing breakdown; direct mislabeled detailed | preserve provenance; do not fabricate factors |
| Acreditación | true and false | score changed with flag | score unchanged |
| Payroll | valid ordering/factor | base > monthly; monthly > annual; factor mismatch; zero/negative; missing period; currency mismatch | reject/quarantine; no silent correction |
| Benefits | fixed/occasional; valid period/level | zero/negative budget; missing/closed/overlapping period; orphan level | explicit error/quarantine; unapproved totals null |
| Performance | 200-point objectives/competencies | 0 tasks; 199/201 weights; null score; placeholder category | validation; unscored stays null; no invented category |
| ETL | clean batch; rerun | duplicates, orphans, zero dates, mojibake, malformed numbers | counts/checksums, quarantine report, idempotent restart |

## 8. Enforcement and review

- Fixture manifests must include `"synthetic": true`, `"contains_pii": false`, `"contains_secrets": false`.
- A CI PII/secret scan (T0-09) must reject real-looking names/documents/emails, production hashes/keys, connection strings, and copied uploaded files.
- A fixture reviewer checks the conventions in §2 before merge.
- `tests/Bplaboral.TestHarness/Synthetic/SyntheticDatasetGenerator` is the generator source. `GenerateAll()` returns deterministic relative file paths and contents; `WriteToDirectory()` writes them under the caller-provided root. The intended root is `tests/fixtures/synthetic/`.
- The generated set contains the 12 scenario manifests in §4, an ETL input/manifest/unapproved report under `etl/FIX-ETL-DIRTY/`, and an unapproved golden-master case under `golden/FIX-GOLDEN/`. Output is UTF-8 without a BOM and uses LF line endings.
- PostgreSQL integration loads generated JSON into a dedicated schema in a uniquely named disposable test database. It creates no application/business tables and never connects to a shared or production database.
- Production dumps, uploads, and exports are never fixture inputs. No anonymization path is authorized by this specification; fixtures are synthetic only.
- No fixture may be used to infer or declare a business formula, table disposition, or tenant policy.

## 9. Open decisions

| Decision | Impact | Status |
|---|---|---|
| D-01 fresh dump and table dispositions | No real-data derivation; fixture generator remains synthetic-only | Open |
| D-06 tenant `83`/`0` policy | Exact visibility/mutation/quarantine expectations | Open |
| D-07 30-flag mapping and trial behavior | Which permission combinations are positive vs negative | Open |
| D-02/D-03 score/grade/provenance | Detailed/direct/stale-grade expected behavior | Open |
| D-04/D-05 formulas and monthly/annual semantics | Golden-master expected values and payroll boundary expectations | Open |
| D-08 retention/hosting | Where synthetic artifacts may be stored and for how long | Open |

## 10. Governance conflict resolved (2026-12-06)

**Resolution: this specification prevails. Fixtures are synthetic-only and no anonymization path exists.**

The owner decided (constitution amendment **A-002**) that the "synthetic **or irreversibly anonymized**" wording in `constitution.md` §5/§7 is withdrawn. Consequences applied on 2026-12-06:

| Item | Before | After |
|---|---|---|
| `constitution.md:113`, `:135`, §9 rule 9 | "synthetic or irreversibly anonymized" | **synthetic-only** |
| `TASK_BACKLOG.md` T0-08 title | "Synthetic fixture generator **and anonymization toolkit**" | "Synthetic fixture generator and **deterministic dataset** toolkit" |
| `TASK_BACKLOG.md` T0-04 criterion | sanitization/irreversible-anonymization procedure | no derivation from real data; synthetic-only |
| This document | synthetic-only (already) | unchanged — now the governing rule rather than a stricter local choice |

No fixture may be derived from the 2024 dump, uploads, exports, or any real record. Any future proposal to relax this requires a new constitution amendment plus a new specification revision.
