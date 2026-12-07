# BPlaboral — Phased Migration Plan (Vertical Slices 0–5)

| Field | Value |
|---|---|
| Status | **Planning draft — Slice 0 foundation 15/21 units Done; Slice 0 acceptance pending owner review; business slices gated** |
| Version | 0.27 |
| Date | 2026-12-07 |
| Governing documents | [`constitution.md`](../../constitution.md) (binding, amendment A-001); [`docs/adr/0001-pin-dotnet-lts.md`](../adr/0001-pin-dotnet-lts.md) (Accepted; SDK pin superseded); [`docs/adr/0002-sdk-11-0-100-pin.md`](../adr/0002-sdk-11-0-100-pin.md) (Accepted) |
| Target | **`net10.0`** built with **.NET SDK `11.0.100`** and runtime `10.0.15`, ASP.NET Core MVC + Razor, Aspire-orchestrated modular monolith, PostgreSQL + EF Core |
| Scope of this document | Migration sequencing, slice boundaries, evidence register, decision gates, acceptance criteria |
| Companion task list | [`TASK_BACKLOG.md`](./TASK_BACKLOG.md) |
| Audit records | [`AUDIT_2026-12-06.md`](./AUDIT_2026-12-06.md) — toolchain re-pin, legacy evidence verification, repository repair, contradiction register; [`AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md) — current-state reconciliation, PR #27 review, decision dossiers |
| Changes made in this step | 2026-12-07: current-state reconciliation — D-01 approved/closed (41/0/33) and T0-03 Done; D-03 approved with its pure service in open PR #27; stale D-01/table-map statements marked superseded; G-EVID row corrected; no business schema, data, or gate change. 2026-12-06: toolchain re-pin replayed across the document (SDK `10.0.115` → `11.0.100`, TFM unchanged at `net10.0`), dump filename updated, owner decisions A-002 applied, evidence base re-verified. **No business schema, legacy table disposition, fixture data, or production data was created.** |

> **Current-state reconciliation (2026-12-07).** **D-01 is approved and closed** on the working snapshot (`D-01-FINAL-003`: 41 keep / 0 owner-confirmation / 33 dead/archive; 33/33 archive records complete) and **T0-03 is Done**. The signed per-table record is `docs/migration/table_reconciliation.owner.csv`; the generated template remains 74/74 `UNRESOLVED` by design. **D-03 is approved**; its pure derivation service and decision record are in open PR #27 and are **not merged into `main`**. **D-06 and D-07 remain Open.** Progress is **16 of 90 task units Done, 71 Blocked, 2 Ready (T0-06b, T0-15), T0-06 split**; no slice has owner-signed acceptance. Any statement below that still describes D-01, T0-03, or the table map as missing or Open is superseded by this note and by [`AUDIT_2026-12-07_REMEDIATION.md`](./AUDIT_2026-12-07_REMEDIATION.md); dated change-log and verification blocks are preserved as written.

> **No PII or secrets.** This plan contains schema facts, file/line citations, and aggregate counts only. It deliberately contains no worker names, identity documents, salary amounts, credentials, connection strings, or real company/user rows. Column names such as `nombre`, `documento`, and `sueldo_base` identify sensitive columns; they do not reproduce values.

---

## 0. Read this first

1. **`constitution.md` is binding; ADR 0001 (`Accepted`) records the .NET LTS pin and ADR 0002 re-pins the SDK.** The 74-table map is signed and closed under **D-01-FINAL-003** (41 keep / 0 owner-confirmation / 33 dead/archive) in `docs/migration/table_reconciliation.owner.csv`; **T0-03 is Done**. Migration reports remain absent (**G-EVID**). The repository dump is the owner-directed working snapshot (SHA-256 in §2.2); it is not a fresh production dump and T0-04 is an optional operational refresh.
2. **The database snapshot is provisional.** `Legacy/BPlaboral_database_dump.sql` is dated **2024-04-26**. Every count in this plan derived from it is a *snapshot observation*, not approved production truth (`constitution.md:74-86`).
3. **No production access, data load, credential use, or cutover is authorized by this document.** Those actions require the approval gates in `constitution.md:100` and `constitution.md:159`.
4. **D-02 and D-04 are partially approved for T2-08; D-01 and D-03 are approved; D-05/D-08 and the remaining D-02/D-04 scope remain open; D-06/D-07 are open with no signed decision** (`constitution.md:181-190`; amendment A-002). Slices whose behavior depends on them remain blocked. Do not implement a guessed formula, tenant rule, or permission mapping.
5. **G-NET is resolved.** `global.json` pins SDK **`11.0.100`** with `rollForward: latestPatch` and `allowPrerelease: false`; the target framework stays `net10.0` on runtime **`10.0.15`**. ADR 0002 (Accepted) records the re-pin and ADR 0001 remains the record of the original decision. `BPlaboral.slnx` and the scaffold projects exist; build/test/format pass with zero warnings under the new SDK (see Verification & Blockers).
6. **The legacy application remains the fallback** until each slice is accepted. Exactly one authoritative writer per live mutable resource is required (`constitution.md:139-147`).

---

## 1. Executive summary

### 1.1 Current state (evidence, not aspiration)

| Area | Observed state | Evidence |
|---|---|---|
| Legacy application | 131 PHP files, 57,649 lines; 69 JavaScript files, 15,487 lines | repository scan (commands in Verification & Blockers) |
| Legacy data | One phpMyAdmin/MariaDB dump, 74 tables, ~19,078 parsed rows, 3,790,236 bytes | `Legacy/BPlaboral_database_dump.sql` header and static parse |
| Referential integrity | **0 declared foreign keys, 0 triggers, 0 views, 0 stored procedures** | dump scan |
| Target solution | **.NET 10 target framework scaffold exists** (`net10.0` built with SDK `11.0.100`): `BPlaboral.slnx`, Domain/Application/Infrastructure/Web/AppHost/ServiceDefaults, five test projects, CPM, lock files, health/observability baseline, and an **EF Core/PostgreSQL persistence baseline** (T0-06a: empty baseline migration, no business tables); no business schema or logic | `global.json`, `BPlaboral.slnx`, build/test results, `docs/migration/PERSISTENCE_BASELINE.md` |
| ADRs | **ADR 0001 Accepted** for the .NET LTS baseline; **ADR 0002 Accepted** re-pins SDK `11.0.100`; no other ADRs present | `docs/adr/0001-pin-dotnet-lts.md`, `docs/adr/0002-sdk-11-0-100-pin.md` |
| Migration reports | **None present** | same |
| Table map | **Final signed map exists.** 41 keep / 0 owner-confirmation / 33 dead/archive in `table_reconciliation.owner.csv`; 33/33 archive records complete; template remains 74/74 `UNRESOLVED` | `docs/decisions/decision-d-01-final-003.md`; `table_reconciliation.owner.csv`; §2.3 |
| Tests / CI | **Seven harness axes exist** (131 C#/browser cases across five test projects, plus six Python scanner tests: unit, PostgreSQL integration, web, golden-master, ETL, security/tenancy, accessibility, and synthetic-fixture guard); CI includes secret/PII scans, dependency audit, migration drift, and 14-day artifact retention (T0-09, verified 2026-12-06) | `dotnet test` results; `.github/workflows/*`; §3.7 |

### 1.2 What this plan delivers

- Six vertical slices (0–5) aligned to the five core business areas in `constitution.md:50-56`.
- A dependency-ordered, autonomously executable task backlog: **84 tasks** in [`TASK_BACKLOG.md`](./TASK_BACKLOG.md).
- An evidence register that distinguishes **observed legacy code**, **snapshot data**, and **unresolved disposition**.
- Explicit blocking decision gates per task and per slice.
- Cross-cutting protocols for golden-master capture, ETL, tenancy/security testing, accessibility, and owner sign-off.

### 1.3 What is blocked *today*

| Blocked work | Gate | Why | Progress allowed while the gate is open |
|---|---|---|---|
| Schema generation / production data load | D-01, G-EVID | D-01 approved on the working snapshot; G-EVID migration reports remain absent; no fresh production dump is required for design | Solution scaffold exists; schema-neutral contracts and synthetic fixtures; no legacy business table or production load |
| Slice 1 tenant `83`/`0` behavior | D-06 | Snapshot shows `83` both as shared catalog and as an operational tenant | Tenant abstractions/interfaces; no `83`/`0` policy or shared-catalog mutation |
| Slice 1 permission mapping and trial flow | D-07 | Authoritative 22+8 mapping and trial/registration policy absent | 30-column inventory and policy interface; no mapping or trial behavior |
| Slice 2 canonical score/grade and direct-format handling | D-02 | 192/323 admin and 39/84 workshop stored scores disagree with factor sums; only 9/409 cargos are flagged detailed | 14/12 arithmetic, canonical snapshot persistence, and direct/incomplete provenance; no grade derivation |
| Slice 2 re-grade policy | D-03 | Legacy re-derives `cargos.grado` on scale change but leaves valuation copies stale | Scale CRUD/validation; no re-grade |
| Slice 3 bands, percentiles, indicators, rounding | D-04 | No owner-approved formulas; legacy labels are misleading (e.g., “percentile” is a quartile bucket of `paqueteanual` vs max) | Schemas, capture harness, synthetic cases; no formula or rounding claims |
| Slice 3 monthly vs annual semantics | D-05 | `factor = paqueteanual / sueldomensual` is client-side only; no authoritative frequency conversion | Payroll capture schema/staging; no component semantics |
| Slice 4 benefit formulas and `83`/`0` level policy | D-04, D-06 | `total`/`diferencia` are computed only on screen; old and new benefit models disagree | Level/period/benefit models; no calculation |
| Slice 5 performance scoring/categories | D-04 | Categories in the snapshot are literal placeholders; 42/43 competency scores are null | Competency/objective/task models; no scoring or categories |
| Any production deployment/cutover | D-08 | Hosting, RPO/RTO, retention, queue/session/cache undecided | Local/staging/CI only; no production access |

Open gates halt gate-dependent **behavior**, not all work. G-NET is resolved, so the solution foundation is unblocked; contract-first interfaces with mocks, synthetic-fixture ETL dry runs, and evidence capture may proceed. Table dispositions, business rules, tenant/permission policy, and production actions remain halted. §6.4 lists the allowed progress, and every duration in §8 is conditional on the named gates closing.

### 1.4 Recommended immediate actions (next 10 working days)

1. Record the **D-06 tenant policy** and **D-07 permission mapping**. They block Slice 1 (T1-01/T1-07/T1-08) and therefore every later slice. The table map is signed (D-01-FINAL-003) and T0-03 is Done; migration reports remain absent (G-EVID).
2. The repository dump is the owner-directed **working snapshot** (SHA-256 in §2.2). A fresh production schema/data inventory is **optional** per D-01; do not load production data until the staging/secret protocol is approved.
3. **G-NET is resolved** by ADR 0001 and re-pinned by ADR 0002 (`net10.0` built with SDK `11.0.100`, runtime `10.0.15`). `global.json` and the scaffold solution exist and build/test cleanly.
4. Approve the **golden-master capture protocol** (§5.1) before any formula work.
5. Sign the **permission inventory** of all 30 `p_*` columns (T1-08, D-07) and the **tenant `83`/`0` policy** (T1-01/T1-11, D-06). Both gates are **Open with no signed decision** — there is no recorded baseline (constitution amendment A-002).
6. Slice 0 remainder: **T0-06b** needs owner approval of the data conventions, **T0-10** is blocked by D-07, **T0-11** by D-08, and **T0-15** is Ready for the acceptance review. T0-12 and T0-13b are Done.
7. Use the preparation artifacts `docs/migration/ROUTE_INVENTORY.md` (T0-12) and `docs/migration/SYNTHETIC_FIXTURES_SPEC.md` (T0-08) as inputs. Both are provisional; neither changes a gate status.
8. Use `docs/migration/SECURITY_BASELINE_SPEC.md` (T0-10) and `docs/migration/ENVIRONMENT_MATRIX.md` (T0-11) as preparation inputs. Both are provisional; neither changes a gate status.
9. Use `docs/migration/OBSERVABILITY_SPEC.md` (T0-13) and `docs/migration/BACKUP_ROLLBACK_SPEC.md` (T0-14) as preparation inputs. Both are provisional; neither changes a gate status.

---

## 2. Evidence base and provenance

### 2.1 Repository inventory

> **`Legacy/` is outside version control** (owner decision A-002). It exists locally as reference material for the migration and is ignored by Git; it must never be committed and is purged of credentials and sensitive data at decommission. The tree below describes the local evidence layout, not the tracked repository.

```
bp-laboral/
├── constitution.md                     # binding, 192 lines, untracked at baseline
├── Legacy/
│   ├── app/                            # PHP 7-era application, 131 PHP files
│   │   ├── cargos/                     # jobs, descriptions, valuation (largest module)
│   │   ├── departamentos/              # departments
│   │   ├── escalas/                    # salary scales / point system
│   │   ├── matriz-nomina/              # payroll matrix
│   │   ├── matriz-jerarquizacion/      # salary bands
│   │   ├── matriz-resultados/          # results, indicators, percentiles
│   │   ├── matriz-beneficios/          # benefits matrix
│   │   ├── beneficios/                 # benefit catalog
│   │   ├── matriz-desempeno/           # performance results matrix
│   │   ├── evaluacion_desempeno/       # per-worker evaluation UI
│   │   ├── layouts/                    # session, menu, PDO connection
│   │   ├── login/, registration/       # auth and trial signup
│   │   ├── insert-empresa/, empresa/   # company onboarding/profile
│   │   └── uploads/                    # legacy files (not inspected for PII)
│   └── BPlaboral_database_dump.sql     # phpMyAdmin dump, 2024-04-26 (owner-incorporated name)
└── docs/migration/                     # this plan + backlog (new)
```

### 2.2 Dump facts

| Fact | Value | Source |
|---|---|---|
| Tool / versions | phpMyAdmin 5.2.1; MariaDB 10.11.7; PHP 7.2.34 | dump header lines 1–8 |
| Generation time | **2024-04-26 15:57** | dump header line 7 |
| Working snapshot SHA-256 | **`aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`** | `Get-FileHash Legacy/BPlaboral_database_dump.sql -Algorithm SHA256` (verified 2026-12-06); owner-directed working snapshot. The file was incorporated under this name; the SHA-256 is identical to the value recorded before the rename, so the content did not change. |
| Charset | `utf8mb4` connection; mixed `utf8mb3`/`latin1` columns | dump `SET NAMES`; `CREATE TABLE` clauses |
| Tables | **74** | `CREATE TABLE` count |
| Parsed rows | **~19,078** | static tuple parser (not a DB load) |
| Foreign keys / triggers / views / procedures | **0 / 0 / 0 / 0** | dump scan |
| Storage engines | InnoDB and MyISAM | table clauses |
| Snapshot date vs payroll periods | Payroll `periodo` codes resolve to **Ago 2020 – Mar 2023** | `periodo` lookup table; §2.6 |

> The row count is from a static parser that respects quoted strings. It is an evidence aid, not a substitute for loading the dump into PostgreSQL/MySQL under an approved isolated environment. Differences must be reported, not hidden.

### 2.3 Missing planning artifacts (material finding)

> **Superseded for the table map (2026-12-07).** D-01-FINAL-003 signed all 74 dispositions (41 keep / 0 owner-confirmation / 33 dead/archive) and T0-03 is Done; the per-table record is `table_reconciliation.owner.csv`. **Migration reports remain absent.** The text below records the earlier evidence gap and is preserved for history.

At the time of writing:

- At initial planning, `find` for `*.md`, `*ADR*`, `*migration*`, `*table*`, `*map*`, `*report*` returned **only** `constitution.md` and `Legacy/app/README.md`; ADR 0001 now exists, but the table map and migration reports still do not.
- The local git repository has one commit (`f3959ac chore: initialize clean repository`); no deleted `docs/` tree is recoverable from local `main` history or unreachable objects. The remote was not consulted.
- The constitution refers to “the current table map” with **36 keep, 11 awaiting owner confirmation, and 27 dead/archive** (`constitution.md:91`). Those totals equal 74, matching the dump, but **the per-table document is not in the workspace**.
- The constitution refers to reports that classify `token` as unused and `log_operaciones` as broken legacy code (`constitution.md:93`). Neither table exists in the dump; code still references both (`login/class.crud.php:196-233`; `login/class.crud.php:165-178`).
- The constitution refers to documentation written for a Laravel target (`constitution.md:192`), and to a `platform/` Laravel scaffold (`constitution.md:16`). **No `platform/` directory exists** in this checkout.

**Consequence:** per-table dispositions are an **evidence gap**, not a planning choice. T0-03 must recover or reconstruct the table map with signed owner disposition. Appendix A is an *evidence register*, not a disposition map.

### 2.4 Evidence precedence applied

Per `constitution.md:76-86`:

1. Approved production behavior and a fresh production snapshot — **not available**.
2. Current source and reproducible captures, with source/version/hash — **available**: `Legacy/app` at the checked-out tree; dump at 2024-04-26.
3. Existing migration reports, fixtures, ADRs — **ADR 0001 is available and Accepted**; the table map and migration reports remain unavailable.
4. Assumptions inferred from names/comments/old snapshots — used only where labelled “provisional” or “observed implementation”.

### 2.5 Provisional drift vs material semantic conflict

| Class | Observation | Handling |
|---|---|---|
| Provisional drift | 91 companies, IDs 2–104; no company rows `0` or `1`; 48/47 companies have empty admin/plant scale references | Revalidate against fresh dump; do not treat as final |
| Provisional drift | 56/91 users have `id_empresa=0`; 202/409 cargos, 152/315 payroll rows, 110/242 departments are on tenant `0` | D-06 / ETL quarantine; do not delete |
| Provisional drift | 3 admin and 5 plant scale references in `empresas` resolve to no `tipo_escala_empresarial` row | Validate; do not silently coerce |
| **Material conflict** | Tenant `83` is described by the constitution as a shared reference catalog, but the snapshot also gives it 5 users, 48 payroll rows, 56 cargos, 30 departments, 17 benefits, and 6 benefit periods | **D-06 blocks Slice 1/3/4/5 catalog and tenant behavior** |
| **Material conflict** | Two benefit generations: old `matriz_beneficios_empresa*` keyed by hash-like `codempresa` strings (mostly 32-char, some shorter; 10,185 detail rows) vs current `beneficios`/`calculos_beneficios` keyed by integer `id_empresa` | **D-01/D-06**; no automatic merge |
| **Material conflict** | Two job-description generations: `descripcion_cargos_*` (current code) vs `descripcioncargos*` (all 127/36 rows point to a single `id_cargo`) | Disposition and archive decision required |
| **Material conflict** | `permisos` has 30 `p_*` columns; code uses 24 as route guards, 1 as menu gate, 1 as department-scope list, and 4 are never referenced; the constitution's “22 documented as enforced” list is absent | **D-07** |
| **Material conflict** | Payroll `periodo` is a month code resolved through `periodo.id_meses` (e.g., `24248` = “Ago 2020”), while benefits use `periodos` (company/date ranges). Current payroll code never reads or writes `periodo` | **D-04 historical-period decision** |
| **Material conflict** | `cargos.grado` and `valoracioncargos*.grado` disagree for 156/298 joined admin rows and 31/72 joined workshop rows | **D-02** |
| **Material conflict** | Performance categories in `matriz_desempeno` are literal strings `Categoria` and `Categoria2` (one row each); 33/43 objective scores and 42/43 competency scores are null | **D-04**; no formula can be inferred |

### 2.6 Snapshot data-quality signals (aggregate only)

Method: static parse of the dump; joins by legacy integer IDs; no PII or monetary values printed.

| Signal | Count | Consequence for planning |
|---|---|---|
| Users / companies / permissions | 91 / 91 / 100 | 100 permission rows for 91 users: 11 orphan permission rows (user absent) and 2 users without a permission row; reconcile |
| Users on tenant `0` | 56 / 91 | `0` is a real population, not a rare edge |
| Users on tenant `83` | 5 / 91 | `83` is not purely a catalog row |
| Cargos on tenant `0` / `83` | 202 / 56 of 409 | Bulk data sits in exceptional tenants |
| Payroll rows on tenant `0` / `83` | 152 / 48 of 315 | Payroll parity cannot ignore `0` |
| Departments on tenant `0` / `83` | 110 / 30 of 242 | Same |
| Cargos: zero score / blank-or-zero grade | 62 / 69 of 409 | Direct/score provenance problem |
| Cargos flagged `formatodetallado=1` | 9 / 409 | Detailed breakdown exists for ~2% |
| Admin valuations: sum(14 factors) = stored `puntaje` | 131 match / 192 mismatch; 277 all-zero | Stored score is not reliably derivable |
| Workshop valuations: sum(12 factors) = stored `puntaje` | 45 match / 39 mismatch; 73 all-zero | Same |
| Admin/workshop valuation rows with `acreditacion=1` | 0 / 0 | Flag exists but is unexercised in snapshot |
| Admin/workshop valuation orphans (`id_cargo` absent) | 25 / 12 | Quarantine candidates |
| Cargos with orphan `id_departamento` | 26 | Quarantine candidates |
| Cargos whose category differs from department category | 14 | Category consistency rule needed |
| Scales: rows / distinct `tipo_empresa` | 148 / 15 | Scale identity is a string join |
| Scales: range gaps / overlaps | 3 / 3 | Validation and owner review required |
| Payroll: salary ordering violations (`base > monthly` or `monthly > annual`) | 44 / 315 | Legacy allowed invalid rows; import must quarantine |
| Payroll: `factor` disagrees with `paqueteanual/sueldomensual` (2 dp) | 90 / 315 | Rounding/truncation and comma-decimal bug |
| Payroll: orphan company / cargo / department refs | 155 / 2 / 16 | 155 includes tenants `0` and `1` with no company row |
| Benefits: calculations / periods | 42 / 10 | Only 7 companies use benefits |
| Benefits: `calculos_beneficios.total` and `.diferencia` non-zero | 0 / 42 | Columns are never populated by current code |
| Benefits: orphan benefit / period refs | 10 / 4 | Quarantine |
| Old benefit matrix detail rows | 10,185 (45 matrices, hash-like `codempresa`) | Cannot join to numeric tenants |
| Performance: `matriz_desempeno` / `evaluacion_desempeno` / `evaluacion_competencias` | 43 / 1 / 4 | Data is too thin for statistical golden masters |
| Performance: objectives / tasks / revisions | 45 / 91 / 0 | Revision table unused |
| Competencies on tenant `83` | 70 / 72 | Strong shared-catalog evidence |
| Sectors / products / glossary on tenant `83` | 98/101, 14/20, 55/57 | Same |
| Links on tenant `0` / `83` | 258 / 49 of 314 | Shared data split across both exceptions |
| `p_*` flags never referenced in PHP | 4 of 30 (`p_valoracion`, `p_matrices`, `p_tablas`, `p_editarcompe`) | D-07 |
| `p_departamentos` non-empty comma lists | 38 / 100 permission rows | Normalize to relations |
| Permission rows with blank `p_editarcompe` | 28 / 100 | Column is `char(11)` not a 0/1 flag |

### 2.7 Legacy module map

| Legacy route/module | Primary tables | Core behavior observed | Slice |
|---|---|---|---|
| `login/`, `registration/` | `usuarios`, `permisos` | Reversible password “encryption”, session login, 30-day trial signup, all 29 boolean flags granted to new trial users | S1 |
| `insert-empresa/`, `empresa/` | `empresas`, `matriz_resultados`, `matriz_jerarquizacion` | Company onboarding (no transaction), profile edit, default band row, scale fields not set at onboarding | S1 |
| `layouts/session.php`, `layouts/menu.php` | `permisos` | Section guard via `$permisos[$seccion]`; menu visibility only | S1 |
| `usuarios/` | `usuarios`, `permisos`, `departamentos` | User CRUD, 21 editable permission flags, comma-list department scope | S1 |
| `departamentos/` | `departamentos`, `permisos` | CRUD by `ca=1` / `ca=2`; new department appended to creator’s comma list; update/delete unscoped | S1/S2 |
| `escalas/` | `tipo_escala_empresarial`, `empresas`, `cargos` | Scale selection; re-derives `cargos.grado` by score range | S2 |
| `cargos/` (`ca=1` / `ca=2`, `new` / `des` / `val`) | `cargos`, `valoracioncargos*`, `descripcion_cargos_*` | Job CRUD, 14/12 factor valuation, descriptions, grade lookup | S2 |
| `matriz-nomina/` | `matriz_nomina`, `periodo` | Payroll entry/import; client-side factor; no period filtering | S3 |
| `matriz-jerarquizacion/` | `matriz_jerarquizacion`, `matriz_nomina`, `tipo_escala_empresarial` | Salary bands derived from min salary and percentage increments | S3 |
| `matriz-resultados/` | `matriz_nomina`, `matriz_resultados`, `matriz_jerarquizacion` | Aggregates, indicators, “percentile” quartile buckets | S3 |
| `beneficios/`, `matriz-beneficios/` | `beneficios`, `calculos_beneficios`, `periodos`, `beneficios_nivel_organizativo`, `nivel_organizativo` | Benefit catalog, per-period calculation, level assignment | S4 |
| `competencias/`, `evaluacion_desempeno/` | `competencias`, `objetivo`, `tarea`, `evaluacion_competencias`, `matriz_desempeno` | Competency catalog, objectives, tasks, revisions, objective score, salary-increase capture | S5 |
| `matriz-desempeno/` | `matriz_desempeno`, `matriz_nomina` | Performance results matrix and manual salary-increase fields | S5 |
| `actividades/`, `sectores/`, `productos-servicios/`, `frecuencias/`, `nivel-empresarial/`, `relacion-externa/`, `glosario/`, `links/`, `leyesdocumentos/` | reference tables | Shared/tenant catalogs; `83`-or-tenant query pattern | S1 |
| `dashboard/` | session-only | Redirect target; no business writes | S0/S1 |
| `perfil-usuario/` | `usuarios` | Self-service profile update; no tenant scope in query | S1 |

### 2.8 Legacy URL map (compatibility contract seed)

Menu routes observed in `layouts/menu.php` (and `layouts/menu2.php`):

```
/dashboard/
/usuarios
/departamentos?ca=1
/departamentos?ca=2
/cargos?ca=1&new
/cargos?ca=2&new
/cargos?ca=1&des
/cargos?ca=2&des
/cargos?ca=1&val
/cargos?ca=2&val
/escalas
/matriz-nomina?ca=1
/matriz-jerarquizacion
/matriz-resultados?ca=1&as=1
/matriz-beneficios
/matriz-desempeno/?ca=1
/evaluacion_desempeno
/competencias
/actividades
/sectores
/productos-servicios
/frecuencias
/nivel-empresarial
/relacion-externa
/glosario
/links
/leyesdocumentos
/leyesdocumentos2
/empresa
/perfil-usuario
/view-glosario
/view-links
/layouts/logout
```

**Rule:** every breaking URL must have an explicit old→new map and redirect/compatibility behavior (`constitution.md:70`, `constitution.md:141`). Proposed modern routes are in Appendix E; they are proposals, not approved. The complete observed catalogue and provisional query/auth handling are in [`ROUTE_INVENTORY.md`](./ROUTE_INVENTORY.md) (T0-12 preparation).

### 2.9 Permission inventory (observed, not disposition)

`permisos` has 34 columns: `id_permiso`, `id_usuario`, **30 `p_*` columns**, `created_at`, `updated_at` (`Legacy/BPlaboral_database_dump.sql`, `permisos` DDL; re-verified 2026-12-07). The 30 are 28 `char(1)` flags, `p_editarcompe char(11)` and `p_departamentos varchar(1000)` — the earlier "29 `char(1)`" wording was inaccurate.

| Category | Count | Flags |
|---|---|---|
| Route-section guards observed (`$seccion = '...'`) | 24 | `p_setup`, `p_usuarios`, `p_departamentos_adm`, `p_departamentos_taller`, `p_cargos`, `p_cargos_adm`, `p_cargos_taller`, `p_descripcion`, `p_descripcion_adm`, `p_descripcion_taller`, `p_escalas`, `p_valoracion_adm`, `p_valoracion_taller`, `p_nomina`, `p_jerarquizacion`, `p_resultados`, `p_beneficios`, `p_links`, `p_glosario`, `p_perfiles`, `p_perfil_organizacion`, `p_perfil_usuario`, `p_view_links`, `p_view_glosario` |
| Menu-only gate | 1 | `p_documentos` (checked in `layouts/menu.php`; save endpoints use `p_setup`) |
| Data scope, not a flag | 1 | `p_departamentos` (comma-separated IDs concatenated into `IN (...)`) |
| Never referenced in PHP | 4 | `p_valoracion`, `p_matrices`, `p_tablas`, `p_editarcompe` |
| Total | **30** | — |

The constitution says 22 are documented as enforced and 8 are not (`constitution.md:65`). **The authoritative 22/8 split is not in the workspace.** Code evidence gives 24 `$seccion` guards (including the generic save flags `p_cargos` and `p_descripcion`), one menu-only flag, one data-scope column, and four unreferenced flags.

**Count reconciliation (evidence, not approval):**

| Source | Enforced-like | Other / menu / scope / unreferenced | Total |
|---|---|---:|---:|
| Constitution (`constitution.md:65`) | 22 documented enforced | 8 | 30 |
| Observed PHP (this workspace) | 24 `$seccion` guards (includes generic save flags) | 1 menu-only (`p_documentos`) + 1 data scope (`p_departamentos`) + 4 unreferenced (`p_valoracion`, `p_matrices`, `p_tablas`, `p_editarcompe`) = 6 | 30 |
| Arithmetic candidate (**not approved**) | 24 − 2 generic save flags (`p_cargos`, `p_descripcion`) = 22 | those 2 + 1 menu + 1 scope + 4 unreferenced = 8 | 30 |

The arithmetic candidate reconciles 22+8 numerically by treating the two generic save flags as part of the constitution's 8 “other” flags. It is **not** the official mapping: T1-08 must confirm or replace it under D-07. Until then, all 30 values are preserved, no flag is dropped, and no policy is inferred from this arithmetic.

> **Code-classification correction (2026-12-07).** Re-reading the PHP gates in `AUDIT_2026-12-07_REMEDIATION.md` §9 gives 21 route-section guards, 3 write-endpoint-only guards (`p_cargos`, `p_descripcion`, `p_perfiles`), 1 data scope (`p_departamentos`), 1 menu-only (`p_documentos`) and 4 unused — 30 total. The 24-row “route-section guards” above therefore conflates save-endpoint guards with route guards; the 22/8 partition remains unapproved and is a D-07 decision.

### 2.10 Security findings that shape Slice 1

| ID | Finding | Evidence |
|---|---|---|
| SEC-01 | Passwords are reversibly encrypted (AES-256-CBC) with hardcoded key/IV constants, not hashed. The values are intentionally not reproduced here. | `login/class.crud.php:4-6`, `:25-41`; duplicated in `registration/`, `usuarios/`, `perfil-usuario/` |
| SEC-02 | Login query checks email+password but not `usuarios.status`; blocked users can authenticate. | `login/class.crud.php:52-58` |
| SEC-03 | Session cookie lifetime 7200 s; no `session_regenerate_id(true)`; login does not rotate session ID. | `layouts/session.php:2-8` |
| SEC-04 | No CSRF token in any state-changing form; all mutations rely on session cookie. | repo-wide search for `csrf`/token finds only the unused `token` table code |
| SEC-05 | Authorization is section/menu-level; generic save endpoints use generic flags (`p_departamentos`, `p_cargos`, `p_descripcion`, `p_perfiles`), allowing cross-category writes within a tenant. | `departamentos/save.php:2`; `cargos/save.php:2`; `cargos/savedescripcion.php:4`; `empresa/save.php:2` |
| SEC-06 | IDOR: department update/delete, user update/delete, and cargo delete take an object ID with no tenant predicate. | `departamentos/class.crud.php:110-160`; `usuarios/class.crud.php:212-248`; `cargos/class.crud.php:242-250` |
| SEC-07 | SQL injection surface: `p_departamentos` is concatenated into `IN (...)` in many queries; `edit_revison` concatenates a column name; multiple dynamic table/column concatenations. | `cargos/class.crud.php:504-515`, `:1231-1268`; `matriz-resultados/class.crud.php:2486-2575`; `evaluacion_desempeno/class.crud.php:490-499` |
| SEC-08 | Uploads use the client filename under the public web root (`../uploads/<empresa>/`) with no size/type/name validation. | `leyesdocumentos/class.crud.php:58-82` |
| SEC-09 | PDO exception messages are echoed to the browser in many modules. | `login/class.crud.php:135-137`; repeated `echo $e->getMessage()` across modules |
| SEC-10 | Registration grants all 29 boolean flags to every trial user, including `p_setup`; the trial date (`prueba`) is checked only by a client-side alert in `layouts/header.php`, not by the server; `usuarios.status` is not enforced at login. | `registration/class.crud.php:58-96`; `layouts/header.php:11-32`; `login/index.php:37-43` |
| SEC-11 | Excel/JSON import trusts client-supplied arrays; no schema validation, transaction, or per-row error report. | `matriz-nomina/importar.php:7-22`; `matriz-nomina/class.crud.php:1075-1330` |
| SEC-12 | Audit is not trustworthy: `log_operaciones` is referenced but absent; `auditoria` has 2,171 rows and no PHP writer; `token` table is absent. | `login/class.crud.php:165-178`; dump table list |

The target control mapping for every finding is in [`SECURITY_BASELINE_SPEC.md`](./SECURITY_BASELINE_SPEC.md) (T0-10 preparation).

---

## 3. Target architecture and engineering baseline

### 3.1 Solution layout (from `constitution.md:25-39`)

```text
src/
  Bplaboral.AppHost/          # Aspire orchestration
  Bplaboral.ServiceDefaults/  # health/telemetry defaults
  Bplaboral.Web/              # MVC, Razor, auth, authorization
  Bplaboral.Application/      # use cases, orchestration, transactions
  Bplaboral.Domain/           # pure business rules and value objects
  Bplaboral.Infrastructure/   # EF Core, PostgreSQL, storage, imports/exports
tests/
  Bplaboral.UnitTests/
  Bplaboral.IntegrationTests/
  Bplaboral.WebTests/
```

**Current scaffold (T0-02 + T0-05/T0-13; updated by T0-06a, T0-07 and T0-05b):** `BPlaboral.slnx` contains Domain, Application, Infrastructure, Web, AppHost, ServiceDefaults, UnitTests, IntegrationTests, WebTests, TestHarness, and AccessibilityTests. T0-07 adds the golden-master comparator, deterministic ETL rerun harness, cross-tenant matrix, synthetic-fixture guard, and Playwright/axe scan. Domain has no framework references; Application depends on Domain; Infrastructure depends on Application/Domain and references EF Core/Npgsql; Web depends inward. `AppHost` wires Web **with PostgreSQL by default** (`Aspire:UsePostgres` is `true` in the code default and in the AppHost settings; `Aspire__UsePostgres=false` runs Web alone) — changed and locally evidenced by `T0-05b`; `ServiceDefaults` provides health endpoints (readiness reports PostgreSQL and the data-protection key ring), correlation IDs, PII-safe JSON logging, and conditional OTLP export. AppHost/Web startup and the PostgreSQL container path were verified locally (the AppHost started `postgres:18.6`; `/health` returned `200 {"status":"ready"}` and `/alive` returned `200 {"status":"alive"}`); command/output evidence is recorded in `TASK_BACKLOG.md` under `T0-05b`. Central package management and lock files are in place; build/test/format pass with zero warnings.

### 3.2 Engineering rules

- Dependencies point inward; Domain has no ASP.NET/EF Core/PostgreSQL/Aspire references (`constitution.md:41`).
- No generic `IRepository<T>`; use `DbContext` directly in use cases; interfaces only at true external boundaries (`constitution.md:42`).
- Strongly typed IDs/value objects for `CompanyId`, `TenantKind`, `JobCategory` (`Administrative`/`Workshop`), `Score`, `Grade`, `PeriodCode`; no magic strings or dynamic SQL identifiers (`constitution.md:43`).
- Transactions only where related records must be atomic; never imply legacy multi-statement writes were atomic (`constitution.md:44`).
- Spanish-first labels and messages; legacy identifiers remain traceable in mappings (`constitution.md:48`).

### 3.3 Data conventions (proposed, subject to ADR/owner approval)

| Topic | Proposal | Rationale |
|---|---|---|
| Money | PostgreSQL `numeric(18,2)`; `.NET decimal`; explicit rounding policy per formula | Legacy uses `float(30,2)` and hides float artifacts behind display formatting; exactness is required for parity |
| Percentages/factors | `numeric(9,4)` or documented precision; no binary float | `factor` and percentage steps are parity-sensitive |
| Scores | `integer` for factor inputs and sums; `numeric` only if owner approves fractional weights | Legacy factors are `int(11)`; direct score clamps 1–1000 |
| Dates | `date` for business dates; `timestamptz` for audit; timezone policy documented | Legacy uses MySQL `timestamp`/`date`; server timezone `+00:00` in dump |
| Zero dates | Field-level substitution rule, logged row-by-row | `constitution.md:95` |
| Encoding | UTF-8 database; validate mojibake before/after ETL; Spanish collation documented | Mixed `utf8mb3`/`latin1` columns in dump |
| Identity | Preserve legacy PKs where referenced; set sequences above max imported ID | `constitution.md:94` |
| Tenant keys | `tenant_id` NOT NULL on customer-owned tables; shared catalog rows modelled explicitly, not as tenant `0` | `constitution.md:64`, `:104` |

### 3.4 Tenancy model (proposed)

- `TenantKind`: `Customer`, `SharedCatalog`, `Unassigned` — explicit exceptional cases, never ordinary tenants.
- Resolve tenant from the authenticated principal on every request; enforce in application queries and writes; EF global query filters are a safety net only (`constitution.md:104-105`).
- Department access is a normalized relation (`UserDepartmentAccess`), never a comma string; it is **additional** to tenant authorization (`constitution.md:65`, `:106`).
- Shared catalog visibility (`83`) and unassigned data (`0`) require explicit policy and tests (D-06).

### 3.5 Identity model (proposed)

- ASP.NET Core Identity for new credentials; supported password hashing.
- A single, isolated legacy-verification component for transition, keyed from secret storage, upgrading the hash immediately after successful verification; measure remaining legacy accounts; remove on approved sunset (`constitution.md:108`).
- Enforce `status`/lockout/rate limiting; antiforgery on all state changes; secure cookies; no secret values in logs (`constitution.md:110`).
- No reversible password storage and no hardcoded key in the new system.
- Control-level mapping and tests: [`SECURITY_BASELINE_SPEC.md`](./SECURITY_BASELINE_SPEC.md) (T0-10 preparation).

### 3.6 Testing strategy

| Layer | Tooling (proposed) | Required for |
|---|---|---|
| Domain unit | xUnit, no EF/HTTP/Postgres | Score/grade/band/benefit/performance rules |
| PostgreSQL integration | Testcontainers PostgreSQL, real migrations | Constraints, tenancy, transactions, queries |
| Web | `WebApplicationFactory`, Playwright for key flows | Auth, authz, antiforgery, validation, redirects |
| Golden-master | Structured JSON/YAML comparison of inputs/intermediates/outputs | Parity-sensitive calculations |
| ETL | Deterministic reruns, checksums, counts, zero dates, encoding, orphans | Every import |
| Security/tenancy | Cross-tenant matrix, export/upload/background checks | Every slice |
| Accessibility | axe-core + keyboard/manual checks, WCAG 2.2 AA | Every user-facing slice |

Test data: synthetic-only; no production rows, salaries, names, or credentials (`constitution.md:113`, `:135`, amendment A-002). The deterministic synthetic-only fixture rules and schemas are in [`SYNTHETIC_FIXTURES_SPEC.md`](./SYNTHETIC_FIXTURES_SPEC.md) (T0-08 preparation).

### 3.7 CI/CD and environments

- CI must run build, format, analyzers, unit/integration/web tests, secret scan, PII scan, dependency audit, and migration drift check.
- Environments: local (Aspire), CI (ephemeral Postgres), staging (sanitized data), production (only after D-08 and cutover gates).
- No connection strings or secrets in repository, logs, prompts, or generated docs.
- Environment boundaries, secret categories, fail-closed startup, and bridge rotation: [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md) (T0-11 preparation).
- Structured logging/tracing/metrics, correlation IDs, health/readiness, and PII/secret redaction: [`OBSERVABILITY_SPEC.md`](./OBSERVABILITY_SPEC.md) (T0-13 preparation).

### 3.8 Legacy coexistence and writer ownership

- Per resource, declare **one authoritative writer** before enabling a new writer (`constitution.md:142-143`).
- Slice 0/1: legacy remains writer for all live tables; new system is read-only or shadow.
- Slice 2+: transfer ownership table-by-table with a documented, observable, reversible cutover; no silent dual writes.
- Legacy fallback routes must not cause both systems to write the same resource.

#### 3.8.1 Authoritative writer and cutover ownership

All six resources start with **Legacy** as the sole authoritative writer. `.NET` becomes the writer only after the slice is accepted and the cutover preconditions below are met and signed. A rollback returns writer status to **Legacy**. At no point may both systems be authoritative writers for the same resource.

| Domain resource | Initial authoritative writer | Cutover precondition | Rollback / no-dual-write rule |
|---|---|---|---|
| Auth / Users / Permissions | **Legacy** | S1 accepted; D-07 signed; legacy-password bridge/rehash complete or sunset approved; user/permission ETL reconciled; security tests pass; owner sign-off | Disable `.NET` writes; legacy login remains; no dual credential or permission writes; invalidate `.NET` sessions on rollback |
| Companies / Catalogs (including shared `83`) | **Legacy** | S1 accepted; D-06/D-07 signed; shared-catalog ownership and mutation policy fixed; ETL counts/checksums reviewed; owner sign-off | Freeze shared catalogs; legacy resumes; no dual create/update; revert imported rows by batch/checksum |
| Departments / Scales / Cargos / Valuations | **Legacy** | S2 accepted; D-02/D-03 signed; canonical score/grade/provenance fixed; scale validation and ETL reviewed; owner sign-off | Stop `.NET` writes; legacy resumes; no dual score/grade writes; roll back by import batch and restore affected values |
| Payroll (PII) | **Legacy** | S3 accepted; D-04/D-05 signed; golden masters approved; PII controls verified; period model fixed; owner sign-off | No dual payroll writes; restore pre-cutover snapshot; `.NET` read-only during rollback; legacy resumes |
| Benefits | **Legacy** | S4 accepted; D-04/D-06 signed; old/new benefit-model disposition fixed; levels/periods mapped; owner sign-off | No dual benefit/period writes; legacy resumes; quarantine new rows by period and reverse the batch |
| Performance | **Legacy** | S5 accepted; D-04/D-06 signed; scoring/category approval and thin-data protocol fixed; owner sign-off | No dual evaluation/salary-increase writes; legacy resumes; roll back approval records by evaluation ID |

Post-cutover writer for each resource is `.NET`; the legacy fallback route is read-only unless a rollback explicitly returns writer status to `Legacy`. Separate application and data rollback, post-switch write/file handling, no-dual-write enforcement, and restore verification are in [`BACKUP_ROLLBACK_SPEC.md`](./BACKUP_ROLLBACK_SPEC.md) (T0-14 preparation).

---

## 4. Slice plan

### 4.0 Dependency graph

```text
S0 Foundation + evidence gate
 └─> S1 Company/Auth/Tenancy/Permissions/Catalogs
      ├─> S2 Departments/Scales/Jobs/Descriptions/Valuation
      │    └─> S3 Payroll/Bands/Results/Indicators/Percentiles
      │         └─> S5 Performance matrix/evaluations
      ├─> S4 Benefits by level & period
      └─> (S5 also needs S1 competency catalog)
```

Strictly: S0 → S1 → S2 → S3. S4 depends on S1 (organizational levels and catalogs) and can run in parallel with S2/S3 for model work; its calculations wait for D-04. S5 depends on S1 (competency catalog) and S3 (payroll link). S4/S5 may overlap S3 in model-only tasks once their gates are resolved.

### 4.1 Slice 0 — Solution foundation and evidence gate

**Goal:** a buildable, testable, observable solution skeleton and a reconciled evidence base, with no production business behavior.

**In scope**
- .NET LTS pin + ADR; solution/projects; Aspire AppHost and ServiceDefaults; PostgreSQL resource; EF Core baseline and first migration; CI; test harness; synthetic fixtures; security baseline; route inventory; observability; backup/restore drill.
- Legacy evidence pack: fresh-dump intake process, table-map reconciliation, per-table disposition, fixture revalidation plan.

**Out of scope:** any business screen, formula, import, or production data load.

**Evidence anchors:** `constitution.md:16-44` (architecture), `:72-100` (evidence/ETL), `:124-137` (tests), `:139-147` (coexistence), `global.json`, ADR 0001, `BPlaboral.slnx`, dump header and SHA-256.

**Gate status**
- **G-NET is resolved** (ADR 0001 plus ADR 0002 re-pin; target framework `net10.0` built with SDK `11.0.100`, runtime `10.0.15`); the scaffold builds and tests cleanly.
- **D-01** is approved on the signed snapshot; **G-EVID** migration reports remain absent and production schema/ETL still require the normal authorization gates.
- **D-08** blocks production deployment only, not local development.

**Exit criteria**
1. `dotnet build` and `dotnet test` pass in CI on the pinned SDK.
2. Aspire AppHost starts Web + PostgreSQL; `/health` and `/alive` pass.
3. EF Core migration creates an empty baseline schema in a real PostgreSQL container.
4. Table evidence register reconciled with owner; every table has a signed disposition or is explicitly `UNRESOLVED` (and therefore blocked).
5. Synthetic fixture generator and PII/secret scans pass.
6. Route inventory test asserts every legacy route has a mapping or an explicit “not migrated” decision.
7. Backup/restore drill documented and executed locally.

**Tasks:** T0-01 … T0-15.

### 4.2 Slice 1 — Company setup, authentication/authorization bridge, tenancy, reference catalogs

**Goal:** a tenant-safe foundation for all later slices: company onboarding/profile, login and legacy-password bridge, the 30-flag permission model with the 22+8 reconciliation, department-scope authorization, and reference catalogs including the `83`/`0` exceptions.

**In scope**
- Company aggregate/onboarding/profile; scale assignment validation.
- Identity: login, logout, lockout, status, legacy verification bridge, rehash, trial policy hook.
- Tenancy: resolution, filters, explicit `83`/`0` handling; cross-tenant test matrix.
- Permissions: 30-column inventory, policy names, 22+8 mapping, department-scope relation, user administration.
- Reference catalogs: countries, company types, sectors, products/services, salary frequencies, worker-size bands, organizational levels, glossary, links, documents.
- Upload hardening if document upload is retained in this slice.
- Legacy URL redirects for all Slice 1 routes.

**Out of scope:** departments/jobs/valuation (S2), payroll (S3), benefits (S4), performance (S5).

**Evidence anchors:** `empresas` (33 columns), `usuarios` (19), `permisos` (34), `registration/class.crud.php:44-120`, `insert-empresa/class.crud.php:178-330`, `departamentos/class.crud.php:178-208`, `layouts/session.php:9-18`, `layouts/menu.php` gates, `cargos/class.crud.php:1284-1298` (`83`-or-tenant), `actividades/class.crud.php:28`, `glosario/class.crud.php:28`, `links_interes`/`tipo_sector_empresa` tenant distributions.

**Gate status**
- **D-06** blocks `83`/`0` policy and shared-catalog mutation rules.
- **D-07** blocks the 22+8 mapping and trial/registration behavior.
- **D-01** blocks importing legacy users/companies/catalogs.
- **D-08** blocks production cutover only.

**Exit criteria**
1. Company onboarding is transactional; a failure leaves no orphan company/user/catalog row.
2. Login rejects inactive users, regenerates session, rate-limits failures, and never stores reversible passwords.
3. Every one of the 30 permission columns has a documented disposition; the 22+8 mapping is owner-signed; policies are server-enforced and tested.
4. Department scope is a relation; removing a permission takes effect on the next request; no comma SQL.
5. Cross-tenant read/write/export/upload tests pass; `83` and `0` are explicit and tested.
6. Reference catalogs are visible/mutable only under the approved policy; `83` data is not silently copied to customers.
7. Slice 1 URLs redirect or resolve; WCAG 2.2 AA checks pass for auth/company/user/catalog screens.
8. Owner signs the tenancy and authorization matrices.

**Tasks:** T1-01 … T1-16.

### 4.3 Slice 2 — Departments, salary scales, jobs, descriptions, job valuation

**Goal:** migrate the job-architecture core with correct category policy, score arithmetic, grade lookup, and provenance.

**In scope**
- Department aggregate with `ca=1` administrative / `ca=2` workshop policy; tenant scope; delete/reference rules.
- Company salary scales (`tipo_escala_empresarial`) with validation for missing references, gaps, overlaps.
- Jobs (`cargos`), descriptions (structured, not 109 flat columns), valuation factor catalog (14 admin / 12 workshop), score service, grade lookup, `acreditacion`, provenance/detail-format handling.
- Scale-change re-grade workflow with preview/apply/audit.
- Legacy ETL for departments/scales/jobs/descriptions/valuations with quarantine.

**Out of scope:** payroll amounts (S3), benefits (S4), performance (S5).

**Evidence anchors**
- Category policy: `constitution.md:60`; `tipo_categoria` rows `1=Administrativo`, `2=Planta - Taller - Fábrica`; `cargos` 326/83; `departamentos` 185/53 plus 4 rows with category `0` (unset) that require quarantine/decision.
- Score: `cargos/assets/js/valoracion-adm.js:424` (14 terms); `cargos/assets/js/valoracion-taller.js:392` (12 terms); `constitution.md:61`.
- Server persistence: `cargos/class.crud.php:253-347` (detail adm), `:349-374` (direct adm), `:376-463` (detail taller), `:465-491` (direct taller).
- `acreditacion`: `cargos/class.crud.php:275-281` (`radio_Edu[0]=="999"`), excluded from sum.
- Grade lookup: `cargos/class.crud.php:1300-1336` (`minimo <= puntaje <= maximo` and `categoria`).
- Re-grade: `escalas/class.crud.php:206-256`.
- Description tables: `descripcion_cargos_admin` (109 columns, 260 rows), `descripcion_cargos_taller` (111 columns, 77 rows); old `descripcioncargos*` (all rows on one `id_cargo`).
- Snapshot signals: 192/323 admin and 39/84 workshop sum mismatches; 277/73 all-zero; 9/409 detailed; 156/298 and 31/72 grade disagreements; 25/12 valuation orphans; 26 cargo orphans.

**Gate status**
- **D-02** is approved for T2-08 canonical score/direct/incomplete persistence; grade and other consumers remain blocked.
- **D-03** is approved (derived-only; direct uses direct-score provenance); re-grade persistence still depends on D-02.
- **D-01** blocks importing legacy job data.
- Category arithmetic (14/12 unweighted sum) is established by the constitution and code, so the factor model and sum service can proceed; **persisting a canonical grade** cannot.

**Exit criteria**
1. Department and job writes are tenant- and category-safe; cross-category writes are rejected.
2. Score service reproduces the 14/12 unweighted sum with null/zero behavior documented; `acreditacion` never changes the score.
3. Detailed save persists factors + score + grade + `formatodetallado` + actor + timestamp atomically; direct save is distinguishable by explicit provenance, not a guess.
4. Grade lookup uses the company/category scale; stale-grade behavior is explicit and tested.
5. Scale validation reports gaps/overlaps/missing references; no silent coercion.
6. ETL quarantines duplicate valuations, orphans, and mismatches; source values preserved.
7. Golden-master cases for score/grade pass with owner-approved exceptions.
8. WCAG 2.2 AA checks pass for job/description/valuation screens.

**Tasks:** T2-01 … T2-16.

### 4.4 Slice 3 — Payroll matrix, salary hierarchy/bands, results, indicators, percentiles

**Goal:** migrate payroll capture/import and the downstream compensation analysis **only after** formulas, rounding, and period semantics are owner-approved and golden-mastered.

**In scope**
- Worker payroll record (sensitive PII), salary components (base/monthly/annual/factor/currency), period model, validation, import, UI.
- Salary bands: minimum, grade increment, min/med/max step, monthly vs annual assignment, rounding.
- Results matrix: aggregates by grade/department/category, real-vs-band comparisons.
- Indicators: totals, averages, headcount, tenure, currency totals.
- Percentiles/quartile buckets with an explicit label decision.
- Historical periods and backfill.
- Reports/exports with tenant and PII controls.

**Out of scope:** benefits (S4), performance (S5).

**Evidence anchors**
- Payroll schema: `matriz_nomina` (23 columns; `nombre`, `documento`, `sueldo_base`, `sueldomensual`, `paqueteanual`, `factor`, `id_tipodivisa`, `montodivisa`, `periodo`).
- Factor: `matriz-nomina/assets/js/nomina.js:1330-1355` (`paqueteanual / sueldomensual`, 2 dp, comma); validation `:1547-1635` (client-only; zero bypass).
- Import: `matriz-nomina/class.crud.php:1075-1330` (auto-creates departments/cargos; no transaction).
- Bands: `matriz-jerarquizacion/index.php:47-73` (defaults: min salary −20%, 50% grade, 90% step); `:691-745` (min/med/max formulas); `matriz-jerarquizacion/class.crud.php:24-136` (save) and `:870-905` (min).
- Results/indicators: `matriz-resultados/class.crud.php:2728-2805` (SUM/AVG/headcount/tenure/currency); percentiles `:2486-2575` (75/50/25% of max `paqueteanual`, not statistical percentiles).
- Period: `periodo` lookup (`id_meses`, `meses`); `periodos` is a different benefits table; current PHP never reads payroll `periodo`.
- Snapshot signals: 44 ordering violations, 90/315 factor mismatches, 155 orphan company refs, 2/16 orphan cargo/dept refs.

**Gate status**
- **D-04** is approved only for T2-08 integer/no-rounding and max-1000; bands, indicators, percentiles, and historical aggregation remain blocked.
- **D-05** blocks monthly/annual/frequency semantics and currency conversion.
- **D-01** blocks importing payroll.
- **D-06** blocks tenant `0` payroll treatment.
- **D-02/D-03** only where a report consumes canonical grade.

**Exit criteria**
1. Payroll writes validate base ≤ monthly ≤ annual, factor consistency, positive amounts, date sanity, and currency; invalid rows are rejected or quarantined, never silently accepted.
2. Period model distinguishes payroll month codes from benefit periods; no table-name conflation.
3. Band formulas match owner-approved specification and golden masters, including rounding, zero/negative, and max-grade boundaries.
4. Indicators and percentile views are labelled according to approved semantics; no “percentile” label if the calculation is a quartile bucket.
5. Historical periods are queryable; current-period defaults are explicit.
6. Reports/exports are tenant-scoped and exclude PII/secrets from logs.
7. ETL is idempotent, checksummed, restartable; quarantine report reviewed.
8. Owner signs formula/rounding/golden-master exceptions.

**Tasks:** T3-01 … T3-16.

### 4.5 Slice 4 — Benefits by organizational level and period

**Goal:** migrate the benefit catalog, organizational levels, period assignment, and budget calculation under approved formulas.

**In scope**
- Organizational levels (`nivel_organizativo`) per tenant.
- Benefit catalog (`beneficios`: `Fijo`/`Ocasional`, status).
- Periods (`periodos`: name, start, end, tenant) and open/close rules.
- Benefit-to-level assignment per period (`beneficios_nivel_organizativo`).
- Calculation: amount × worker count × frequency; annual total; budget difference.
- Matrix UI, reports, ETL/quarantine.

**Out of scope:** payroll amounts (S3), performance (S5).

**Evidence anchors**
- Tables/DDL: `beneficios`, `beneficios_nivel_organizativo`, `calculos_beneficios`, `periodos`, `nivel_organizativo`; old `matriz_beneficios_empresa*`/`matriz_inicial_*`.
- Current code: `matriz-beneficios/class.crud.php:45-120` (period + upsert), `:182-305` (catalog/levels/periods/links); `matriz-beneficios/index.php:545-580` (`total = monto * cantidad_trabajadores * frecuencia`, `diferencia = presupuesto - total`).
- Snapshot: 36 benefits / 10 periods / 42 calculations; 7 companies; 10 orphan benefit refs, 4 orphan period refs; `total`/`diferencia` all zero in DB; old detail 10,185 rows keyed by hash-like `codempresa`.

**Gate status**
- **D-04** blocks calculation/rounding and frequency semantics.
- **D-06** blocks `83`/`0` level/period policy and old-model disposition.
- **D-01** blocks importing old benefit rows (hash-keyed).

**Exit criteria**
1. Levels and benefits are tenant-scoped; `83`/`0` policy is explicit.
2. Periods cannot overlap/close silently; edits to closed periods are rejected or audited.
3. Benefit assignment by level is uniquely constrained per benefit/level/period.
4. Calculation matches owner-approved formula and rounding; budget difference is computed and persisted or explicitly derived, not left as dead columns.
5. Old hash-keyed rows are quarantined with a mapping report; no loss.
6. Golden masters pass; WCAG 2.2 AA checks pass.
7. Owner signs formula and period rules.

**Tasks:** T4-01 … T4-09.

### 4.6 Slice 5 — Performance matrix and per-worker evaluations

**Goal:** migrate competencies, objectives, tasks/revisions, evaluation scoring, and salary-increase proposals **only where the scoring model is evidenced and approved**.

**In scope**
- Competency catalog (shared `83` + tenant).
- Evaluation aggregate linked to a payroll row.
- Objectives with 200-point weights; tasks with 3 revisions; quality/logro scoring.
- Objective score (observed: Σ `(peso / task_count) * calidad`).
- Competency evaluation and 200-point weights.
- Score categories/bands (not grounded; gated).
- Salary increase proposed/approved, effective date, bonus fields; audit trail.
- Matrix UI, ETL/quarantine, golden masters.

**Out of scope:** payroll base amounts (S3), benefits (S4).

**Evidence anchors**
- Schema: `competencias`, `matriz_desempeno` (16 cols), `evaluacion_desempeno` (4 cols), `evaluacion_competencias`, `objetivo`, `tarea`, `revision`.
- Shared catalog: `evaluacion_desempeno/class.crud.php:505-517` (`83` OR tenant); `cargos/class.crud.php:1284-1298`.
- Objective score: `evaluacion_desempeno/class.crud.php:223-247` (`SUM((o.peso / tarea_count.cantidad_tareas) * t.calidad)`).
- Finalize: `evaluacion_desempeno/class.crud.php:320-342` (stores client-supplied `sumanPuntaje`); `evaluacion_desempeno/evaluacion.php:489-499, 618-644` (200-point weight UI).
- Salary increase: `matriz-desempeno/class.crud.php:1446-1516` (manual fields; debug SQL echo; returns `"error"` on success); `evaluacion_desempeno/index.php:435-466`.
- Snapshot: 43 matrix rows / 1 evaluation / 4 competency rows / 45 objectives / 91 tasks / 0 revisions; 33 null objective scores; 42 null competency scores; categories only `Categoria`/`Categoria2`.

**Gate status**
- **D-04** blocks competency/objective categories, score bands, rounding, and salary-increase calculation (if any).
- **D-06** blocks `83` competency sharing.
- **D-01** blocks importing thin legacy evaluation data.
- The objective formula is observed but **not owner-approved**; implementing it as parity behavior requires D-04 sign-off.

**Exit criteria**
1. Competency catalog respects `83`/tenant policy; no silent copies.
2. Objectives reject weights that do not total 200 (or the approved rule); tasks/revisions preserve history.
3. Objective score is computed server-side from approved inputs; client-supplied totals are ignored.
4. Competency scoring and categories are implemented only per approved spec; otherwise the screen is explicitly “not migrated”.
5. Salary increases are proposed/approved with actor, timestamp, effective date, and audit; no raw SQL echo.
6. Golden masters cover the limited available cases plus synthetic edge cases.
7. WCAG 2.2 AA checks pass.
8. Owner signs scoring/category and approval workflow.

**Tasks:** T5-01 … T5-12.

---

## 5. Cross-cutting protocols

### 5.1 Golden-master capture protocol (mandatory before parity claims)

1. **Scope:** one case per rule branch and boundary: null/zero, min/max, threshold, stale grade, direct format, missing detail, rounding, currency, period boundary.
2. **Environment:** isolated legacy instance with a sanitized copy; no production writes; access authorized and logged.
3. **Record:** source/version/hash; input identifiers (hashed); intermediate values; output; rounding; null handling; locale; timezone; user role/permissions; date.
4. **Storage:** structured JSON/YAML in test fixtures generated synthetically; no names/documents/salaries/credentials. No anonymization path is authorised (amendment A-002). Fixture rules are in [`SYNTHETIC_FIXTURES_SPEC.md`](./SYNTHETIC_FIXTURES_SPEC.md).
5. **Comparison:** exact decimal comparison to the approved precision; exceptions require owner + rationale in a signed exception file.
6. **Prohibition:** pixel similarity is not calculation parity (`constitution.md:131`).

### 5.2 ETL protocol (every import)

- Staging schema, raw immutable landing, explicit transactions per batch.
- Deterministic, idempotent, restartable; row counts and checksums per table/batch.
- Identity preservation; sequences set beyond max imported ID.
- Zero-date field rules; encoding/mojibake report; orphan/ambiguous quarantine.
- No silent coercion/drop/fabrication; every replacement logged.
- Restoration drill and rollback plan before enabling a writer.
- Target must be isolated; production load only with explicit authorization (`constitution.md:97-100`).

### 5.3 Security and tenancy test matrix

For every slice, test cross-tenant: read, create, update, delete, export, upload/download, background job, shared-catalog visibility, and department-scope intersection. Verify unauthorized routes return 403/404 without leaking existence. Verify antiforgery, validation, output encoding, and that logs/artifacts contain no secrets/PII.

### 5.4 Accessibility protocol

Semantic HTML; keyboard-operable; visible focus; labels/errors associated; no color-only meaning; responsive at desktop/tablet/mobile; Spanish labels; automated axe scan plus manual keyboard/screen-reader spot checks; target WCAG 2.2 AA (`constitution.md:120-122`).

### 5.5 Owner sign-off protocol

A slice is not accepted until the owner signs: domain rules, authorization policies, calculation outputs, any workflow change, and any golden-master exception. Record decision ID, date, approver, evidence links, and scope. URL/workflow changes require an explicit old→new map (`constitution.md:70`).

### 5.6 Definition of Done (every slice)

- [ ] Schema/data mapping documented; legacy identifiers traceable.
- [ ] Authorization matrix implemented server-side and tested.
- [ ] UI implemented with Spanish labels, responsive states, WCAG 2.2 AA checks.
- [ ] Domain unit, PostgreSQL integration, web, golden-master (where applicable), ETL, security/tenancy, accessibility tests executed with results.
- [ ] Operational notes: health, logs (PII-safe), backup/restore, rollback; observability and drill details follow [`OBSERVABILITY_SPEC.md`](./OBSERVABILITY_SPEC.md) and [`BACKUP_ROLLBACK_SPEC.md`](./BACKUP_ROLLBACK_SPEC.md).
- [ ] URL compatibility/redirects mapped.
- [ ] Owner sign-off recorded.
- [ ] No PII/secrets in code, fixtures, logs, docs, or commits.
- [ ] Authoritative writer matches §3.8.1; no dual writes; rollback returns writer to `Legacy`.

---

## 6. Decision gates and blockers

### 6.1 Section 10 gates (status)

| ID | Decision needed | Status | Blocks | Can proceed without it |
|---|---|---|---|---|
| **D-01** | Fresh production schema/data and disposition of the 11 owner-confirmation tables; 74-table reconciliation sign-off | **Approved 2026-12-06** — 74-table final map 41/0/33; snapshot accepted for design/migration; T0-04 is only an optional operational refresh | Production schema generation/ETL; S1–S5 imports; any drop/merge | Evidence inventory, solution scaffold, test harness, synthetic fixtures; repo dump evidence work |
| **D-02** | Canonical score/grade when legacy copies disagree; direct-format and missing-detail valuations | **Partially approved for T2-08** — canonical score persistence, direct reference, and incomplete state; grade and other consumers remain open | S2 score/grade persistence; S3 reports consuming grade | 14/12 factor model, sum computation, provenance design |
| **D-03** | Grade always re-derived after scale change vs manually assignable | **Approved 2026-12-06** — Option A derived-only; direct uses direct score with explicit provenance; gaps/overlaps explicit | S2 scale-change/re-grade; S3 grade-based reports | Scale CRUD, validation, score service |
| **D-04** | Salary-band, percentile, indicator/regression, benefits, performance, historical-period formulas and rounding | **Partially approved for T2-08** — integer/no-rounding and max-1000 only; other formulas open | S3 bands/indicators/percentiles; S4 calculations; S5 scoring/categories | Schemas, capture harness, non-formula CRUD |
| **D-05** | Monthly income vs annual package; salary-frequency conversions | **Open** | S3 salary components/factor/currency | Schema/staging and import plumbing; not component semantics |
| **D-06** | Shared catalog visibility/mutation for tenant `83`; classification/disposition of tenant `0` | **Open — no signed owner decision** (A-002). Constraints that are *not* decisions: no silent cross-tenant leaks; shared `83` read-only until approved; `0` denied in customer flows | S1 catalogs/tenancy; S3 tenant-0 payroll; S4 levels; S5 competencies | Customer-only test tenants, explicit exceptions, read-only shared catalog |
| **D-07** | Exact legacy permission-to-policy mapping and trial/registration behavior | **Open — no signed owner decision** (A-002). Constraints that are *not* decisions: no reversible password storage; all 30 flags preserved; 22+8 split tracked, not inferred | S1 authorization/registration; exact policy names/defaults | Permission inventory, policy scaffolding, default deny |
| **D-08** | Production hosting, deployment, queue/session/cache, retention, RPO/RTO | **Open** | Production deployment/cutover; non-functional acceptance | Local Aspire, CI, staging design |

### 6.2 Constitution-derived gates

| ID | Requirement | Status | Blocks |
|---|---|---|---|
| **G-NET** | Pin exact .NET LTS in `global.json` + ADR (`constitution.md:6`, `:20`) | **Resolved — ADR 0001 Accepted, SDK pin superseded by ADR 0002; SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`** | None; scaffold/build/test complete |
| **G-EVID** | Recover/authorize the missing table map, ADRs, migration reports; reconcile dispositions | **Partially resolved — 74-table map signed and closed (41/0/33, D-01-FINAL-003); migration reports still absent** | Migration reports; no longer blocks D-01 |
| **G-FRESH** | Fresh checksummed production schema/data inventory | **Resolved/anchored — owner-directed working snapshot is the repository dump, SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`** | Working evidence only; fresh production dump still preferred for D-01 sign-off |

### 6.3 Slice/gate matrix

| Slice | D-01 | D-02 | D-03 | D-04 | D-05 | D-06 | D-07 | D-08 | G-NET |
|---|---|---|---|---|---|---|---|---|---|
| S0 | blocks schema/ETL | — | — | — | — | — | — | deploy only | resolved |
| S1 | blocks import | — | — | — | — | **blocks** | **blocks** | deploy only | resolved |
| S2 | blocks import | **blocks** | **blocks** | — | — | tenant-0 data | — | deploy only | resolved |
| S3 | blocks import | grade reports | — | **blocks** | **blocks** | tenant-0 rows | — | deploy only | resolved |
| S4 | blocks import | — | — | **blocks** | — | **blocks** | — | deploy only | resolved |
| S5 | blocks import | — | — | **blocks** | — | **blocks** | — | deploy only | resolved |

**Reading the matrix.** A `blocks` cell means the gate-dependent implementation of that slice is halted until the named decision closes; it does **not** halt foundation, interface, fixture, or evidence work. No cell is a substitute for an owner decision. The allowed progress is defined in §6.4.

### 6.4 Progress allowed while a gate is open

This applies to every gate in §6.1 and §6.2 (`D-01`–`D-08`, `G-EVID`, `G-FRESH`; **G-NET is resolved**). “Allowed” means work may be prepared or tested in isolation; it does **not** mean the behavior is approved, persisted, or production-ready.

| Work type | Allowed while gate open? | Constraints |
|---|---|---|
| Solution/platform foundation | Yes | G-NET resolved; solution scaffold exists; AppHost/PostgreSQL, EF baseline without business tables, CI, test harness, security baseline may proceed |
| Contract-first interfaces and mocks | Yes | Interfaces/value objects with explicit non-production adapters; no approved semantics persisted |
| Synthetic fixtures and ETL dry runs | Yes | Staging/isolated targets only; no production data; deterministic fixtures and quarantine reports |
| Read-only evidence capture and inventory | Yes | Authorized access only; no writes; no PII/secrets in artifacts; checksums recorded |
| UI shells and accessibility scaffolding | Yes | No workflow/calculation claims; labels marked provisional where semantics are unapproved |
| Table dispositions, tenant `83`/`0` policy, 22+8 mapping | **No** | Halted until D-01/D-06/D-07 owner sign-off; all 30 flags and all 74 tables preserved meanwhile |
| Canonical score/grade, formulas, rounding, percentiles, benefit/performance scoring | **No** | Halted until D-02/D-03/D-04/D-05; arithmetic services may be built and unit-tested but not declared parity |
| Production data load or cutover | **No** | Halted until D-01/D-08 and the cutover/rollback gates pass; no production writes |

---

## 7. Risks and mitigations

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Missing table map leads to silent data loss | High | Critical | T0-03; no drop/merge without signed disposition; quarantine all unresolved |
| Stale 2024 snapshot differs from production | High | High | Fresh dump gate; revalidate all counts/IDs; label provisional evidence |
| Guessed formulas create plausible-but-wrong parity | High | Critical | D-04 gate; golden masters; no formula from labels/sample values |
| Tenant `83`/`0` mishandled → cross-tenant leakage/data loss | High | Critical | Explicit domain kinds; D-06; cross-tenant tests; ETL quarantine |
| Legacy reversible passwords or hardcoded key leaks into new system | Medium | Critical | Isolated bridge; secret storage; rehash; scan; no copying |
| Direct-format valuations dominate and are mistaken for detailed | High | High | Provenance model; D-02; 9/409 detailed flag; mismatch reports |
| Payroll PII exposed in fixtures/logs | Medium | Critical | Synthetic data; PII classification; log redaction; scans |
| Benefit old/new models conflated | High | High | Separate models until D-01/D-06; hash-key quarantine |
| Percentile label misleads users | High | Medium | D-04 label decision; UI wording; golden master |
| Scope creep into big-bang rewrite | Medium | High | Slice gates; no production cutover; one writer per resource |
| .NET version churn | Medium | Medium | Pin + ADR; deliberate upgrade policy |

---

## 8. Execution waves (indicative, not committed dates)

**Conditional durations.** Every duration below is conditional on closure of the gates named for that wave (`D-01`–`D-08`, `G-EVID`, `G-FRESH`; **G-NET is resolved**). These are not calendar commitments. If a gate is open, the wave's gate-dependent portion is halted and its duration extends; only the work allowed by §6.4 may proceed behind interfaces, mocks, synthetic fixtures, or read-only evidence capture. No production cutover is authorized by this plan.

| Wave | Focus | Gate dependency | Allowed while gates are open | Exit |
|---|---|---|---|---|
| 0 (conditional, weeks 1–2) | Evidence recovery, snapshot anchoring, .NET pin ADR, golden-master protocol | D-01, G-EVID, G-FRESH (G-NET resolved) | Evidence inventory, checksum/intake protocol, ADR accepted, capture-protocol design; no dispositions or data load | T0-03/T0-04/T0-01 decisions recorded; snapshot SHA anchored |
| 1 (conditional, weeks 2–5) | Solution foundation, Aspire/Postgres, EF baseline, CI, test harness, security baseline | D-01 for business schema content (G-NET resolved; scaffold complete) | optional PostgreSQL container verification, non-business EF baseline, CI, harness, security baseline, synthetic fixtures | T0-02 complete; Slice 0 accepted (T0-15) after remaining Slice 0 tasks |
| 2 (conditional, weeks 5–10) | Slice 1: company/auth/tenancy/permissions/catalogs | D-06, D-07, D-01 | Tenant/permission interfaces and catalog read models/mocks; 30-column inventory; no `83`/`0` policy, mapping, or import | Slice 1 accepted (T1-16); D-01/D-06/D-07 resolved |
| 3 (conditional, weeks 9–15) | Slice 2: departments/scales/jobs/descriptions/valuation | D-02, D-06/D-07, T1-16 | 14/12 score service, grade derivation, provenance model, scale validation, descriptions model; persistence/re-grade remain D-02-gated | Slice 2 accepted (T2-16); D-02 and dependency gates resolved |
| 4 (conditional, weeks 14–22) | Slice 3 payroll/bands/results; Slice 4 benefits model in parallel after S1 | D-01, D-04, D-05 (S3), D-06 | Payroll schema/import staging, band/benefit models, capture harness, synthetic cases; no formula/rounding claims | S3/S4 accepted (T3-16/T4-09); D-01/D-04/D-05/D-06 resolved |
| 5 (conditional, weeks 20–26) | Slice 5 performance; hardening; cutover readiness | D-01, D-04, D-06, D-08 | Performance models/UI shells, competency catalog interfaces, hardening; no scoring/categories or production cutover | S5 accepted (T5-12); D-01/D-04/D-06 resolved; D-08 before any production cutover |

If a gate remains open past a wave's planning window, the wave does not silently proceed: it records the blocking gate, completes only §6.4 work, and re-plans after the owner decision. The .NET 10 scaffold (T0-01/T0-02), EF baseline (T0-06a), PostgreSQL readiness (T0-05b), CI PostgreSQL (T0-07a), seven-axis harness (T0-07), synthetic fixture generator (T0-08), and route compatibility map (T0-12) are complete; remaining Wave 1 work is the D-06/D-07 decisions and the T0-15 acceptance review.

> **Status of that sentence (2026-12-06, after T0-11b).** The EF baseline was delivered by `T0-06a`, CI execution of PostgreSQL by `T0-07a`, the PostgreSQL container path by `T0-05b`, the seven-axis harness by `T0-07`, the synthetic-only generator by `T0-08`, the CI/security gates by `T0-09`, and fail-closed deployed-configuration validation by `T0-11b`. `T0-13b` is complete; `T0-03` still needs owner evidence and `T0-12` route implementation remains. No data/business gate is closed by this note. **(Superseded 2026-12-07: T0-03 is Done under D-01-FINAL-003 and T0-12 is Done.)**

---

## 9. Non-goals

- Big-bang rewrite or production cutover in this phase.
- Copying the legacy AdminLTE presentation or URL structure verbatim.
- Recreating `token` or `log_operaciones` from old planning text (`constitution.md:93`).
- Adding a SPA, microservices, or generic repositories without an approved need.
- Dropping/merging any legacy table without signed disposition.
- Using real production rows, salaries, names, documents, or credentials in tests/docs.
- Inferring formulas from labels, sample values, or UI text.
- **Committing the legacy tree.** `Legacy/` is excluded from version control by owner decision (amendment A-002) and is purged of credentials and sensitive data at migration decommission. Any fixture or report derived from it must still follow the synthetic-only rule.

---

## 10. Change log

| Date | Version | Change | Author |
|---|---|---|---|
| 2026-12-05 | 0.1 | Initial phased plan and slice breakdown; no code/schema changes | Migration lead |
| 2026-12-05 | 0.2 | Audit response: conditional waves and allowed-progress rules; authoritative-writer/cutover table; permission-count reconciliation; Verification & Blockers section | Migration lead |
| 2026-12-05 | 0.3 | T0-03/T0-01 preparation artifacts linked; no schema or implementation change | Migration lead |
| 2026-12-05 | 0.4 | T0-12 route inventory and T0-08 synthetic-fixture specification linked; no gate/status change | Migration lead |
| 2026-12-05 | 0.5 | T0-10 security baseline and T0-11 environment matrix linked; no gate/status change | Migration lead |
| 2026-12-05 | 0.6 | T0-13 observability and T0-14 backup/rollback specifications linked; no gate/status change | Migration lead |
| 2026-12-05 | 0.7 | `.NET 10 LTS` pin accepted; solution scaffold complete; G-NET resolved, G-FRESH anchored; no schema/business logic | Migration lead |
| 2026-12-05 | 0.8 | AppHost/ServiceDefaults, `/alive`/`/health`, PII-safe logging/correlation, and route-inventory tests added; T0-13 complete; T0-05 runtime pending; no schema/business logic | Migration lead |
| 2026-12-06 | 0.9 | Owner re-pinned the toolchain to SDK `11.0.100` (ADR 0002, constitution A-001); target framework unchanged at `net10.0`. Dump filename updated to `Legacy/BPlaboral_database_dump.sql` (same SHA-256). Evidence base re-verified against the present `Legacy/` tree; Verification & Blockers split into current and historical blocks. No gate was closed and no schema/business logic was added | Migration lead |
| 2026-12-06 | 0.10 | Owner decisions recorded as constitution **A-002**: legacy tree never versioned (and purged at decommission), synthetic-only fixtures (no anonymization path), D-06/D-07 confirmed Open with no signed baseline. Plan updated accordingly and T0-06 split into T0-06a/T0-06b in the backlog. No gate closed, no behavior change | Migration lead |
| 2026-12-06 | 0.26 | D-03 approved: pure grade derivation, direct provenance, and explicit gap/overlap/incomplete states; persistence/re-grade remain D-02-gated | Migration lead |
| 2026-12-06 | 0.25 | T0-12 route contract test result formally approved (19/19, 0 failed/skipped); no route or gate change | Migration lead |
| 2026-12-06 | 0.24 | D-01 final approved: 41 keep / 0 owner-confirmation / 33 dead/archive; 33/33 archive records complete; T0-04 is only an optional operational refresh | Migration lead |
| 2026-12-06 | 0.23 | T2-08 verified with canonical PostgreSQL persistence, 1000 caps, decimal rejection, and direct/incomplete provenance; D-02/D-04 remain partially open outside T2-08 | Migration lead |
| 2026-12-06 | 0.22 | T0-03 table map approved 36/11/27; 27 dead/archive records complete; D-01 table-map baseline approved, 11 final decisions and T0-04 remain open | Migration lead |
| 2026-12-06 | 0.21 | T0-03 74-table evidence worklist expanded with context/reference evidence and retention/recoverability fields; all dispositions remain UNRESOLVED | Migration lead |
| 2026-12-06 | 0.20 | T2-08 pure domain score service verified in hosted CI (111 backend cases, axe 1/1); persistence/maximum/rounding remain D-02/D-04 | Migration lead |
| 2026-12-06 | 0.19 | T0-14 local backup/restore drill verified in hosted CI: synthetic data, counts/checksum verified, post-switch delta detected; production RPO/RTO remains D-08 | Migration lead |
| 2026-12-06 | 0.18 | T0-12 approved route map verified in hosted CI: 100-route catalog, redirects/query rules, 404 policy deferral, canonical HTTPS, and tests; 102 backend cases + axe 1/1 | Migration lead |
| 2026-12-06 | 0.17 | T0-13b verified in hosted CI: allow-listed log schema, W3C trace context, metric-label policy, exception sanitization, and EF logging test; 87 backend cases + axe 1/1 | Migration lead |
| 2026-12-06 | 0.16 | T0-11b verified in hosted CI (81 backend cases, axe 1/1); local/CI remains runnable; production secret-store choice remains D-08 | Migration lead |
| 2026-12-06 | 0.15 | T0-11b fail-closed deployed-configuration validation and startup tests delivered; local/CI remains runnable; production secret-store choice remains D-08 | Migration lead |
| 2026-12-06 | 0.14 | T0-09 verified in hosted CI: secret/PII, dependency, migration-drift, protected checks, and 14-day artifacts; no data/business decision changed | Migration lead |
| 2026-12-06 | 0.13 | T0-09 gates implemented: secret/PII scanners with tests, dependency audit, migration drift, protected job names, and 14-day artifact retention | Migration lead |
| 2026-12-06 | 0.12 | T0-07 complete: golden-master, ETL, security/tenancy, synthetic-fixture guard, and Playwright/axe harnesses with CI wiring; T0-05b acceptance evidence recorded | Migration lead |
| 2026-12-06 | 0.11 | **T0-06a delivered**: EF Core 10.0.15 + Npgsql 10.0.4 baseline, typed options on `ConnectionStrings:Default`, conditional registration, empty baseline migration (only `__EFMigrationsHistory`), pinned `dotnet-ef` 10.0.15, and PostgreSQL-backed tests. Slice 0 exit criterion 3 is now met for the empty baseline; T0-06b remains D-01-gated. No business schema, no gate closed | Migration lead |

---

## Appendix A — Table evidence register (74 tables)

**This is an evidence register, not a disposition map.** `Rows` is from a static parse of the 2024-04-26 dump. `Active PHP ref` means a literal table name appears in current `Legacy/app/**/*.php`; `no` does **not** mean dead (it may be written by an external process, retained for audit, or referenced dynamically). Dispositions remain **UNRESOLVED** until T0-03/D-01. The repeatable helper and generated template are `scripts/reconcile_legacy_evidence.py` and `docs/migration/table_reconciliation.template.md`.

| Table | Rows | Active PHP ref | Note |
|---|---:|---|---|
| `archivos_subidos` | 6 | no | Upload archive; not inspected for PII |
| `auditoria` | 2171 | no | Unknown writer; 0 FK; do not assume trustworthy audit |
| `beneficios` | 36 | yes | Current benefit catalog (int `id_empresa`) |
| `beneficios_calculos` | 162 | no | Legacy/orphan candidate; 9 columns |
| `beneficios_nivel_organizativo` | 103 | yes | Benefit↔level↔period link |
| `beneficios_niveles` | 205 | no | Legacy level table; differs from `nivel_organizativo` |
| `calculos_beneficios` | 42 | yes | Current benefit calculation inputs; `total`/`diferencia` unpopulated |
| `cargos` | 409 | yes | Jobs; 12 columns; score/grade copies |
| `cargos_10082023` | 346 | no | Dated backup copy; no writer |
| `competencias` | 72 | yes | 70/72 on tenant `83`; shared-catalog evidence |
| `departamentos` | 242 | yes | 110 on tenant `0`; `idescala` mostly unused |
| `departamentos_descripcion` | 0 | no | Empty link table |
| `descripcion_cargos_admin` | 260 | yes | Current admin descriptions, 109 columns |
| `descripcion_cargos_taller` | 77 | yes | Current workshop descriptions, 111 columns |
| `descripcioncargosadmon` | 127 | no | Old generation; all rows on one `id_cargo` |
| `descripcioncargostaller` | 36 | no | Old generation; all rows on one `id_cargo` |
| `documento` | 17 | yes | Document metadata; uploads separate |
| `empresas` | 91 | yes | IDs 2–104; no `0`/`1`; 33 columns |
| `evaluacion_competencias` | 4 | yes | Competency scores/weights |
| `evaluacion_desempeno` | 1 | yes | Thin evaluation data |
| `glosario` | 57 | yes | 55/57 on tenant `83` |
| `leyes` | 3 | no | Legal doc metadata; no PHP writer/reader |
| `links_interes` | 314 | yes | 258 on tenant `0`; 49 on `83` |
| `matriz_beneficios_empresa` | 52 | no | Old benefit matrix; hash-like `codempresa` |
| `matriz_beneficios_empresa_calculos` | 1227 | no | Old benefit calculations |
| `matriz_beneficios_empresa_detalle` | 10185 | no | Old benefit detail; largest table |
| `matriz_desempeno` | 43 | yes | Performance results; 33 null objective scores |
| `matriz_inicial_beneficios` | 38 | no | Old benefit seed |
| `matriz_inicial_beneficios_calculos` | 6 | no | Old benefit seed |
| `matriz_inicial_beneficios_niveles` | 8 | no | Old benefit seed |
| `matriz_inicial_glosario` | 38 | no | Old glossary seed |
| `matriz_inicial_links_interes` | 9 | no | Old links seed |
| `matriz_jerarquizacion` | 91 | yes | One row per company; band inputs |
| `matriz_nomina` | 315 | yes | Payroll/PII; 152 on tenant `0` |
| `matriz_nomina_respaldo_fran` | 198 | no | Dated payroll backup |
| `matriz_resultados` | 91 | yes | Budget/sales inputs per company/category |
| `matrizcalculo` | 210 | no | Unreferenced calc table; do not conflate |
| `matrizcalculodetalle` | 13 | no | Unreferenced calc detail |
| `matrizdatos` | 152 | no | Old payroll snapshot |
| `matrizresultados` | 144 | no | Old results snapshot |
| `matrizresultadosdetalle` | 11 | no | Old results detail |
| `menu` | 13 | yes | DB menu used by `menu2.php`; `menu.php` hardcoded |
| `menu25072023` | 12 | no | Dated backup |
| `menu_sub` | 26 | yes | DB submenu |
| `menu_sub25072023` | 28 | no | Dated backup |
| `menu_sub_level_2` | 8 | yes | DB submenu level 2 |
| `menu_sub_level_2_25072023` | 10 | no | Dated backup |
| `menu_sub_level_3` | 0 | yes | DB submenu level 3, empty |
| `menu_sub_level_3_25072023` | 4 | no | Dated backup |
| `nivel_organizativo` | 16 | yes | 7 on `83`; benefit level model |
| `objetivo` | 45 | yes | Objectives; 200-point weights |
| `paises` | 244 | yes | Country/currency catalog (EUR=68, USD=233) |
| `periodo` | 31 | no | Payroll month lookup (`id_meses`→label); not read by PHP |
| `periodos` | 10 | yes | Benefit periods (company/date ranges) |
| `permisos` | 100 | yes | 30 `p_*` columns for 91 users |
| `productos_servicios` | 20 | yes | 14/20 on `83` |
| `relaciones_externas` | 10 | yes | Tenant-scoped catalog |
| `relaciones_externas_descripcion` | 0 | no | Empty |
| `revision` | 0 | no | Unused revision table |
| `roles` | 3 | no | No code reference; not an auth model in use |
| `tarea` | 91 | yes | Tasks + 3 revisions/quality |
| `temp_importar_matrizdatos` | 0 | no | Import staging, empty |
| `tipo_categoria` | 2 | yes | `1=Administrativo`, `2=Planta - Taller - Fábrica` |
| `tipo_empresa` | 3 | yes | Pública/Privada/Mixta |
| `tipo_escala_empresarial` | 148 | yes | Grade ranges; 15 scale IDs |
| `tipo_escala_trabajadores` | 4 | yes | Company size bands; used by onboarding |
| `tipo_escala_trabajadores_copy` | 4 | yes | Inconsistent copy used by `escalas` |
| `tipo_frecuencia_salarial` | 6 | yes | Salary frequency catalog |
| `tipo_sector` | 5 | yes | Sector catalog |
| `tipo_sector_empresa` | 101 | yes | 98/101 on `83` |
| `usuarios` | 91 | yes | 56 on tenant `0`; reversible passwords |
| `usuarios_marketing` | 24 | no | Separate marketing list; disposition unknown |
| `valoracioncargosadmon` | 323 | yes | 14 factors; 25 orphans |
| `valoracioncargostaller` | 84 | yes | 12 factors; 12 orphans |

**Tables with no active PHP reference (33):** `archivos_subidos`, `auditoria`, `beneficios_calculos`, `beneficios_niveles`, `cargos_10082023`, `departamentos_descripcion`, `descripcioncargosadmon`, `descripcioncargostaller`, `leyes`, `matriz_beneficios_empresa`, `matriz_beneficios_empresa_calculos`, `matriz_beneficios_empresa_detalle`, `matriz_inicial_beneficios`, `matriz_inicial_beneficios_calculos`, `matriz_inicial_beneficios_niveles`, `matriz_inicial_glosario`, `matriz_inicial_links_interes`, `matriz_nomina_respaldo_fran`, `matrizcalculo`, `matrizcalculodetalle`, `matrizdatos`, `matrizresultados`, `matrizresultadosdetalle`, `menu25072023`, `menu_sub25072023`, `menu_sub_level_2_25072023`, `menu_sub_level_3_25072023`, `periodo`, `relaciones_externas_descripcion`, `revision`, `roles`, `temp_importar_matrizdatos`, `usuarios_marketing`.

> **Do not interpret this list as the constitution’s “27 dead/archive”.** It is a source-reference observation. The official 27/11/36 disposition must come from the recovered table map and owner signature.

## Appendix B — Permission columns: observed usage

| Column | Type | Observed use | Task |
|---|---|---|---|
| `p_setup` | char(1) | `$seccion` in setup modules; menu gate | T1-07/T1-08 |
| `p_usuarios` | char(1) | `$seccion` user admin | T1-07/T1-10 |
| `p_departamentos_adm` | char(1) | `$seccion` + menu | T1-08 |
| `p_departamentos_taller` | char(1) | `$seccion` + menu | T1-08 |
| `p_cargos` | char(1) | `$seccion` on cargo save | T1-08 |
| `p_cargos_adm` | char(1) | `$seccion` + menu | T1-08 |
| `p_cargos_taller` | char(1) | `$seccion` + menu | T1-08 |
| `p_descripcion` | char(1) | `$seccion` on description save | T1-08 |
| `p_descripcion_adm` | char(1) | `$seccion` + menu | T1-08 |
| `p_descripcion_taller` | char(1) | `$seccion` + menu | T1-08 |
| `p_escalas` | char(1) | `$seccion` + menu | T1-08 |
| `p_valoracion` | char(1) | **no reference** | T1-08 |
| `p_valoracion_adm` | char(1) | `$seccion` + menu | T1-08 |
| `p_valoracion_taller` | char(1) | `$seccion` + menu | T1-08 |
| `p_matrices` | char(1) | **no reference** | T1-08 |
| `p_nomina` | char(1) | `$seccion` + menu | T1-08 |
| `p_jerarquizacion` | char(1) | `$seccion` + menu | T1-08 |
| `p_resultados` | char(1) | `$seccion` + menu | T1-08 |
| `p_beneficios` | char(1) | `$seccion` + menu | T1-08 |
| `p_tablas` | char(1) | **no reference** | T1-08 |
| `p_links` | char(1) | `$seccion` + menu | T1-08 |
| `p_glosario` | char(1) | `$seccion` + menu | T1-08 |
| `p_perfiles` | char(1) | `$seccion` on company save | T1-08 |
| `p_perfil_organizacion` | char(1) | `$seccion` + menu | T1-08 |
| `p_perfil_usuario` | char(1) | `$seccion` + menu | T1-08 |
| `p_view_links` | char(1) | `$seccion` + menu | T1-08 |
| `p_view_glosario` | char(1) | `$seccion` + menu | T1-08 |
| `p_departamentos` | varchar(1000) | Comma list concatenated into SQL `IN (...)` | T1-09 |
| `p_documentos` | char(1) | Menu gate only; save endpoints use `p_setup` | T1-08 |
| `p_editarcompe` | char(11) | **no reference**; values `0`, blank, `1` | T1-08 |

## Appendix C — Computed metric method

- Static parser reads `INSERT INTO` tuples, respects single-quoted strings, backslash escapes, doubled quotes, and parentheses; counts rows per table.
- Joins use legacy integer IDs as stored; no FK exists.
- `Active PHP ref` detection is literal-name based. It is a screening aid, not proof of use: `periodo` is marked `no` because no `FROM periodo`/`INSERT INTO periodo` exists (the distinct `periodos` table and local variables use similar names), and dynamic SQL could reference a table without a literal match.
- Percentages/ratios are omitted where they could imply approval; counts are shown.
- Monetary values, names, documents, emails, and passwords were **not** printed or stored.
- All counts are provisional snapshot observations and must be revalidated against the fresh dump (D-01).

## Appendix D — Legacy terminology

| Term | Meaning | Watch-outs |
|---|---|---|
| `ca` | Category query parameter: `1` administrative, `2` workshop/plant | Not a boolean; affects factors, scales, permissions, views |
| `cargo` | Job/position | Score and grade copies exist in `cargos` and valuation tables |
| `grado` | Grade label from `tipo_escala_empresarial` | Lookup by score range; may be stale |
| `acreditacion` | Separate boolean flag | Not part of score; snapshot has 0/323 and 0/84 set |
| `valoración` | Factor-based job valuation | 14 admin factors / 12 workshop factors |
| `nómina` | Payroll matrix | Sensitive PII and salary data |
| `jerarquización` | Salary hierarchy/bands | Percentage increments, min/med/max |
| `resultados` | Results matrix/indicators | Aggregates over payroll; labels may mislead |
| `percentil` | Legacy quartile bucket | 75/50/25% of max `paqueteanual`; not statistical percentile |
| `beneficio` | Benefit | `Fijo`/`Ocasional`; period/level based |
| `nivel_organizativo` | Organizational level | Tenant-scoped; 83 has 7 |
| `competencia` | Competency | 70/72 on tenant 83 |
| `evaluación de desempeño` | Performance evaluation | Objectives 200 points; tasks/revisions |
| `periodo` | Payroll month code | Lookup `periodo.id_meses`; not `periodos` |
| `periodos` | Benefit periods | Company/date ranges; different from `periodo` |
| `empresa 83` | Shared reference catalog per constitution | Snapshot also has operational rows; D-06 |
| `empresa 0` | Unassigned data | 56 users, 202 cargos, 152 payroll rows; D-06 |

## Appendix E — Proposed route compatibility map (not approved)

| Legacy | Proposed | Notes |
|---|---|---|
| `/login`, `/logout` | `/cuenta/iniciar-sesion`, `/cuenta/salir` | Preserve `/login` redirect |
| `/registration` | `/cuenta/registro` | Gated by D-07 |
| `/dashboard` | `/panel` | Redirect |
| `/empresa` | `/empresa/perfil` | Company profile |
| `/usuarios` | `/administracion/usuarios` | Permission-gated |
| `/departamentos?ca=1` or `?ca=2` | `/organizacion/departamentos?categoria=administrativo` or `=taller` | Category visible in UI |
| `/cargos?ca=1&new` (also `ca=2`, `des`, `val`) | `/organizacion/cargos/...` | Sub-routes: `nuevo`, `descripcion`, `valoracion` |
| `/escalas` | `/organizacion/escalas` | — |
| `/matriz-nomina` | `/compensacion/nomina` | Sensitive; strict authz |
| `/matriz-jerarquizacion` | `/compensacion/bandas` | — |
| `/matriz-resultados` | `/compensacion/resultados` | — |
| `/matriz-beneficios` | `/beneficios/matriz` | — |
| `/beneficios` | `/beneficios/catalogo` | — |
| `/competencias` | `/desempeno/competencias` | Shared catalog |
| `/evaluacion_desempeno` | `/desempeno/evaluaciones` | — |
| `/matriz-desempeno` | `/desempeno/matriz` | — |
| `/glosario`, `/links`, `/leyesdocumentos` | `/catalogos/...` | Shared/tenant rules |
| `/perfil-usuario` | `/cuenta/perfil` | — |

Every mapping is provisional; final routes require the URL compatibility test (T0-12) and owner approval. The complete observed route catalogue, variants, query handling, and auth notes are in [`ROUTE_INVENTORY.md`](./ROUTE_INVENTORY.md).

## Verification & Blockers

> **Dated records, not current state.** The blocks below are the verification snapshots of the dates
> they name and are kept as written. One conclusion among them has since been superseded: `T0-05b`
> exercised the `Aspire:UsePostgres=true` PostgreSQL container path locally on 2026-12-06 — the AppHost
> started `postgres:18.6` and the web resource answered `/health` with `200 {"status":"ready"}` — and
> PostgreSQL is now part of the default local composition. No command output for that run is recorded in this repository, so it is reported verification rather than reproduced evidence. No gate is closed by this note.

### Re-verification 2026-12-06 (current tree, SDK `11.0.100`)

- `dotnet --version` — PASS (`11.0.100`).
- `dotnet --list-sdks` — PASS (`11.0.100` only; the discarded `10.0.115` is not installed).
- `dotnet --list-runtimes` — PASS (includes `Microsoft.AspNetCore.App 10.0.15` and `Microsoft.NETCore.App 10.0.15`).
- `dotnet restore BPlaboral.slnx --locked-mode` — PASS (11 projects restored from committed lock files; no lock-file change).
- `dotnet build BPlaboral.slnx -warnaserror` — PASS (0 warnings, 0 errors; nine `net10.0` assemblies).
- `dotnet test BPlaboral.slnx` — PASS (16 passed: UnitTests 5, IntegrationTests 1, WebTests 10; 0 failed).
- `dotnet format BPlaboral.slnx --verify-no-changes --no-restore` — PASS (exit 0).
- `Get-FileHash Legacy/BPlaboral_database_dump.sql -Algorithm SHA256` — PASS (`aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`, identical to the value recorded before the file was renamed).
- `python scripts/reconcile_legacy_evidence.py --check` — PASS (`OK: templates match generation (74 tables, 19078 rows, all UNRESOLVED)`).
- Legacy evidence cross-check against `Legacy/app` — PASS: 174 `path:line` citations resolve to existing files with in-range line numbers (0 missing, 0 out of range); 61 route-inventory entries that name PHP files resolve under `Legacy/app`; the dump has 74 tables and the template has the same 74 names; `permisos` has 34 columns, exactly 30 of them `p_*`; `token` and `log_operaciones` are absent from the dump, as documented; the §1.1 counts reproduce exactly (131 PHP files / 57,649 newline-counted lines; 69 JS files / 15,487 lines).
- `git rev-parse --show-toplevel` — PASS (`C:/proyectos/bp-laboral`; one repository, `origin` = `https://github.com/acamposve/bp-laboral.git`).
- Not re-run on 2026-12-06: `dotnet run --project src/Bplaboral.AppHost` (no Aspire run), any PostgreSQL operation, and any Release-configuration build. The AppHost/PostgreSQL caveat in T0-05 therefore stands unchanged.

### Re-verification 2026-12-06 (T0-06a persistence baseline)

- `dotnet tool restore` — PASS (`dotnet-ef` 10.0.15 from `.config/dotnet-tools.json`; the earlier global 10.0.3 produced a version-mismatch warning).
- `dotnet ef migrations list --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure` — PASS (`20261206101905_InitialInfrastructureBaseline`, not yet applied).
- `dotnet ef migrations script --project … --startup-project … --no-build` — PASS: the script contains **only** `__EFMigrationsHistory`; no business or legacy table.
- `dotnet build BPlaboral.slnx -warnaserror` — PASS (0 warnings, 0 errors).
- `dotnet test BPlaboral.slnx` — PASS (35 tests: UnitTests 5, IntegrationTests 15, WebTests 15; 0 failed) with `BPLABORAL_TEST_POSTGRES` pointing at a disposable PostgreSQL 18 server.
- PostgreSQL cases executed against a real server: apply, roll back, idempotent rerun, and "no business/legacy table exists" — **4 passed, 0 skipped**.
- Same suite **without** a test server — 4 skipped, 11 passed: unconfigured environments can never show a false PASS.
- `dotnet format BPlaboral.slnx --verify-no-changes` — PASS.
- **Not executed:** `dotnet ef database update` against any shared or production database, and the Aspire `Aspire:UsePostgres=true` container path.

### Historical verification (2026-12-05, before ADR 0002, SDK `10.0.115`)

Preserved as recorded. Where a line below states the SDK version, **ADR 0002 supersedes it**; the target framework (`net10.0`) and runtime (`10.0.15`) statements remain valid.

- Commands and results:
  - Files inspected: `constitution.md`; `docs/adr/0001-pin-dotnet-lts.md`; `docs/migration/MIGRATION_PLAN.md`; `docs/migration/TASK_BACKLOG.md`; `docs/migration/{SECURITY_BASELINE_SPEC,ENVIRONMENT_MATRIX,OBSERVABILITY_SPEC,BACKUP_ROLLBACK_SPEC,SYNTHETIC_FIXTURES_SPEC,ROUTE_INVENTORY}.md`; `global.json`; `BPlaboral.slnx`; `Directory.Build.props`; `Directory.Packages.props`; project files; `packages.lock.json` files.
  - `dotnet --info` — PASS (SDK `10.0.115` at the time; ASP.NET Core runtime `10.0.15`; .NET runtime `10.0.15`; `global.json` detected).
  - `dotnet --version` — PASS (`10.0.115` at the time; superseded — see Re-verification 2026-12-06).
  - `sha256sum 'Legacy/u790948797_sidecoms (2).sql'` — PASS (matches `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`; the file is now `Legacy/BPlaboral_database_dump.sql` with the same SHA-256).
  - `dotnet restore BPlaboral.slnx` — PASS (all projects restored; lock files generated).
  - `dotnet restore BPlaboral.slnx --locked-mode` — PASS (all projects restore from committed lock files).
  - `dotnet build BPlaboral.slnx -warnaserror` — PASS (0 warnings, 0 errors; 11 projects).
  - `dotnet build BPlaboral.slnx -warnaserror --no-restore` — PASS (0 warnings, 0 errors; 11 projects).
  - `dotnet build BPlaboral.slnx -c Release -warnaserror --no-restore` — PASS (0 warnings, 0 errors).
  - `dotnet test BPlaboral.slnx --filter "Category!=Accessibility"` with a local ephemeral PostgreSQL 18.6 — PASS (130 passed, 0 failed, 0 skipped: TestHarness 24, Unit 32, Integration 25, Web 49).
  - `dotnet test tests/Bplaboral.TestHarness` — PASS (24 golden-master/ETL/security/synthetic-guard/generator/operations cases).
  - `dotnet test BPlaboral.slnx --no-build --configuration Release --filter "Category!=Accessibility"` with PostgreSQL — PASS (130 passed; 0 skipped).
  - `BPLABORAL_A11Y_BASE_URL=http://127.0.0.1:5080 dotnet test tests/Bplaboral.AccessibilityTests --configuration Release` — PASS (1 axe scan; initial target-size violation fixed in `site.css`).
  - `dotnet sln BPlaboral.slnx list` — PASS (11 projects: 6 source + 5 test projects).
  - `dotnet format BPlaboral.slnx --verify-no-changes --no-restore` — PASS.
  - `find . -name packages.lock.json -not -path '*/bin/*' -not -path '*/obj/*' | wc -l` — PASS (11 lock files, one per project).
  - TRX no-skip guard (`python3 scripts/verify_trx_results.py TestResults`) after a PostgreSQL-backed backend run — PASS (5 TRX files, 72 results, 0 skipped).
  - Hosted CI for T2-08 persistence PR #24 — PASS: backend [47718498576](https://github.com/acamposve/bp-laboral/actions/runs/47718498576) (114/114, 0 skipped) and web/accessibility [47718498636](https://github.com/acamposve/bp-laboral/actions/runs/47718498636) (axe 1/1; web 48/49).
  - Hosted CI for T2-08 PR #21 — PASS: backend [47714003064](https://github.com/acamposve/bp-laboral/actions/runs/47714003064) (111/111, 0 skipped) and web/accessibility [47714003009](https://github.com/acamposve/bp-laboral/actions/runs/47714003009) (axe 1/1; web 48/49).
  - Hosted CI for T0-14 PR #20 — PASS: backend [47711446221](https://github.com/acamposve/bp-laboral/actions/runs/47711446221) (105/105, 0 skipped; backup/restore drill step) and web/accessibility [47711446255](https://github.com/acamposve/bp-laboral/actions/runs/47711446255) (axe 1/1; web 48/49). Artifacts expire 2026-12-20.
  - Hosted CI for T0-12 PR #19 — PASS: backend [47710034560](https://github.com/acamposve/bp-laboral/actions/runs/47710034560) (102/102, 0 skipped) and web/accessibility [47710034558](https://github.com/acamposve/bp-laboral/actions/runs/47710034558) (axe 1/1; web 48/49). Artifacts expire 2026-12-20.
  - Hosted CI for PR #16 — PASS: backend run [47702533286](https://github.com/acamposve/bp-laboral/actions/runs/47702533286) (72/72, 0 skipped, T0-09 gates) and web/accessibility run [47702533227](https://github.com/acamposve/bp-laboral/actions/runs/47702533227) (axe 1/1; web 22 passed, 1 readiness skip without PostgreSQL). T0-11b added nine startup-validation cases; runs [47704224045](https://github.com/acamposve/bp-laboral/actions/runs/47704224045) (81/81, 0 skipped) and [47704224033](https://github.com/acamposve/bp-laboral/actions/runs/47704224033) (axe 1/1; web 31/32). T0-13b runs [47707694117](https://github.com/acamposve/bp-laboral/actions/runs/47707694117) (87/87, 0 skipped) and [47707694101](https://github.com/acamposve/bp-laboral/actions/runs/47707694101) (axe 1/1; web 33/34). Artifacts expire 2026-12-20.
  - Python Markdown table, local-link, and task/status validators — PASS (0 table/link errors; 84 tasks; status counts match the board).
  - Secret/PII scan over solution/config/docs — PASS (no real secrets, connection strings, keys, emails, or production rows).
  - `git status --short` — reviewed; only the intended harness, workflow, CSS, and documentation changes are present; no `Legacy/` file is staged.
  - `dotnet run --project src/Bplaboral.AppHost/Bplaboral.AppHost.csproj --no-build --launch-profile http` — PASS: AppHost dashboard started, `postgres:18.6` reached `Up`, Web listened on `http://127.0.0.1:5186`, `/health` returned `200 {"status":"ready"}`, and `/alive` returned `200 {"status":"alive"}`.
  - Health/observability tests — PASS (`/alive` liveness independent of a failing readiness check, `/health` 200/503 without detail leakage, correlation ID propagation/validation, PII redaction/control-character safety, route inventory 100-row contract).
  - `dotnet` implementation checks — PASS for scaffold/health/observability baseline; no business schema, migration, or production feature was implemented.
- Unverified assumptions:
  - The pinned toolchain is SDK `11.0.100` on target framework `net10.0` and runtime `10.0.15` (ADR 0002). SDK 11 compiles `net10.0` through the installed 10.0.15 targeting packs; verified locally and by the latest hosted `main` quality runs.
  - The repository dump is the owner-directed working snapshot (SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`); it is not a fresh production dump and has not been revalidated against production.
  - The 74 legacy tables remain `UNRESOLVED`; the 36/11/27 per-table dispositions are still pending owner sign-off.
  - D-06/D-07 are **open with no signed decision**; the full tenant `83`/`0` policy and the 22+8 permission mapping remain undefined (amendment A-002).
  - D-02–D-05 and D-08 remain open; no formula, rounding, score/grade, hosting, retention, RPO/RTO, or cutover policy was decided.
  - No business code, business schema/migration, or production configuration was created; the EF baseline is empty, CI has PostgreSQL/axe jobs, and AppHost/ServiceDefaults run locally.
  - Builds/tests were run in the current workspace and hosted CI; full clean-clone reproducibility, secret/PII scans, dependency audit, migration drift, and merge-blocking retention remain T0-09.
  - The 66 harness cases cover architecture, health/correlation, redaction, PostgreSQL persistence/readiness, route inventory, golden-master/ETL/security structure, and accessibility; they do not verify business behavior.
  - AppHost dashboard/Web startup succeeded with `Aspire:UsePostgres=true`; `postgres:18.6`, `/health`, and `/alive` were verified. Long-running soak/restart behaviour was not exercised.
  - D-08 remains open for production telemetry exporter, retention, sampling, hosting, and health-endpoint exposure; `/health` is Development/`Health:ExposeReadiness` only.
- Open decision gates blocking completion:
  - `G-NET` — **resolved** (ADR 0001 Accepted; SDK pin superseded by ADR 0002 — SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`).
  - `G-FRESH` — **anchored** to the repository dump SHA-256; a fresh production dump remains preferred for D-01 final sign-off.
  - `G-EVID` — **open**; the per-table map and migration reports are still missing; ADR 0001 exists.
  - `D-01` — **open for sign-off**; all 74 table dispositions remain `UNRESOLVED`; blocks production schema/ETL and any drop/merge.
  - `D-02` — **open**; blocks canonical score/grade and direct/missing-detail handling.
  - `D-03` — **open**; blocks re-derive vs manual grade policy.
  - `D-04` — **open**; blocks bands, percentiles, indicators, benefits, performance, historical-period formulas, and rounding.
  - `D-05` — **open**; blocks monthly-vs-annual and salary-frequency semantics.
  - `D-06` — **open, no signed decision**; blocks full tenant `83`/`0` and shared-catalog policy.
  - `D-07` — **open, no signed decision**; blocks exact 22+8 permission mapping and trial/registration behavior.
  - `D-08` — **open**; blocks production hosting, deployment, retention, RPO/RTO, and cutover.
