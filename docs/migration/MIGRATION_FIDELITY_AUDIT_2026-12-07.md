# Migration Fidelity Audit — Legacy as the Behavioral Reference

| Field | Value |
|---|---|
| Status | **Read-only fidelity audit — no decision signed, no code changed, no data modified, no branch merged/pushed** |
| Date | 2026-12-07 |
| Scope | Legacy behavior reconstruction for valuation/grades (D-02), tenant ownership (D-06), authorization (D-07); fidelity classification of every business capability; defects vs intentional behavior; compatibility risks; genuine owner decisions |
| Evidence baseline | `Legacy/app` (131 PHP files, 57,649 lines), `Legacy/u790948797_sidecoms (2).sql` (74 tables, 19,078 rows, SHA-256 `aaf49d36…c301a`), `src/` implementation, tests, plan/constitution/decision records |
| New implementation baseline | `feat/d-03-grade-derivation` + `chore/audit-2026-12-07-remediation`; 130 backend tests, 1 axe scan |
| Constraints | A-002 preserved (`Legacy/` untracked, synthetic-only fixtures); no production access; no ETL/migration; no user/tenant change; no business code |

> **No PII or secrets.** Aggregate counts, schema names, internal IDs, and code citations only. No worker/company names, emails, salaries, documents, passwords, keys, connection strings, or dump row values are reproduced.

## Evidence tags used

- **Verified legacy behavior** — observed in source or data; reproducible.
- **New implementation behavior** — observed in `src/`/tests.
- **Inference** — a reasoned conclusion that is not directly proven.
- **Assumption** — a working premise that needs confirmation.
- **Recommendation** — proposed action, not an approval.
- **Owner decision required** — business authority or risk acceptance that evidence cannot settle.

---

## 1. Executive summary

**Verdict.** The new solution is a technically sound **foundation**, not yet a faithful migration. **Zero business capabilities are faithfully migrated** under the strict definition (behavior + persistence + authorization + validation implemented and tested). Three capabilities exist only as **partial Domain slices** (valuation arithmetic, direct-score provenance, grade lookup); the rest are **not migrated** or their legacy behavior is **not sufficiently understood** to claim parity. No business UI, authentication, tenancy, permission enforcement, business schema, ETL, payroll, benefits, or performance logic is implemented.

**What the legacy application actually is.** A PHP/MySQL multi-company HR application with per-user page-level permissions, company onboarding, job architecture and a 14/12-factor valuation, scale-based grades, payroll matrices, benefits, and performance evaluation. Tenant context is session-only; there are no foreign keys; every write is autocommit; several authorization and data-integrity controls are absent or bypassable.

**Most consequential findings**

1. **Valuation scores are client-authoritative.** JavaScript sums the factors and posts hidden `puntaje`/`grado`; the server stores them without recomputation. Admin: **131/323 (192 mismatches)**; workshop: **45/84 (39 mismatches)**. **189 of 192 admin** and **39 of 39 workshop** mismatches are all-zero-factor rows carrying a non-zero stored score.
2. **Grade copies disagree.** `cargos.grado` vs `valoracion*.grado` disagree for **142/298 (156 mismatches)** joined admin and **41/72 (31 mismatches)** workshop rows. Direct saves never update the valuation copy and do not clear `formatodetallado`; scale changes update only `cargos.grado`.
3. **Grade lookup uses the viewer's company scale**, not the cargo's, has no `ORDER BY`/ambiguity handling, and the re-grade SQL can mix categories because it joins `tipo_empresa` without a category predicate.
4. **Tenant 83 is hybrid:** 237 shared-catalog rows plus **230 operational rows** (cargos, payroll, departments, documents, links). Tenant 0 is **unassigned** (784 rows, no company row, onboarding target). Tenant 1 has **3 payroll rows** and no company/users; those 3 rows reference tenant-0 cargos/departments.
5. **There is no RBAC.** `roles` is unused; grants are one row per user. The **22+8 assertion is neither verified nor approved**; the actual code taxonomy is **21 route guards + 3 save-endpoint guards + 1 scope + 1 menu-only + 4 unused**.
6. **Default behavior is mostly deny**, but `$seccion`-unset routes (`/cargos/`, `/departamentos/`) fail open; update/delete endpoints are IDOR by bare `id`; generic save flags bypass category flags; permissions are session-cached; trial expiry and account status are not enforced server-side.

**Fidelity status**

| Status | Capabilities |
|---|---:|
| Faithfully migrated | **0** |
| Partially migrated (Domain-only, not usable end-to-end) | **3** — detailed score arithmetic, direct-score provenance, grade lookup |
| Not migrated | **11** |
| Legacy behavior not sufficiently understood | **5** |
| Behavior changed | **0** (no business behavior is implemented; changes exist only in design) |

**Only genuine owner decisions** are listed in §11: tenant 83/0/1 ownership and five-user access, deliberate compatibility changes when correcting defects, trial/password policy, 22/8 supersession, and grade-history/retention. Everything else is resolvable from source/data and is presented as a recommendation.

---

## 2. Method and evidence base

**Verified facts**

- Read-only inspection of 131 PHP files and the 74-table dump; static joins by legacy IDs; no application execution, no database connection, no legacy mutation.
- Reused the dependency-free dump parser from `scripts/reconcile_legacy_evidence.py`; D-02 metrics reproduced by `scripts/audit_d02_metrics.py`.
- New implementation inspected: `src/Bplaboral.Domain/Valuation/*`, `src/Bplaboral.Infrastructure/Persistence/*`, `src/Bplaboral.Web/Program.cs`, controllers, routing, tests, migrations.
- Existing plan/constitution/decisions used as claims to test, not as substitutes for source evidence.

**Limitations**

- The dump is dated 2024-04-26; counts are snapshot observations, not production truth.
- Legacy PHP was read statically; runtime behavior (warnings, PHP version coercion, browser-only paths) is inferred where noted.
- No fresh production snapshot; no owner interview.
- No golden-master captures exist; all "parity" statements below are structural, not runtime-proven.

---

## 3. Legacy behavior reconstruction

### 3.1 Entry points and session

**Verified legacy behavior**

- Every page includes `layouts/session.php`. It starts a PHP session with a 7,200-second cookie lifetime, redirects to login when `$_SESSION['user_session']` is absent, then checks `$permisos[$seccion] <> 1` unless `$seccion` is empty or `dashboard` (`Legacy/app/layouts/session.php:1-18`).
- Login joins `usuarios` → `permisos` (INNER JOIN) → `empresas` (LEFT JOIN) and requires exactly one row; a missing or duplicate permission row prevents login (`Legacy/app/login/class.crud.php:52-64`). It copies every permission column into `$_SESSION['permisos']` (`:79-105`).
- Login does **not** check `usuarios.status`, `verificado`, `prueba`, or company status. Tenant 0/empty redirects to onboarding (`Legacy/app/login/index.php:37-43`).
- Passwords are compared in SQL after a reversible AES-256-CBC transformation with hard-coded key/IV constants (`Legacy/app/login/class.crud.php:4-6`); there is no `password_hash`/`password_verify`, no CSRF token, no `session_regenerate_id`.

**New implementation behavior.** `Program.cs` has `UseAuthorization()` but **no authentication scheme, cookie handler, policy, login, CSRF, or session** (`src/Bplaboral.Web/Program.cs:1-47`). All current endpoints are anonymous; `HomeController` has no `[Authorize]`.

### 3.2 Authorization

**Verified legacy behavior**

- Authorization is a **per-user flag row**, not roles. `roles` has 3 rows and no PHP reference; `usuarios` has no role column.
- Page-level `$seccion` checks; action-level checks only on write endpoints (`cargos/save.php:1-6`, `departamentos/save.php:1-4`, `empresa/save.php:1-4`, `usuarios/save.php:1-4`, `beneficios/save.php:1-4`, `actividades/save.php:1-4`); no object-level ownership check on update/delete.
- `p_departamentos` is a comma-separated scope list used in `IN (...)` and, in `departamentos/save.php`, as a **write gate**.
- Menu visibility is separate: `p_documentos` controls only the menu entry (`layouts/menu.php:212,618`), while the pages require `p_setup` (`leyesdocumentos/index.php:2`).
- Registration grants all 29 non-`p_editarcompe` flags, including `p_setup` and `p_departamentos='1'` (`registration/class.crud.php:81-96`); only 21 flags + the scope are writable by user administration (`usuarios/class.crud.php:408-445`).

Details and the complete catalog are in §7.

### 3.3 Company onboarding

**Verified legacy behavior**

- Registration inserts a user with `prueba = now + 30 days`, omits `id_empresa` (implicit 0), sets `id_parent = self`, and grants all flags (`registration/class.crud.php:58-111`).
- Login sends the 0-user to `insert-empresa`; onboarding inserts a new `empresas` row, updates the user, and creates result/hierarchy rows (`insert-empresa/class.crud.php:209-274`). It is **not transactional**; scale fields are left empty.
- Onboarding also inserts into `tipo_sector_empresa` and `productos_servicios` without `id_empresa` (`:262-291`), which plausibly explains tenant-0 catalog rows (inference).

**New implementation behavior.** No onboarding, company, user, or registration code exists.

### 3.4 Departments and jobs

**Verified legacy behavior**

- Departments: list filtered by `id_empresa`; create sets session tenant; update/delete by bare `id` (`departamentos/class.crud.php:54-67,110-160`). Category (`ca=1` admin / `ca=2` workshop) is explicit.
- Jobs (`cargos`): tenant-scoped list; create/update/delete; `categoria`, `id_departamento`, `puntaje`, `grado`, `formatodetallado` (`cargos/class.crud.php:72-240`).
- Descriptions: current tables `descripcion_cargos_admin` (109 columns, 260 rows) and `descripcion_cargos_taller` (111 columns, 77 rows) are flat; save endpoints are generic and gated by `p_descripcion`, not the category flag (`cargos/savedescripcion.php:1-6`, `savedescripciontaller.php:1-6`).

**New implementation behavior.** No department, job, or description entity/controller/migration exists.

### 3.5 Valuation and grade (full analysis in §5)

**Verified legacy behavior**

- 14 administrative / 12 workshop factor inputs; unweighted integer sum; `acreditacion` is a separate flag and not in the sum.
- JavaScript computes the total and posts it in hidden fields; the server stores the posted value. Grade is looked up by the **session user's** company scale and filled into a hidden/editable field.
- Detailed save updates the valuation row and `cargos` in two autocommit statements; direct save updates only `cargos`; re-grade updates only `cargos.grado`.
- No rounding, no history, no transaction, no server validation.

### 3.6 Payroll, benefits, performance, content

**Verified legacy behavior (scope-level; formulas not fully reconstructed)**

- Payroll `matriz_nomina` is tenant-scoped; `factor`/`paqueteanual`/`sueldomensual` are stored; the frequency semantics and formula are not documented in code as a single rule. Queries filter by `mn.id_empresa` and category (`matriz-nomina/class.crud.php:24-31`).
- Benefits are company/period/level-based; `calculos_beneficios.total`/`diferencia` are zero in all 42 rows (snapshot), so the displayed calculation is not persisted. Old benefit matrices are dead/archive.
- Performance: `matriz_desempeno` and `evaluacion_desempeno` have no tenant column; they join to `matriz_nomina` and are scoped through `mn.id_empresa` in the main query (`evaluacion_desempeno/class.crud.php:25-45`). Categories in `matriz_desempeno` are literal placeholder strings; 42/43 competency scores are null.
- Content: links/glossary are tenant-scoped; documents upload to `uploads/` with no proven authorization/validation controls.

**New implementation behavior.** No payroll, benefit, performance, content, or upload implementation exists.

---

## 4. Database and code evidence

### 4.1 Schema shape

- 74 tables; **0 declared foreign keys, 0 triggers, 0 views, 0 stored procedures**.
- Tenant keys: 18 tables have `id_empresa`; 9 lookup tables have **no** tenant key; `permisos` is keyed by user; 33 tables are signed dead/archive.
- `cargos` has `puntaje int`, `grado varchar(255)`, `categoria`, `formatodetallado`, no scale id/version/actor.
- `valoracioncargosadmon` (323 rows) / `valoracioncargostaller` (84) carry `grado varchar(10)`, `puntaje`, factors, `acreditacion`, actor, timestamps.
- `tipo_escala_empresarial` (148 rows) has `tipo_empresa` (string code), `grado`, `minimo`, `maximo`, `categoria`; bands are updated in place; no version.
- `empresas` stores scale codes as strings; 48/91 admin and 47/91 plant references are blank.

### 4.2 Key code paths

| Behavior | Evidence |
|---|---|
| Session gate / fail-open | `layouts/session.php:9-18`; `cargos/index.php:1-24`; `departamentos/index.php:1-8` |
| Permission load | `login/class.crud.php:52-105` |
| Registration/trial | `registration/class.crud.php:58-111` |
| Onboarding (non-transactional) | `insert-empresa/class.crud.php:209-299` |
| Detailed valuation save | `cargos/class.crud.php:253-347` (admin), `:376-463` (workshop) |
| Direct save | `cargos/class.crud.php:349-374`, `:465-491` |
| Grade lookup | `cargos/class.crud.php:1300-1336`; `cargos/buscar_grado.php` |
| Scale change/re-grade | `escalas/class.crud.php:206-256` |
| Client score/grade | `cargos/assets/js/valoracion-adm.js:410-436,849-866`; hidden fields `cargos/valoracion-adm.php:2381-2382` |
| Permission edit | `usuarios/class.crud.php:408-445` |
| Grade reports | `matriz-nomina/class.crud.php:35,40,496-712`; `matriz-resultados/class.crud.php:36,88-89`; `matriz-jerarquizacion/class.crud.php:262,419-420` |

### 4.3 New implementation inventory

**Verified new behavior.** The only business-adjacent code is:

- `ValuationFactorCatalog`, `ValuationScoreService` — pure 14/12 sum, integer, max 1000, `acreditacion` excluded;
- `GradeDerivation` / `GradeDerivationService` — pure lookup (D-03);
- `ValuationScoreSnapshot` + `AddValuationScoreSnapshots` — canonical score/provenance table, no cargo/tenant/grade link;
- `LegacyRouteCatalog` + middleware — 100 redirect/404 rules;
- Home controller/views, health, logging, EF baseline.

There is **no** business entity for company, user, permission, department, cargo, description, payroll, benefit, performance, or document.

---

## 5. D-02 — Grades and valuations

### 5.1 Inputs and formula

**Verified legacy behavior**

- Administrative factors (14): education, experience, problems, supervision, financial, machinery, contacts, decisions, information, effort, mental, sensory, environmental, risk.
- Workshop factors (12): the same set without supervision and financial responsibility.
- The score is an **unweighted sum** of integer factor values; no rounding is applied; `acreditacion` is a separate radio flag (value `999` sets it to 1) and is excluded from the total.
- Detailed form: factors are radios/number inputs; JavaScript sums them with `parseInt` and writes `document.getElementById("puntaje").value` (`valoracion-adm.js:410-436`).
- Direct form: the user types `puntajevalorado`; JavaScript clamps to 1..1000 and blanks the grade below 230 (admin) / 290 (workshop) (`valoracion-adm.js:849-866`; `valoracion-taller.js:746-763`).

### 5.2 Grade assignment

**Verified legacy behavior**

- The grade is looked up with `SELECT grado FROM tipo_escala_empresarial WHERE tipo_empresa = <scale code> AND minimo <= puntaje AND maximo >= puntaje AND categoria = 1|2` (`cargos/class.crud.php:1300-1336`).
- The scale code is read from **`$_SESSION['user']['id_empresa']`**, so the lookup uses the **viewer's** company, not the cargo's company.
- There is no `ORDER BY`; `fetch()` returns an arbitrary matching row. Gaps return `false`/no row; overlaps return one of several rows arbitrarily.
- JavaScript fills the visible/hidden grade from this lookup; the server trusts the posted `grado` (`cargos/valoracion-adm.php:2381-2382`; `cargos/valoracion-taller.php:1791-1792`).

### 5.3 Persistence and update behavior

**Verified legacy behavior**

- Detailed admin: two autocommit `UPDATE`s — valuation row with factors, `puntaje`, `grado`, `acreditacion`, actor; then `cargos` with `puntaje`, `grado`, `formatodetallado=1` (`cargos/class.crud.php:253-347`).
- Detailed workshop: same with 12 factors (`:376-463`).
- Direct admin/workshop: one `UPDATE cargos SET puntaje, grado`; **no valuation row**, **no `formatodetallado` change** (`:349-374`, `:465-491`). A direct save over a detailed cargo therefore leaves stale factors and the old detailed flag.
- Re-grade on scale change: `UPDATE empresas` scale codes; `UPDATE cargos` joined to `empresas` and `tipo_escala_empresarial`, setting `cargos.grado` by score range for category 1 and category 2; three autocommit statements (`escalas/class.crud.php:206-256`). No transaction, no audit/history, no `valoracion*.grado` update.
- The re-grade joins on `tipo_empresa` only; it does not require `tipo_escala_empresarial.categoria` to equal the cargo category. For scale codes that carry both category bands (codes 1–7), a wrong-category band can match (confirmed structural defect).

### 5.4 Historical behavior and reports

**Verified legacy behavior**

- Scale bands are mutated in place; `modificado` is overwritten; no version/fingerprint. A past grade cannot be reconstructed from the database alone.
- `auditoria` stores login/logout text, not valuation/grade changes; no write history.
- Reports read `cargos.grado`:
  - `matriz-nomina` filters/selects grade and builds hard-coded per-grade aggregates (`c.grado='I'` … `'XIII'`, `categoria=1`) (`matriz-nomina/class.crud.php:35,40,496-712`);
  - `matriz-resultados` filters/groups by grade (`matriz-resultados/class.crud.php:36,88-89`);
  - `matriz-jerarquizacion` groups by grade, orders lexicographically, averages score (`matriz-jerarquizacion/class.crud.php:262,419-420`);
  - percentile charts label by grade.
- Benefits do **not** consume grade.
- Workshop grades are numeric strings (e.g., `26`…`30`) while the per-grade aggregates are hard-coded roman tokens and `categoria=1`; workshop inclusion is unclear/potentially broken (see §9).

### 5.5 Why stored values disagree — reproduced

**Verified facts.** Two different metrics are often confused. Notation below is **matches/total (mismatches)**:

| Metric | Definition | Administrative | Workshop |
|---|---|---|---:|
| Grade-copy disagreement | `cargos.grado` vs `valoracion*.grado`, trimmed, joined rows | **142/298 (156 mismatches)** | **41/72 (31 mismatches)** |
| Score agreement | stored `valoracion*.puntaje` vs unweighted factor sum, all rows | **131/323 (192 mismatches)** | **45/84 (39 mismatches)** |
| All-zero factor rows | every factor column 0 | **277** (88 stored 0, 189 stored non-zero) | **73** (34 stored 0, 39 stored non-zero) |
| Non-zero-factor mismatches | mismatch not explained by zero factors | **3** | **0** |

**Inference.** The disagreement is not arithmetic rounding. It is produced by four mechanisms: (a) client-computed scores and hidden fields; (b) direct saves that never populate factors; (c) direct saves that leave stale valuation copies and the detailed flag; (d) re-grade/scale changes that update only one copy. The **189 + 39** all-zero-factor rows with non-zero stored scores are the signature of (a)/(b); the 156/31 grade-copy disagreements are the signature of (c)/(d).

### 5.6 Recommendation (compatibility-preserving)

**Recommendation (not an approval).**

1. **Server authority, same arithmetic.** Recompute the unweighted integer sum from validated 14/12 inputs; reject decimals/negatives/>1000; keep `acreditacion` separate. Valid unchanged inputs produce the legacy total.
2. **Canonical grade.** Derive from the canonical score and the **cargo's** company + category scale, inclusive bounds; keep the grade token as text. Return explicit `NoGrade`/`ScaleGap`/`AmbiguousGrade`/`ScaleMissing`/`InvalidCategory`/`NotCalculable` (D-03) instead of an arbitrary row. Below-scale scores remain grade-less, matching the 230/290 blank behavior.
3. **Persistence.** One canonical score snapshot per valuation, linked to cargo/tenant; retain legacy `cargos.grado`/`valoracion*.grado` as immutable audit/reference columns. Append-only grade history with scale identity/fingerprint, algorithm version, provenance, actor, timestamp. Do not overwrite history.
4. **Writes.** Detailed and direct saves transactional; direct stores provenance `Direct` and never fabricates factors; incomplete detail stores `Incomplete` and no grade; clear or version the legacy `formatodetallado` rather than leaving a false detailed flag.
5. **Re-grade.** On scale publish, recompute affected cargos in one transaction with audit/history; include the category predicate; update the canonical grade, not the legacy copies; mark/report legacy copies as historical.
6. **Reports.** Read canonical grade; render category-specific columns from the cargo category and scale (do not hard-code roman tokens); mark historical/legacy-only rows with provenance. This fixes the workshop/roman mismatch and the viewer-company lookup without inventing new business meaning.
7. **Compatibility impact.** Untouched data keeps the same arithmetic; outputs change only where legacy is a confirmed defect (grade copy, viewer scale, arbitrary gap/overlap, stale detail). Those changes require owner acceptance, not a new formula.

---

## 6. D-06 — Tenant ownership

### 6.1 What 0, 1 and 83 are

**Verified facts**

- `empresas` has 91 rows, IDs 2–104; **no row 0 or 1**; `id_empresa` is `NOT NULL`.
- **83** has a complete company profile, 5 users, and 467 kept rows: **237 catalog** + **230 operational**. It is not a pure catalog.
- **0** has no company row; 56 users and **784 kept rows** (202 cargos, 110 departments, 152 payroll, 258 links, 56 users, 5 products, 1 sector). Registration creates 0 implicitly; login redirects 0 to onboarding. **0 is the unassigned/onboarding bucket**, not a customer.
- **1** has no company/users; **3 payroll rows** reference tenant-0 cargos and departments. It is an orphan tenant.
- Scale identity is a **string code**, not a foreign key: 48/91 administrative and 47/91 plant scale references are blank.

### 6.2 Table-by-table ownership (41 kept tables)

Legend: **G** global/lookup (no tenant key, shared by all); **S** shared catalog (83 + customer rows; read-only sharing observed in code for four tables); **T** tenant operational; **C** child of a tenant parent (tenant derived through the parent); **U** per-user/security; **X** technical/audit; **R** tenant registry.

| Table | Class | Rows | On 0 | On 1 | On 83 | Other | Relationship / evidence | Recommended disposition |
|---|---|---:|---:|---:|---:|---:|---|---|
| `empresas` | R | 91 | — | — | — | — | Tenant registry; no 0/1 rows | Keep as tenant registry; separate profile |
| `usuarios` | T/U | 91 | 56 | 0 | 5 | 30 | `id_empresa`; referenced by permissions | Keep tenant-scoped; platform role for 83 admin |
| `permisos` | U | 100 | — | — | — | — | Per-user flags; no tenant key | Keep per-user; convert to policies |
| `roles` | G | 3 | — | — | — | — | No role column/reference | Keep unused or retire by owner |
| `paises` | G | 244 | — | — | — | — | Global lookup | Keep global |
| `tipo_empresa` | G | 3 | — | — | — | — | Global lookup | Keep global |
| `tipo_sector` | G | 5 | — | — | — | — | Global lookup; 83-only UI writes | Keep global; server-side platform write |
| `tipo_escala_empresarial` | G | 148 | — | — | — | — | Global band table keyed by string code | Keep global; version/fingerprint |
| `tipo_escala_trabajadores` | G | 4 | — | — | — | — | Global lookup | Keep global |
| `tipo_frecuencia_salarial` | G | 6 | — | — | — | — | Global lookup; 83-only UI writes | Keep global; platform write |
| `tipo_categoria` | G | 2 | — | — | — | — | Global lookup | Keep global |
| `periodo` | G | 31 | — | — | — | — | Month code lookup; payroll uses it | Keep global |
| `menu`, `menu_sub`, `menu_sub_level_3` | G | 13/26/0 | — | — | — | — | Navigation config | Keep global; regenerate from policies |
| `competencias` | S | 72 | 0 | 0 | 70 | 2 | `id_empresa=83 OR tenant` in six queries | Keep shared read-only; customer private rows allowed |
| `tipo_sector_empresa` | S | 101 | 1 | 0 | 98 | 2 | Same shared predicate | Keep shared read-only |
| `productos_servicios` | S | 20 | 5 | 0 | 14 | 1 | Same shared predicate | Keep shared read-only |
| `glosario` | S | 57 | 0 | 0 | 55 | 2 | Shared in management screen; view uses own tenant only | Keep shared read-only; reconcile screens |
| `cargos` | T | 409 | 202 | 0 | 56 | 151 | Tenant; referenced by valuations, payroll, users, descriptions | Keep tenant-scoped; 83 read-only/re-tenant decision |
| `departamentos` | T | 242 | 110 | 0 | 30 | 102 | Tenant; referenced by cargos/payroll | Same |
| `matriz_nomina` | T | 315 | 152 | **3** | 48 | 112 | Tenant; 3 rows tenant 1 reference tenant-0 cargos/depts | Quarantine tenant 1; keep 83 read-only |
| `beneficios` | T | 36 | 0 | 0 | 17 | 19 | Tenant; old calc references | Keep/archive by benefit-retention decision |
| `periodos` | T | 10 | 0 | 0 | 6 | 4 | Tenant benefit periods | Same |
| `nivel_organizativo` | T | 16 | 0 | 0 | 7 | 9 | Tenant levels; join table references | Keep tenant-scoped |
| `documento` | T | 17 | 0 | 0 | 10 | 7 | Tenant metadata; files in `uploads/` | Keep tenant-scoped; storage/retention decision |
| `links_interes` | T | 314 | **258** | 0 | 49 | 7 | Tenant; 0 is a shared bucket among 0-users | Quarantine 0 group or migrate read-only |
| `matriz_jerarquizacion` | T | 91 | 0 | 0 | 1 | 90 | Per-company config | Keep tenant-scoped |
| `matriz_resultados` | T | 91 | 0 | 0 | 1 | 90 | Per-company config | Keep tenant-scoped |
| `valoracioncargosadmon` | C | 323 | — | — | — | — | Child of `cargos`; no tenant key | Keep via canonical valuation; legacy copy |
| `valoracioncargostaller` | C | 84 | — | — | — | — | Child of `cargos` | Same |
| `descripcion_cargos_admin` | C | 260 | — | — | — | — | Child of `cargos` via `id_cargo` | Keep via cargo |
| `descripcion_cargos_taller` | C | 77 | — | — | — | — | Child of `cargos` | Same |
| `evaluacion_desempeno` | C | 1 | — | — | — | — | Child of `matriz_nomina`; no tenant key | Keep via payroll; add tenant FK |
| `evaluacion_competencias` | C | 4 | — | — | — | — | Child of evaluation/competency | Keep via evaluation |
| `matriz_desempeno` | C | 43 | — | — | — | — | Child of payroll; references 83/88/93/101 payroll, 1 missing | Keep via payroll; quarantine unresolved |
| `objetivo` | C | 45 | — | — | — | — | Child of evaluation | Keep via evaluation |
| `tarea` | C | 91 | — | — | — | — | Child of objective | Keep via objective |
| `beneficios_nivel_organizativo` | C | 103 | — | — | — | — | Join benefit/level/period | Keep relationally |
| `auditoria` | X | 2,171 | — | — | — | — | `codempresa` hash-like; login/logout text only | Keep as legacy audit; do not treat as tenant |
| `leyes` | X/G | 3 | — | — | — | — | `codempresa` hash-like; documents | Keep/global decision; ownership unverified |

**Archive (33 dead/archive, signed):** `archivos_subidos`, `beneficios_calculos`, `beneficios_niveles`, `calculos_beneficios`, `cargos_10082023`, `departamentos_descripcion`, `descripcioncargosadmon`, `descripcioncargostaller`, `matriz_beneficios_empresa*` (3), `matriz_inicial_*` (5), `matriz_nomina_respaldo_fran`, `matrizcalculo`, `matrizcalculodetalle`, `matrizdatos`, `matrizresultados`, `matrizresultadosdetalle`, four dated menu copies, `relaciones_externas` + description, `revision`, `temp_importar_matrizdatos`, `tipo_escala_trabajadores_copy`, `usuarios_marketing`, `menu_sub_level_2`. Dispositions are already owner-signed; no action here.

### 6.3 Query enforcement and cross-tenant references

**Verified facts**

- Tenant is taken from the session; no request parameter sets `id_empresa`. List queries and inserts use `id_empresa`; update/delete statements use bare `id` (no tenant predicate) for departments, cargos, users, and shared catalogs.
- Shared reads are the literal `id_empresa = 83 OR <tenant>` in six queries (`actividades`, `cargos`, `competencias`, `evaluacion_desempeno`, `glosario`, `productos-servicios`).
- Reference consistency (resolved rows):
  - `cargos.id_departamento → departamentos`: **383 same-tenant, 0 cross**, 26 unresolved;
  - `matriz_nomina.id_cargo → cargos`: **310 same, 3 cross** (tenant 1 → tenant 0), 2 unresolved;
  - `matriz_nomina.id_departamento → departamentos`: **296 same, 3 cross**, 16 unresolved;
  - `usuarios.idcargo → cargos`: **10 same, 0 cross**, 81 unresolved.
- `matriz_desempeno` references payroll of tenants **83 (24), 88 (6), 101 (7), 93 (5), 1 missing**; `evaluacion_desempeno` references 83 (1). The table has no tenant column; the main query scopes through `mn.id_empresa`, but nothing in the schema prevents a cross-tenant reference.

**Inference.** The legacy boundary is enforced by session plus join filters, not by constraints. Tenant 1 is the only observed core cross-tenant reference; performance is a global-shaped table whose safety depends entirely on query discipline.

### 6.4 The 230 operational rows on 83

See the per-table counts and references in the table above. Summary:

| Table | 83 rows | Key references |
|---|---:|---|
| `usuarios` | 5 | 1 authored 7 admin valuations; 4 have cargos in 83 |
| `cargos` | 56 | 43 admin + 13 workshop valuations, 43 + 13 descriptions, 46 payroll, 4 users |
| `departamentos` | 30 | 42 cargos, 32 payroll; 21 distinct referenced |
| `matriz_nomina` | 48 | 24 performance + 1 evaluation; 18 distinct |
| `beneficios` | 17 | 16 old-calc refs; 14 distinct |
| `periodos` | 6 | 23 old-calc refs; 4 distinct |
| `nivel_organizativo` | 7 | no live refs |
| `documento` | 10 | no refs |
| `links_interes` | 49 | no refs |
| `matriz_jerarquizacion` | 1 | no refs |
| `matriz_resultados` | 1 | no refs |

**Recommendation.** Shared read-only applies only to the **four catalogs**. The 230 operational rows should be preserved read-only under tenant 83 (or re-tenanted only with owner evidence), never exposed to customer flows, and never made globally visible by a `SharedCatalog` kind alone. The five users: user 61 is the de-facto platform admin (29/29 flags, verified, authored valuations); the other four are partial/pending and should be restricted or quarantined. No user is disabled or changed.

**Owner decision required.** Whether 83 operational data is production, demo, or historical; whether to re-tenant it; disposition of tenant 0/1; access for the five users. These are business/data-ownership decisions, not code questions.

---

## 7. D-07 — Authorization

### 7.1 Actual model

**Verified legacy behavior**

- One `permisos` row per user; login INNER JOINs it; a missing row prevents login, duplicate rows fail `rowCount()==1`.
- `layouts/session.php` copies flags into the session at login and checks `$permisos[$seccion] <> 1`; missing keys fail closed, but an **unset `$seccion`** bypasses the check.
- Menu visibility is separate and is not authorization.
- There is no role→permission relation; `roles` is unused; `usuarios.id_parent` and `menuacceso` have no authorization effect.
- Only 21 boolean flags + `p_departamentos` are writable by user administration; all 29 non-`p_editarcompe` flags are granted at registration.

### 7.2 Complete 30-column catalog

Classes: **R** route/page gate via `$seccion`; **S** write-endpoint gate; **Q** data scope; **M** menu-only; **U** unenforced at runtime (no route/action gate).

| # | Column | Class | Observed effect | Evidence | Proposed policy |
|---:|---|---|---|---|---|
| 1 | `p_setup` | R | Super-flag for activities/documents/other setup | `actividades/index.php:2`; `layouts/menu.php:132` | Split into `Platform.Setup` + module policies |
| 2 | `p_usuarios` | R | User administration | `usuarios/index.php:2` | `Users.Read/Write` |
| 3 | `p_departamentos_adm` | R | Departments, category 1 | `departamentos/index.php:3` | `Departments.Admin.Read/Write` |
| 4 | `p_departamentos_taller` | R | Departments, category 2 | `departamentos/index.php:6` | `Departments.Workshop.Read/Write` |
| 5 | `p_cargos` | S | Generic cargo/valuation save (not category-specific) | `cargos/save.php:2` | Compatibility write claim only; category policies |
| 6 | `p_cargos_adm` | R | Jobs, category 1 | `cargos/index.php:4` | `Cargos.Admin.Read/Write` |
| 7 | `p_cargos_taller` | R | Jobs, category 2 | `cargos/index.php:15` | `Cargos.Workshop.Read/Write` |
| 8 | `p_descripcion` | S | Generic description save | `cargos/savedescripcion.php:4` | Compatibility write; category policies |
| 9 | `p_descripcion_adm` | R | Descriptions, category 1 | `cargos/index.php:7` | `Descriptions.Admin.Read/Write` |
| 10 | `p_descripcion_taller` | R | Descriptions, category 2 | `cargos/index.php:18` | `Descriptions.Workshop.Read/Write` |
| 11 | `p_escalas` | R | Salary scales | `escalas/index.php:2` | `Scales.Read/Write` |
| 12 | `p_valoracion` | U | Registration insert only | `registration/class.crud.php:92` | Deny-only legacy claim |
| 13 | `p_valoracion_adm` | R | Valuation, category 1 | `cargos/index.php:10` | `Valuation.Admin.Read/Write` |
| 14 | `p_valoracion_taller` | R | Valuation, category 2 | `cargos/index.php:21` | `Valuation.Workshop.Read/Write` |
| 15 | `p_matrices` | U | Registration insert only | `registration/class.crud.php:95` | Deny-only legacy claim |
| 16 | `p_nomina` | R | Payroll matrix | `matriz-nomina/index.php:2` | `Payroll.Read` |
| 17 | `p_jerarquizacion` | R | Salary hierarchy | `matriz-jerarquizacion/index.php:2` | `Bands.Read` |
| 18 | `p_resultados` | R | Results matrix/percentiles | `matriz-resultados/index.php:2` | `Results.Read` |
| 19 | `p_beneficios` | R | Benefits | `beneficios/index.php:2` | `Benefits.Read/Write` |
| 20 | `p_tablas` | U | Registration insert only | `registration/class.crud.php:100` | Deny-only legacy claim |
| 21 | `p_links` | R | Links administration | `links/index.php:2` | `Links.Read/Write` |
| 22 | `p_glosario` | R | Glossary administration | `glosario/index.php:2` | `Glossary.Read/Write` |
| 23 | `p_perfiles` | S | Company profile save | `empresa/save.php:2` | `Company.Profile.Write` |
| 24 | `p_perfil_organizacion` | R | Company/organization profile | `empresa/index.php:2` | `Company.Organization.Read/Write` |
| 25 | `p_perfil_usuario` | R | Own profile | `perfil-usuario/index.php:2` | `Profile.Self.Read/Write` |
| 26 | `p_view_links` | R | Links read view | `view-links/index.php:2` | `Links.Read` |
| 27 | `p_view_glosario` | R | Glossary read view | `view-glosario/index.php:2` | `Glossary.Read` |
| 28 | `p_departamentos` | Q | Department scope list; also gates `departamentos/save.php` | `usuarios/class.crud.php:259-270`; `departamentos/save.php:2` | Relation-based scope; never a write policy |
| 29 | `p_documentos` | M | Menu visibility only; pages use `p_setup` | `layouts/menu.php:212,618`; `leyesdocumentos/index.php:2` | `Documents.Read/Write`; menu derived |
| 30 | `p_editarcompe` | U | `char(11)`, no reference | DDL | Deny-only; do not map |

**Default behavior:** missing permission row → login denied; missing flag key → redirect; unset `$seccion` → **no check** (fail-open); menu hidden ≠ endpoint denied.

### 7.3 Does 22+8 match the implementation?

**Verified fact: no.** The constitution says 22 of 30 flags are "documented as enforced" (`constitution.md:65`). No 22-item list exists in the workspace or history; three different partitions fit the arithmetic. The actual code taxonomy is **21 route guards + 3 save-only guards + 1 scope + 1 menu-only + 4 unused** (30). The closest arithmetic "22" is 24 code-gated flags minus 2 generic save flags; that is an artifact, not evidence.

**Classification**

| Question | Answer |
|---|---|
| Verified legacy fact? | **No** — list missing, multiple partitions fit. |
| Approved architectural decision? | **No** — no D-07 decision record. |
| Normative rule needing supersession? | **Yes** — if a resource/action model is adopted, amend §3 via A-003; until then preserve all 30 values. |

**Recommendation (not approval).** Preserve every legitimate gate as a compatibility claim during migration, but make **resource/action policies** the canonical authorization. `p_departamentos` becomes a relation; menu visibility is derived; `p_setup` is split; generic save flags never grant category rights; unknown/legacy flags deny. This is Option B in the remediation report, with formal A-003.

---

## 8. Business capability migration matrix

A capability is **Faithfully migrated** only when behavior, persistence, authorization, and validation are implemented and tested. Infrastructure does not count.

| # | Capability | Legacy tables / fields | Legacy rules / calculations | Legacy permissions | Historical writes | New implementation | Status |
|---:|---|---|---|---|---|---|---|
| 1 | Authentication/login | `usuarios` (email, password, status, verificado), `permisos`, `empresas` | AES-encrypted compare in SQL; no status/trial/verification checks | None beyond a valid permission row | Session only; no login audit | None | **Not migrated** |
| 2 | Registration/trial | `usuarios.prueba/id_parent/id_empresa`, `permisos` | Now + 30 days; tenant omitted (0); all 29 flags granted | Public endpoint | Inserts user + permissions; no transaction | None | **Not migrated** |
| 3 | Company onboarding/profile | `empresas` (33 columns), `usuarios.id_empresa`, `matriz_resultados`, `matriz_jerarquizacion`, `tipo_sector_empresa`, `productos_servicios` | New company id; user moved; matrices created; no transaction; scale fields blank | Any logged-in user can onboard | Inserts/updates; no history | None | **Not migrated** |
| 4 | Users/permissions admin | `usuarios`, `permisos` (21 writable flags + scope) | Per-user grants; target session not refreshed; 8 flags never writable | `p_usuarios` | Updates `permisos`; no audit | None | **Not migrated** |
| 5 | Reference catalogs | `paises`, `tipo_empresa/sector/escala/frecuencia/categoria`, `sector_empresa`, `productos_servicios`, `glosario` | Global lookups; four catalogs shared with 83; no server-side 83 write check | `p_setup` for some writes; UI 83-only | Inserts/updates; no audit | None | **Not migrated** |
| 6 | Departments | `departamentos` (tenant, categoria, status) | Tenant filter on list; category; update/delete by bare id | `p_departamentos_adm/taller` (page), `p_departamentos` (save) | Inserts/updates/deletes; no history | None | **Not migrated** |
| 7 | Jobs (`cargos`) | `cargos` (tenant, department, categoria, puntaje, grado, formatodetallado) | CRUD; category/department; score/grade stored; validation mostly absent | `p_cargos_adm/taller`; generic `p_cargos` on save | Inserts/updates/deletes; no history | None | **Not migrated** |
| 8 | Job descriptions | `descripcion_cargos_admin` (109 cols), `descripcion_cargos_taller` (111) | Flat sections; category-specific forms; no structured model | `p_descripcion_adm/taller` (page), `p_descripcion` (save) | Inserts/updates; no history | None | **Not migrated** (semantics partly understood) |
| 9 | Detailed valuation | `valoracioncargosadmon/taller` (factors, puntaje, grado, acreditacion, actor), `cargos` | 14/12 unweighted integer sum; client-computed; two autocommit writes; no rounding | `p_valoracion_adm/taller`; `p_cargos` on save | Updates both copies; no history | Pure sum service + snapshot; no cargo/UI/auth | **Partially migrated (Domain only)** |
| 10 | Direct valuation | `cargos.puntaje/grado` | Direct score/grade; clamps 1–1000; blank below 230/290; no factor detail | `p_cargos` | Updates only `cargos`; leaves stale detail | Pure direct provenance + lookup; no save/UI | **Partially migrated (Domain only)** |
| 11 | Grade derivation | `tipo_escala_empresarial`, `empresas` scale codes, `cargos.grado` | Inclusive min/max; viewer-company scale; no ORDER BY; gaps/overlaps arbitrary | `p_cargos` | Grade copies written; no history | Pure lookup by supplied scale, explicit states | **Partially migrated (Domain only)** |
| 12 | Salary scales/re-grade | `empresas` scale codes, `tipo_escala_empresarial`, `cargos.grado` | In-place band edits; three autocommit updates; no category predicate; no copy update | `p_escalas` | Updates `cargos.grado` only; no history | None | **Not migrated** |
| 13 | Payroll matrix | `matriz_nomina` (salary, package, factor, currency, period), `cargos`, `departamentos` | Tenant/category filter; frequency/factor formula client/inferred; no persisted calculation | `p_nomina` | Inserts/updates; no history | None | **Legacy behavior not understood** |
| 14 | Salary hierarchy/bands | `matriz_jerarquizacion`, `cargos.grado/puntaje`, scale table | Grade grouping; lexicographic order; averages; no documented band algorithm | `p_jerarquizacion` | Inserts/updates; no history | None | **Not understood** |
| 15 | Results/percentiles | `matriz_resultados`, `cargos` | Grade labels; quartile/percentile buckets; formulas not evidenced | `p_resultados` | Inserts/updates; no history | None | **Not understood** |
| 16 | Benefits | `beneficios`, `periodos`, `nivel_organizativo`, `beneficios_nivel_organizativo`, old calc tables | Level/period catalog; totals unpersisted (42/42 zero) | `p_beneficios` | Inserts/updates; no history; old model archive | None | **Not understood** |
| 17 | Performance | `matriz_desempeno`, `evaluacion_desempeno`, `objetivo`, `tarea`, `competencias`, `evaluacion_competencias`, `matriz_nomina` | 200-point objective weights unclear; categories placeholders; 42/43 competency scores null | `p_nomina`/`p_setup` page gates; no action policy | Inserts/updates; no history | None | **Not understood** |
| 18 | Content/documents | `links_interes`, `glosario`, `documento`, `leyes`, `uploads/` | Tenant-scoped content; uploads with weak validation; documents menu-only | `p_links`, `p_glosario`, `p_documentos` (menu), `p_setup` (pages) | Inserts/updates; files on disk | None | **Not migrated** |
| 19 | Shared-catalog behavior (83) | `competencias`, `tipo_sector_empresa`, `productos_servicios`, `glosario` | `id_empresa=83 OR tenant` in six queries; read-only UI convention; no server check | `p_setup` for some writes; 83-only UI | No special persistence; no audit | None | **Not migrated** |

**Counts:** 0 faithfully migrated; **3 partial** (rows 9–11); **11 not migrated** (1–8, 12, 18, 19); **5 not understood** (13–17). Existing infrastructure — routing, health, logging, EF baseline, CI — is **not** counted as business migration.

---

## 9. Defects vs intentional behavior

### 9.1 Confirmed defects

| ID | Defect | Evidence | Business impact | Migration impact | Treatment |
|---|---|---|---|---|---|
| F-01 | Client-authoritative score; server stores hidden `puntaje` | `valoracion-adm.js:410-436`; `class.crud.php:253-347` | Tampering/inconsistent scores; 189/192 + 39/39 mismatches are zero-factor rows with non-zero score | New server recalculation changes stored values for those rows | Recompute server-side; preserve legacy score as audit; owner accepts changed outputs |
| F-02 | Direct save leaves stale valuation copy and `formatodetallado` | `class.crud.php:349-374,465-491` | Reports/screens read inconsistent copies | New provenance must distinguish direct/stale | Transactional save; clear/version flag; never fabricate factors |
| F-03 | Re-grade updates only `cargos.grado`; no transaction/history | `escalas/class.crud.php:206-256` | Historical grades unrecoverable; copies diverge | New history/scale fingerprint required | Transactional re-grade + append-only history |
| F-04 | Re-grade join can mix categories | `escalas/class.crud.php:224-250` (no `categoria` predicate in join) | Wrong grade for shared `tipo_empresa` codes | New derivation must enforce category | Add predicate; test codes 1–7 |
| F-05 | Grade lookup uses viewer company scale | `cargos/class.crud.php:1300-1336` | Cross-company viewers see wrong grade | New lookup must use cargo company | Use cargo tenant; test 83/admin |
| F-06 | Grade lookup arbitrary on overlap; no gap handling | same; 3 gaps/3 overlaps | Non-deterministic grade | D-03 explicit states change output | Surface `AmbiguousGrade`/`ScaleGap`; block scale publish |
| F-07 | IDOR: update/delete by bare `id` on departments, cargos, users, shared catalogs | `departamentos/class.crud.php:110-160`; `usuarios/class.crud.php:212-248`; `cargos/class.crud.php:198,245` | Cross-tenant mutation | New policy/object checks required | Tenant/object authorization; tests |
| F-08 | Fail-open when `$seccion` unset (`/cargos/`, `/departamentos/`) | `layouts/session.php:9-18`; `cargos/index.php:1-24` | Unauthorized page access | New routes must default-deny | Deny by default; no section → no access |
| F-09 | Generic save flags bypass category flags | `cargos/save.php:2`; `savedescripcion*.php:4` | Admin user can write workshop data | New category policies may block legacy-valid writes | Require category policy; owner accepts compatibility change |
| F-10 | `p_departamentos` scope acts as department write gate | `departamentos/save.php:2`; 21 rows literal `'1'` | Scope-holder can create/delete departments | New relation must not authorize | Relation-only scope; policy for write |
| F-11 | Registration grants all 29 flags, incl. `p_setup`; trial not enforced server-side | `registration/class.crud.php:81-96`; client-only alert | Trial users keep admin-like rights; expired access | New least-privilege registration changes onboarding | Owner approves trial/default-role policy |
| F-12 | Login ignores `status`, `verificado`, `prueba` | `login/class.crud.php:52-64`; `login/index.php:37-43` | Inactive/unverified/expired users can log in | New enforcement changes access | Deny on every request; owner accepts |
| F-13 | Reversible password encryption with hard-coded key/IV; session stores ciphertext | `login/class.crud.php:4-6` | Credential exposure | New bridge must not preserve | Isolate/verify/rehash; forced reset; sunset |
| F-14 | No CSRF; PDO errors echoed; no session regeneration | login/save flows | CSRF/error leakage | New security baseline | Standard ASP.NET protections |
| F-15 | Menu-only `p_documentos` vs pages `p_setup` | `layouts/menu.php:212,618`; `leyesdocumentos/index.php:2` | 10 rows see menu but cannot use feature | Policy mapping ambiguity | Map documents explicitly; regenerate menu |
| F-16 | Permissions session-stale after edit | `usuarios/class.crud.php:408-445` (target not refreshed) | Revocation delayed until next login | New policy claims may refresh per request | Re-evaluate on next request; security stamp |
| F-17 | Payroll report grade aggregates hard-code roman tokens/category 1 | `matriz-nomina/class.crud.php:496-712` | Workshop grade totals may be omitted | Faithful report parity uncertain | Category/scale-driven aggregates; golden masters |

### 9.2 Potential defects / unclear

| ID | Behavior | Classification | Evidence | Why unclear |
|---|---|---|---|---|
| P-01 | Grade below 230/290 forced blank in direct form | **Intentional rule, unclear edge** | `valoracion-adm.js:849-866`; label text `valoracion-adm.php:149` | The form documents "grado CERO"; server accepts other values; is blank vs `'0'` the expected contract? |
| P-02 | `acreditacion` set only when a `999` radio is checked; admin form lacks that radio | **Potential defect / unclear** | `class.crud.php:275-281`; `valoracion-taller.php:388` | Whether admin accreditation is intentionally unavailable or the form is incomplete |
| P-03 | Performance table has no tenant column; references 83/88/93/101 payroll | **Potential defect / intentional global design** | `matriz_desempeno` schema; 24+1 refs to 83 | Query scopes through payroll, but one query can span tenants; ownership unclear |
| P-04 | Tenant 1 payroll rows reference tenant-0 cargos/departments | **Confirmed data defect (orphan tenant)** | 3 rows; no company/users | Intended historical data or import artifact |
| P-05 | Shared catalogs have no server-side `83` check; UI hides edit only | **Confirmed defect** (security) | `sectores/save.php:2-3`; `class.crud.php:75`; `frecuencias` | Any permitted tenant can POST shared rows |
| P-06 | `p_editarcompe char(11)` with 28 blanks and no reference | **Unclear artifact** | DDL; 0 PHP refs | Whether a legacy feature was abandoned |
| P-07 | 83 operational data is 50/50 catalog/operational | **Unclear ownership** | §6 | Production, demo, or vendor data |
| P-08 | 0 links/payroll belong to 56 unassigned users | **Unclear ownership** | 258 links, 152 payroll on 0 | Whether these are real historical data or onboarding residue |
| P-09 | Scale gaps/overlaps (3/3) | **Data defect** | Plan §2.6; derives no grade/arbitrary | Whether owner wants repair, quarantine, or preserve |
| P-10 | Payroll `factor`/frequency semantics | **Legacy behavior not understood** | 90/315 factor mismatches; client-side only | Formula/rounding not evidenced |

**Intentional rules to preserve:** 14/12 factor sets; unweighted integer sum; max 1000; `acreditacion` excluded; category no fallback; inclusive scale bounds; 83 shared catalogs read-only; department scope intersects tenant; 30-day trial concept; `ca=1/2` distinction.

**Correction policy.** Do not silently reproduce or silently correct. F-01…F-17 are security/data-integrity defects: the new implementation should not reproduce them; each behavior change needs an owner-accepted compatibility note and a test. P-01/P-02/P-05/P-09 need owner decisions before implementation.

---

## 10. Compatibility risks

| Risk | Why it matters | Mitigation |
|---|---|---|
| Score changes for 189 + 39 rows | Server recalculation replaces client totals | Preserve legacy score as audit; report “legacy vs canonical” delta; owner accepts |
| Grade changes | Cargo-company scale, explicit gaps/overlaps, and canonical score change displayed grades | Golden-master cases for 230/290 boundaries, gaps 679/524–526, overlap scale 15; owner signs expected outputs |
| Grade copy divergence | Reports read `cargos.grado`; screens may read valuation copy | Canonical grade + legacy copies; report provenance; never mix silently |
| Direct save semantics | Legacy direct save leaves stale detail | New transactional write; show “not detailed”; preserve direct provenance |
| Re-grade history | Legacy loses prior grades | Append-only history; as-of view; no in-place overwrite |
| Tenant 83 visibility | Shared catalogs vs operational data | Registry-scoped sharing; 83 operational rows not customer-visible |
| Tenant 0/1 data | Reports/retention | Quarantine/explicit unassigned bucket; owner disposition |
| Permission model | Resource/action may block legacy-valid category writes | Compatibility claims during cutover; owner accepts tightened security |
| Trial/password behavior | Security fixes change access | Server-side expiry, verification, forced reset; owner approves |
| Payroll/benefit/performance formulas | Not understood | Do not implement until golden-master capture; keep legacy fallback |
| Report shapes | Hard-coded grade tokens; workshop numeric grades | Scale/category-driven reports; golden masters |
| URL modernization | 100 legacy routes | Existing compatibility catalogue; preserve redirects |

---

## 11. Genuine owner decisions

Only items that cannot be resolved by source/data are escalated. For each: question, evidence already investigated, why insufficient, alternatives, consequences, recommendation.

### OD-1 — Tenant 83 operational data ownership

- **Question:** Are the 230 operational rows production, demo/test, or historical vendor data, and should they be preserved read-only under 83, re-tenanted, or quarantined?
- **Evidence:** complete 83 company profile; 56 cargos, 48 payroll, 30 departments, 10 documents, 49 links; all referenced by valuations/payroll; 5 users; no owner statement.
- **Why insufficient:** the dump cannot distinguish production from demo; 83 is also the catalog owner.
- **Alternatives:** (A) preserve under 83 read-only; (B) re-tenant to a confirmed company; (C) quarantine/export-only.
- **Consequences:** A retains PII and parity; B corrects ownership but requires reference rewriting; C loses live parity for S3/S5 historical reports.
- **Recommendation:** A until ownership is proven; B only with owner evidence; never expose to customers.

### OD-2 — Tenant 0 and tenant 1 disposition

- **Question:** Should 0 (784 rows, 56 users) and 1 (3 payroll rows) be imported as an explicit `Unassigned`/quarantine bucket, or archived?
- **Evidence:** no `empresas` row for 0/1; login routes 0 to onboarding; 0 has 258 links and 152 payroll; 1 payroll references 0 cargos.
- **Why insufficient:** whether these are real historical users/data or onboarding residue is a business fact.
- **Alternatives:** (A) read-only `Unassigned` import; (B) quarantine/archive; (C) migrate 0 users to customers (not recommended without identity proof).
- **Consequences:** A preserves history but retains PII; B safest isolation; C risks mis-ownership.
- **Recommendation:** A for payroll/links history, B for users/documents unless proven; quarantine tenant 1.

### OD-3 — Access for the five tenant-83 users

- **Question:** Which of users 61/161/162/183/202 may retain access, in what role, and should the four pending/partial accounts be disabled?
- **Evidence:** user 61 has 29/29 flags, verified, authored 7 valuations; 161/162/183/202 have 0/3/20/5 flags and `pendiente`; login ignores verification.
- **Why insufficient:** account ownership/employment status is a business/HR fact; revocation is an owner authority.
- **Alternatives:** (A) platform role for 61, restrict others; (B) disable all 83 users, data read-only; (C) preserve legacy grants.
- **Consequences:** A retains catalog administration; B removes historical operator identity; C preserves weak security.
- **Recommendation:** A; no 29-flag carry-over; never customer login.

### OD-4 — Acceptance of defect corrections that change outputs

- **Question:** Does the owner accept the behavior changes required to fix F-01…F-17 (server score, cargo-company grade, explicit gaps/ambiguities, transactional re-grade, category checks, default-deny, trial enforcement)?
- **Evidence:** quantified disagreements (142/298 (156 mismatches), 41/72 (31 mismatches), 131/323 (192 mismatches), 45/84 (39 mismatches)); security gaps.
- **Why insufficient:** these are deliberate changes to existing behavior; only the owner can accept parity loss/security trade-offs.
- **Alternatives:** (A) fix all confirmed defects, document deltas; (B) preserve selected legacy quirks for compatibility; (C) hybrid with feature flags.
- **Consequences:** A is correct but changes some reports; B preserves parity but keeps defects; C adds complexity.
- **Recommendation:** A, with golden-master deltas and explicit compatibility notes; never silently.

### OD-5 — 22+8 versus resource/action supersession

- **Question:** Preserve the 22+8 partition (Option A) or formally supersede it with resource/action policies (Option B, A-003)?
- **Evidence:** no 22-item list; actual 21/3/1/1/4 taxonomy; page-level/save-only/scope/menu semantics.
- **Why insufficient:** the 22 list is not in the workspace; choosing membership is a governance/business decision.
- **Alternatives:** A (traceable 22/8) or B (resource/action + legacy claims).
- **Consequences:** A preserves coarse behavior and super-flags; B improves least privilege but changes some grants.
- **Recommendation:** B with A-003 and a signed 30-row catalog; preserve all 30 legacy values.

### OD-6 — Trial/registration and password bridge policy

- **Question:** Confirm 30-day trial, default grants, verification, tenant creation, and the legacy-password bridge/sunset.
- **Evidence:** registration grants 29 flags, no server expiry/verification; 44 reversible, 38 bcrypt, 9 other password formats; login ignores status.
- **Why insufficient:** trial terms and account migration/forced-reset policy are business decisions.
- **Alternatives:** (A) least-privilege trial, server expiry, verification, forced reset; (B) preserve 30 days/all flags; (C) no trial.
- **Consequences:** A changes onboarding but is secure; B preserves behavior; C changes commercial flow.
- **Recommendation:** A; sunset the reversible bridge.

### OD-7 — Grade history and legacy-copy retention

- **Question:** What history/retention is required for grades and legacy copies, and may legacy grades be displayed?
- **Evidence:** no history; bands mutate in place; 142/298 (156 mismatches) + 41/72 (31 mismatches) copy disagreements; reports read `cargos.grado`.
- **Why insufficient:** retention and historical-report expectations are business requirements.
- **Alternatives:** (A) append-only history + legacy copies audit-only; (B) current grade only; (C) full event history.
- **Consequences:** A supports reproducibility; B is simpler but loses history; C is complex.
- **Recommendation:** A; do not present legacy copies as current truth.

### OD-8 — Shared-catalog mutation authority and 83 role model

- **Question:** Who may create/update/delete the four shared catalogs, and what platform role replaces 83's user flags?
- **Evidence:** shared reads in six queries; shared writes gated only by `p_setup` and a UI 83 check; 83 has 5 users.
- **Why insufficient:** platform-administration ownership is a business decision.
- **Alternatives:** (A) one platform role; (B) per-catalog maintainers; (C) customer-maintained shared rows.
- **Consequences:** A is auditable; B is flexible; C risks global corruption.
- **Recommendation:** A; no customer writes to shared rows.

**Not escalated (evidence sufficient):** scale gaps/overlaps, direct thresholds, `acreditacion` exclusion, category no-fallback, report token shape, tenant query scoping, IDOR/default-deny fixes — these are defects/rules, not business choices.

---

## 12. Recommended next implementation sequence

1. **Freeze the fidelity baseline.** Record this report, the D-02 metrics, and the 30-flag catalog. No code until OD-4/OD-5/OD-7 are answered.
2. **Valuation vertical (D-02) first.** Add cargo/tenant/scale linkage to the canonical snapshot; implement server-side score validation, direct/incomplete provenance, canonical grade with cargo-company scale, and append-only grade history; transactional detailed/direct saves and scale-publish re-grade. Tests: 14/12 sums, 0/1000, negatives/decimals, 230/290 boundaries, gaps 679/524–526, overlap scale 15, direct/incomplete, re-grade history, category predicate. Golden masters from synthetic fixtures only.
3. **Tenancy (D-06) before S1 business screens.** Explicit `TenantKind` (Customer/SharedCatalog/Unassigned), catalog registry for the four shared tables, tenant-scoped constraints, 83 operational read-only, 0/1 quarantine. Tests: 83/0/1, cross-tenant read/write/export, tenant-1 payroll quarantine, performance-through-payroll scope.
4. **Authorization (D-07) with default deny.** Implement the policy catalog and legacy claims; fix fail-open, IDOR, category bypass, scope-as-write, session staleness; derive menus; server-side trial/status. Tests: complete 30-flag matrix, cross-tenant/cross-department, category mismatch, expired trial, missing permission, unknown flag.
5. **S1 company/auth/catalogs**, then **S2 departments/scales/jobs/valuation**; do not start S3–S5 until payroll/benefit/performance golden masters exist.
6. **Capture golden masters before S3–S5.** Payroll frequency/factor, bands/percentiles, benefits, performance categories are not understood; implement only after structured legacy inputs/intermediate/outputs are captured.
7. **Keep the legacy app as fallback** until each slice is accepted; no production data, no cutover, no ETL without owner gates.
8. **Re-run the full suite** (build, PostgreSQL tests, format, scanners, dispositions, evidence check, D-02 metrics) after each merge; no task is complete merely because it compiles.

**Fidelity criterion for sign-off:** for every capability, a documented legacy input → intermediate → output comparison, a security/authorization matrix, and an owner-signed compatibility note for every intentional divergence.

---

## 13. Verification and limitations

**Executed in this cycle**

- Read-only inspection of legacy PHP and the dump; no legacy execution.
- `python3 scripts/audit_d02_metrics.py` — PASS, reproduced 142/298 (156 mismatches), 41/72 (31 mismatches), 131/323 (192 mismatches), 45/84 (39 mismatches), 277/73 all-zero, 189/39 non-zero-score.
- Reference/cross-tenant counts computed with the shared parser (aggregate only).
- New implementation inventory (`src/`, migrations, tests) inspected.
- Markdown link check on this report — PASS (0 broken links).
- `~/.dotnet/dotnet build BPlaboral.slnx -warnaserror` — PASS (0 warnings, 0 errors).
- Ephemeral PostgreSQL 18.6 + `BPLABORAL_REQUIRE_POSTGRES=1 ~/.dotnet/dotnet test BPlaboral.slnx --filter "Category!=Accessibility" --no-build` — PASS (130 passed, 0 failed, 0 skipped: Unit 32, TestHarness 24, Integration 25, Web 49).
- `python3 scripts/scan_secrets.py` and `scan_pii.py` — PASS (169 paths each); `python3 scripts/test_scanners.py` — PASS (6); `python3 scripts/test_reconcile_evidence.py` — PASS (7); `check_table_dispositions.py` — PASS; `reconcile_legacy_evidence.py --check` — PASS.
- Not executed: Playwright/axe, Aspire AppHost runtime, Release build, production deployment/migration/backup, ETL, fresh production dump.

**Limitations**

- Snapshot dated 2024-04-26; counts provisional; no fresh production dump.
- Static PHP reading; runtime coercions/warnings not observed.
- No owner interview; business ownership of 83/0/1 is unresolved.
- No golden-master captures; parity claims are structural.
- Payroll/benefit/performance formulas intentionally not inferred.

---

## 14. Follow-up verification (2026-12-08)

Read-only/diagnostic checks requested after the fidelity audit. No business code, data, branch, decision, or gate was changed.

### 14.1 Repository and baseline hygiene

**Verified facts**

- `git status --short --branch` → branch `chore/audit-2026-12-07-remediation`; `HEAD` = `de1effd`.
- `git diff --stat` → **empty** (no tracked file modified).
- Untracked paths: this report, plus `.github/copilot-instructions.md` and `.github/prompts/` — the latter two are **pre-existing governance files from earlier cycles**, not created or modified by this audit. The literal premise “only the report is untracked” is therefore **false**, but no other tracked/untracked change was introduced.
- The report remains uncommitted/untracked; no push, merge, rebase, or history change.

**Normalized notation.** All match/mismatch summaries now use **matches/total (mismatches)**:

| Metric | Administrative | Workshop |
|---|---|---|
| Grade copies agree | **142/298 (156 mismatches)** | **41/72 (31 mismatches)** |
| Score matches | **131/323 (192 mismatches)** | **45/84 (39 mismatches)** |
| All-zero factor rows | 277 (189 with non-zero stored score) | 73 (39 with non-zero stored score) |

The D-07 30-flag table now defines **U** as **unenforced at runtime (no route/action gate)**, not “unused”.

### 14.2 Dangling vs null/zero references (D-06)

**Verified facts.** `unresolved` = value does not resolve to a target row; it is split into null/empty, zero sentinel, and non-zero missing. Zero is not a dangling ID (there is no target row 0); it is a sentinel for “none/unassigned”.

| Edge | Source rows | Resolved | Unresolved | Null/empty | Zero | Non-zero missing |
|---|---:|---:|---:|---:|---:|---:|
| `cargos.id_departamento → departamentos` | 409 | 383 | 26 | 0 | 11 | **15** |
| `matriz_nomina.id_cargo → cargos` | 315 | 313 | 2 | 0 | 0 | **2** |
| `matriz_nomina.id_departamento → departamentos` | 315 | 299 | 16 | 0 | 0 | **16** |
| `usuarios.idcargo → cargos` | 91 | 10 | 81 | 0 | **81** | 0 |
| `matriz_desempeno.id_matriz_nomina → matriz_nomina` | 43 | 42 | 1 | 0 | 0 | **1** |

**Inferences**

- The 81 user references are all `idcargo=0`: users without a job, not dangling jobs.
- The 11 cargo department zeros are “no department”; the 15 non-zero misses are true dangling references.
- The 2 payroll cargo misses and 16 payroll department misses are true dangling references, not sentinels.
- The single performance miss is a non-zero payroll ID with no row; it must be quarantined with the 42 resolved performance rows.

### 14.3 Zero-factor / non-zero-score origin (D-02)

**Verified facts.** For the 189 administrative and 39 workshop valuation rows with all factors 0 and a non-zero stored score:

| Attribute | Administrative (189) | Workshop (39) |
|---|---|---|
| `id_realizado_por = 0` | **189** | **39** |
| `formatodetallado = 0` | 186 | 35 |
| `formatodetallado = 1` | 1 | 0 |
| `formatodetallado` missing (cargo absent) | 2 | 4 |
| Cargo score == valuation score | 176 | 33 |
| Cargo score != valuation score | 13 | 6 |
| Cargo grade non-empty token | 181 | 35 |
| Valuation grade `'0'` | 107 | 15 |
| Year `2023` | 189 | 39 |
| Stored score range | 1–1000 | 100–1000 |

For comparison, **all** valuation rows with non-zero factors have a non-zero actor (admin 46/46, workshop 11/11), spread across 2023–2024. The 88 admin and 34 workshop all-zero/zero-score rows are also all actor 0.

**Code/data paths that can produce the pattern**

1. **Observed rows predate the current UI code.** `editar_valoracion_*` sets `id_realizado_por = $_SESSION['user_session']` and `formatodetallado = 1` (`cargos/class.crud.php:257-347`, `:380-463`). The current `usuarios` IDs start at 61, so a current session cannot write actor 0. The observed actor-0, 2023, mostly `formatodetallado=0` rows therefore cannot have been produced by the current detailed-save code; they are consistent with an import/seed/older code version (the exact historical producer is not in the current workspace: **evidence gap**).
2. **Current detailed save still accepts the bad combination.** It binds `$_POST['puntaje']`, `$_POST['grado']` and each factor independently, with no recomputation or validation (`cargos/class.crud.php:253-347`). A crafted or stale POST can store zero factors with a non-zero `puntaje` and a session actor.
3. **The form can submit a stale hidden total.** The hidden `puntaje` is preloaded from the cargo score (`cargos/valoracion-adm.php:2381-2382`); factor inputs are preloaded from the valuation. JavaScript recalculates only when a factor changes (`valoracion-adm.js:410-436`). Submitting an untouched form with zero factors and an old non-zero hidden score reproduces the pattern.
4. **Direct save does not write the valuation.** `editar_valoracion_adm_direct` updates only `cargos` (`:349-374`, `:465-491`). It cannot create a valuation row by itself, but it explains the 13 administrative and 6 workshop rows where the cargo score differs from the valuation score.
5. **Grade follows the stored value.** The client grade lookup/fields use the posted `grado` and score (`valoracion-adm.php:2381-2382`; `buscar_grado.php`), so a non-zero grade can accompany zero factors.

**Recommendation.** Treat the 189/39 as legacy/import evidence, preserve them as historical records, and enforce server recomputation for all new writes. A golden-master fixture must include: zero factors + non-zero score, zero factors + zero score, stale hidden score, direct-after-detailed, and actor 0 vs actor set.

### 14.4 Discovery brief for the five “not sufficiently understood” capabilities

The review found concrete formula evidence for several of them; statuses remain “not sufficiently understood **for parity**” until owner decisions and golden-master fixtures exist.

| Capability | PHP files / lines | JS files | SQL tables / fields | Rule evidence | Open formula/rule questions for fixtures |
|---|---|---|---|---|---|
| **(a) `matriz-nomina`** | `matriz-nomina/index.php` (list/display `:552-753`); `class.crud.php` (insert `:242-290`, list `:24-72`); `save.php`; `data.php`; `datos_grafica.php`; `importar.php` | `assets/js/nomina.js` (form/modal `:363-388`, `calcularfactor` `:1331-1372`, `validarsueldobase` `:1546-1610`); `grafica.js` | `matriz_nomina` (`sueldo_base`, `sueldomensual`, `paqueteanual`, `factor`, `id_tipodivisa`, `montodivisa`, `periodo`), `cargos`, `departamentos`, `tipo_frecuencia_salarial` | factor = `paqueteanual / sueldomensual`, `toFixed(2)`, comma decimal; client validation `base ≤ mensual ≤ anual`; server strips dots and stores posted values | Frequency code semantics; currency conversion formula; rounding/truncation; zero/blank handling; package composition; monthly vs annual; period selection; whether factor is stored or recomputed |
| **(b) `matriz-jerarquizacion`** | `index.php:50-71` (inputs), `:691-746` and `:1058-1113` (min/med/max loops); `class.crud.php`; `save.php`; `matriz.php`; `data.php`; `datos_indicadores.php` | `assets/js/jerarquizacion.js` (modal/graph only); inline `showGraph` | `matriz_jerarquizacion` (`sueldomin`, `porcentaje_grados`, `porcentaje_pasos`, `sueldomin_anual`, variants 2, `asignacion`, `por_defecto`), `tipo_escala_empresarial`, `matriz_nomina` | min = M; med = M×(1+p); max = med×(1+p); next grade min = prev×(1+g); `round(...,2)`; default 50%/90% when `por_defecto=1` | Number of grades/steps; mid/max meaning; annual conversion; default rule scope; rounding; scale empty/gap; assignment 2/3; category 2 |
| **(c) `matriz-resultados`** | `index.php:742-930` (inline totals/differences); `class.crud.php:2486-2560` (`dataview_percentiles`); `percentiles.php:304-320`; `indicadores.php:182-...`; `data.php`; `datos_grafica.php` | `assets/js/resultados.js`; `grafica.js` (calculation is inline in `index.php`) | `matriz_resultados` (`presupuesto_mensual/anual`, `ventas_mensual/anual`), `matriz_nomina`, `cargos`, `departamentos` | “percentile” is a **quartile bucket of max `paqueteanual`**: 75–100%, 50–75%, 25–50%, <25%; chart = `paquete*100/max`; differences = budget − total | True result definition; budget vs sales; boundary inclusion; rounding/format; max=0; annual vs monthly; category/department scope; which rows excluded |
| **(d) `beneficios` / `calculos_beneficios`** | `beneficios/index.php`; `class.crud.php`; `save.php`; `matriz-beneficios/index.php:543-572,646-679`; `matriz-beneficios/class.crud.php:77-106` | `beneficios/assets/js/beneficios.js` (delete/info only); matrix has no calculation JS | `beneficios`, `periodos`, `nivel_organizativo`, `beneficios_nivel_organizativo`, `calculos_beneficios` (`monto`, `cantidad_trabajadores`, `frecuencia`, `presupuesto`; `total`/`diferencia` not persisted) | total = `monto * cantidad_trabajadores * frecuencia`; diferencia = `presupuesto - total`; fixed/occasional totals; `calculos_beneficios.total/diferencia` are 0 in all 42 rows | Frequency values/meaning; monthly vs annual; rounding; per-level/period assignment; fixed vs occasional; why totals are not persisted; budget source; tenant 83/0 |
| **(e) Performance** | `evaluacion_desempeno/evaluacion.php:147-233` (200-point objective weights); `competencias.php:152-220` (200-point competency weights); `tareas.php:542-601` (task scoring); `class.crud.php:227` (objective sum), `:320-332` (finalize); `matriz-desempeno/index.php:742-907`; `save.php`; `data.php`; `importar.php` | scoring is inline in `evaluacion.php`, `competencias.php`, `tareas.php`; `main.js` (info helper); `nomina.js` is a shared payroll modal, not scoring; `matriz-desempeno` inline | `matriz_desempeno` (`puntaje_objetivo`, `puntaje_competencias`, categories, aumentos, new salary), `evaluacion_desempeno`, `objetivo` (`peso`, `puntaje`, `categoria`), `tarea` (`logrado`, `calidad` 1–5, result, 3 revisions), `evaluacion_competencias` (`rango`, `peso`), `competencias`, `matriz_nomina` | objective weight total 200; task weight = objective weight / task count; task result = `round(weight * calidad, 2)`; SQL `SUM((o.peso / task_count) * t.calidad)`; competency weights total 200 | Competency `rango`/score formula; final weighting objective vs competency; category bands; salary-increase formula and rounding; revision handling; null/missing; why 42/43 competency scores are null; tenant scope |

**What this narrows.** Benefits total/difference, hierarchy min/med/max, the quartile nature of “percentiles”, and the task-score formula are now evidenced. Still unresolved for parity: payroll frequency/currency semantics, result indicators, competency scoring, final category bands, and salary-increase approval formula.

### 14.5 Verification in this follow-up

| Check | Result |
|---|---|
| `git status` / `git diff --stat` | No tracked changes; report plus two pre-existing untracked governance files |
| Dangling/null breakdown | Computed from the dump; table in §14.2 |
| Zero-factor origin analysis | Computed from the dump; table and code paths in §14.3 |
| Discovery file list | Static inspection of the PHP/JS tree; table in §14.4 |
| Markdown links | PASS (0 broken) |
| `scan_secrets.py` / `scan_pii.py` | PASS |
| Build / 130 backend tests | PASS (executed this cycle; see §13) |

**Not executed:** axe/Playwright, Aspire AppHost runtime, Release build, production operations, ETL. No legacy execution.

*This report does not approve D-02, D-06 or D-07, does not authorize code or data changes, and does not claim migration completeness. It establishes the legacy baseline against which the new application must be proven.*
