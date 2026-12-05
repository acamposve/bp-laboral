# BPlaboral — Modernization Plan

| | |
|---|---|
| **Status** | Draft for review |
| **Version** | 0.2 |
| **Date** | 2026-12-01 |
| **Source system** | `Legacy/app` (procedural PHP 7.2, MySQL/MariaDB 10.11), live at `https://bplaboral.free.nf` |
| **Target** | Laravel 12 + PostgreSQL 16, PHP 8.3 |
| **Strategy** | Incremental strangler migration — no big-bang rewrite |
| **Effort** | ≈155 dev-days (140–185 with design and contingency) · ~7.5 months full-time solo · 14–16 months at 50% |
| **Phase 0 status** | 13 done · 13 partial · 20 blocked (verified 2026-12-05) — see [`docs/phase0/README.md`](phase0/README.md) |
---

## 0. TL;DR

Migrate to **Laravel 12 + PostgreSQL 16** module by module behind the existing URLs. The legacy app has a **thin data layer (179 real SQL statements)** and a **very thick presentation layer (~57.7k PHP lines + 12.4k JS lines, mostly inline HTML/forms)**. A C# rewrite would re-platform the expensive part (UI) at extra cost for no benefit; Laravel lets us translate markup and keep DataTables/Chart.js while gaining PostgreSQL as an independent, low-risk upgrade.

The migration also includes a **complete UI modernization**: a responsive design system, redesigned navigation, accessible forms and tables, clear empty/loading/error states, and revised matrix dashboards. It does not reproduce the legacy visual design. UI progress proceeds in the same module-by-module releases, while preserving each module's workflow and calculation behavior.

Three findings drive the sequencing:

1. **The SQL dump is stale and incomplete** — generated 2024‑04‑26, and two tables referenced in code (`token`, `log_operaciones`) are absent from it. Phase 0 established that both are dead code paths (no callers; a malformed INSERT), so the remaining risk is the *data and schema of the 36 kept tables* — still gated on a fresh production dump (`docs/db/missing-tables.md`).
2. **The analytics (matrices) are the real product** and are undocumented and untested, with 400 zero-dates in the dump. Phase 0 classified the schema as **36 keep / 11 needs-owner / 27 dead** (`docs/db/table-map.md`). They need golden-master capture, not a rewrite-from-scratch.
3. **~10 of 30 modules are the same DataTables CRUD.** Building one solid scaffold makes a third of the app nearly free, which is what makes incremental cutover viable for one developer.

---

## 1. Current state

### 1.1 Inventory

| Dimension | Value |
|---|---|
| Module directories | 30 (`Legacy/app/*`) |
| PHP files / lines | 131 files / 57,696 lines (avg 440 lines/file) |
| JS lines (module-owned) | 12,435 (plus AdminLTE/DataTables from CDN) |
| Real SQL statements | 179 |
| `new crud()` call sites | 86 — one `crud` class *per module folder*, all named `crud` |
| Database tables | 74 in dump (41 used, 33 dead, 2 missing) |
| Data volume | Small — 124 `INSERT` statements total |
| Password scheme | `base64(openssl_encrypt(pwd, AES-256-CBC))` with hardcoded key |
| Tests | None |
| Migrations | None — schema lives only in the dump |
| Production PHP | 7.2.34 (per dump header; EOL since 2020) — the real constraint is the host, not the code |

### 1.2 Biggest modules (PHP + JS lines)

| Module | Lines | Nature |
|---|---:|---|
| `cargos` | 16,917 | CRUD + 2 description forms + 2 point-valuation forms |
| `matriz-resultados` | 8,329 | matrix, percentiles, indicators |
| `evaluacion_desempeno` | 7,783 | per-worker evaluation, competencies, tasks |
| `matriz-jerarquizacion` | 6,237 | salary bands |
| `matriz-nomina` | 5,449 | payroll input, import, regression chart |
| `matriz-desempeno` | 4,111 | performance matrix |
| `usuarios` | 2,603 | users + permission editor |
| `matriz-beneficios` | 1,902 | benefits vs budget |
| `insert-empresa` / `empresa` | 3,340 | onboarding wizard, company profile |
| 10 catalog modules | ~5,700 | homogeneous DataTables CRUD |

### 1.3 Defects that shape the plan

| # | Finding | Impact |
|---|---|---|
| D1 | Dump is from 2024‑04‑26; `token` + `log_operaciones` referenced but absent; 33 tables referenced by nothing | **Phase 0 narrowed this:** `token` has 0 callers and `log_operaciones`' INSERT is malformed (4 cols / 6 values) — see `docs/db/missing-tables.md`. Remaining risk is data/schema of kept tables |
| D2 | 400 `'0000-00-00'` date literals | Invalid in PostgreSQL; ETL must map to `NULL` |
| D3 | 4 `MyISAM` tables, mixed `latin1`/`utf8mb3`/`utf8mb4` | Silent mojibake risk during conversion |
| D4 | 52 `ON UPDATE CURRENT_TIMESTAMP` columns | No native PG equivalent — move to Eloquent, not triggers |
| D5 | `.git` (6.4 MB) sits inside the application root, one level under the served path; `Legacy/app (2).zip` (40 MB) sits beside it | If the doc root is `app/`, `/.git` is world-downloadable — full source + config disclosure |
| D6 | DB credentials committed in `layouts/dbconexion_pdo.php` | Rotate before, during, after migration |
| D7 | Zero CSRF, zero validation, `move_uploaded_file()` with client filename | Pre-auth and stored-XSS attack surface |
| D8 | 30 `p_*` flag columns in `permisos` (22 actually enforced by menu/guards), read via `INFORMATION_SCHEMA` introspection at login | Fragile; must be ported explicitly, never regenerated dynamically |
| D9 | `layouts/menu2.php`, `layouts/class.menu.php`, `login/assets/css/class.crud.php`, `destroy_session.php` are dead | Do not port |
| D10 | **Phase 0 corrected this:** no `$_GET`/`$_POST` is interpolated directly into SQL (0 hits); the real issue is 1 exploitable column-name injection (`evaluacion_desempeno`), 9 session-composed tenant scopes, and 0/27 save endpoints with CSRF — see `docs/phase0/sql-injection-audit.md` | Cleanup is **not** a phase-sized effort; 1 targeted fix in Phase 5 |

---

## 2. Decision record

| Criterion (weight) | Laravel + PostgreSQL | C# + PostgreSQL |
|---|---|---|
| Skills fit, solo dev (35%) | Reuses PHP/SQL/HTML knowledge | 4 new technologies at once |
| Time to parity (25%) | ~134 d | ~150–200 d (Razor) / 220 d+ (Blazor/SPA) |
| UI/runtime reuse (20%) | Blade keeps markup; DataTables/Chart.js kept | Re-author pages in Razor, or re-platform |
| Data layer cost (10%) | 179 statements → Eloquent/query builder | 179 statements → EF Core |
| Ecosystem for this domain (5%) | Excel/PDF export, Filament CRUD, Pest | Mature but heavier scaffolding |
| Ops/hosting (5%) | Cheap Linux stack, many hosts | Requires .NET hosting; extra ops |

**Decision: Laravel + PostgreSQL.** Revisit only if "no PHP in production" becomes a hard, funded requirement. PostgreSQL migration is *not* a reason to choose C# — it is orthogonal and happens either way.

---

## 3. Goals & success criteria

| # | Goal | Measurable success criterion |
|---|---|---|
| G1 | No regression in HR/compensation math | Every matrix output matches legacy byte-for-byte on 20+ golden fixtures |
| G2 | Every user keeps their access | Permission matrix and tenant scoping verified by test suite (zero cross-tenant leakage) |
| G3 | Zero-downtime cutover | Each module switches behind the same URL; legacy remains fallback for 4 weeks |
| G4 | Security baseline | No credentials in repo, passwords hashed, CSRF on all writes, uploads validated |
| G5 | Performance | P95 matrix page < 1.5 s server-side, LCP < 2.5 s |
| G6 | Maintainability | ≥ 60% coverage on services (matrix engine, valuation, permissions); PHPStan level 8 clean |
| G7 | Decommission | Legacy app archived, DB credentials rotated, old stack removed from production |
| G8 | Modern experience | Responsive, accessible, consistent UI across 30 modules; 0 critical WCAG 2.2 AA issues |
| G9 | User adoption | ≥ 3 role-based UAT sign-offs and task completion improves in observed key flows |

---

## 4. Target architecture

```
Browser ── nginx ──┬── /cargos/*        → Laravel
                   ├── /matriz-nomina/* → Laravel
                   └── * (remaining)    → Legacy PHP (until ported)
                            │
                     PostgreSQL 16 (single DB, id_empresa tenant key)
```

| Layer | Choice | Notes |
|---|---|---|
| Framework | Laravel 12, PHP 8.3 | Queues + scheduler for heavy exports |
| DB | PostgreSQL 16 | `pgsql` driver; foreign keys *added* (legacy had almost none) |
| Views | Blade + Livewire components | Big `cargos` forms stay Blade; catalog modules Livewire |
| Admin scaffolding | Filament 4 (MIT) for catalog CRUDs, custom pages for the rest | Only where it does not fight the permission model |
| Permissions | Custom `Permiso` policy + `CheckSeccion` middleware | Do **not** adopt `spatie/laravel-permission`; the flag matrix is bespoke |
| Tables | DataTables 2 server-side | Keeps Excel/PDF/Print parity |
| Charts | Chart.js (keep) | Existing JSON endpoints become API resources |
| Files | `storage/app/private` + signed URLs | Replaces public `uploads/` |
| Assets | Vite + Tailwind CSS + Blade components | Replace AdminLTE/CDN dependencies and the ~30 legacy asset tags |
| Tests | Pest + `RefreshDatabase`; Dusk for smoke | Golden-master fixtures from legacy |
| CI/CD | GitHub Actions: Pint, PHPStan, Pest, migrate + seed check | Blocks merge on parity failures |
| Env | Docker Compose: app, pg16, redis, mailpit | Staging mirrors prod |

### 4.3 Modern UI system

The new interface uses an application shell, not the legacy AdminLTE appearance. The visual layer is built on Tailwind CSS and Blade components, with Vite assets bundled by Laravel.

| Area | Modern approach |
|---|---|
| Information hierarchy | Clear page titles, module context, primary actions, and secondary actions |
| Navigation | Responsive sidebar/collapsible menu, breadcrumb support, and permission-aware shortcuts |
| Tables | Server-side DataTables with search, filters, pagination, sortable columns, sticky headers, and mobile card fallback |
| Forms | Logical sections, labels and help text, inline validation, autosave for long forms where approved, and sticky save/cancel actions |
| Feedback | Non-blocking toast messages, confirmed destructive actions, progress states, and recoverable error pages |
| Dashboards | Summary cards, actionable matrix charts, and role-oriented shortcuts instead of an onboarding carousel |
| Charts | Reusable Chart.js wrappers with legends, tooltips, empty states, export controls, and accessible summaries |
| Typography and color | Spanish-ready content, one accessible color palette, one type scale, 44 px minimum interactive targets |
| PDF and print | Redesigned templates with branded headers, page breaks, totals, and repeatable table headers |
| Responsive behavior | Desktop-first for matrix editing, but every module usable from tablet and common mobile widths |
| Accessibility | Semantic HTML, visible focus states, keyboard navigation, ARIA only where needed, and WCAG 2.2 AA contrast |

Design principles:

1. **Workflow before decoration.** The first pass removes visual noise and exposes the current action, data state, and next step.
2. **One component library.** Login, setup, onboarding, catalogs, cargo forms, matrices, exports, and reports share components and patterns.
3. **Parity of meaning, not parity of markup.** Controls may move or become dialogs or drawers, but they must preserve domain meaning and authorization.
4. **Product design in small modules.** Each module is usability-reviewed before cutover; the redesign is not deferred until every backend module is complete.
5. **No Figma-only deliverables.** The source of truth is implemented Blade components and a Storybook-like component showcase, with visual regressions in CI.

### 4.1 Tenancy

Single database, `id_empresa` on every business table, enforced by:

- a global Eloquent scope (`BelongsToEmpresa`) fed from request context,
- a `TenantContext` singleton set by middleware from `auth()->user()->id_empresa`,
- a CI test that every model with a tenant column returns zero rows for a foreign `id_empresa`.

### 4.2 Auth & permissions port

| Legacy behaviour | New implementation |
|---|---|
| `$_SESSION['user']`, `user_session` | Laravel session guard; `id_empresa`, `prueba` on `users` |
| `permisos` row with 30 `p_*` flags (22 enforced) | `permisos` table preserved 1:1, flags cast to boolean on the model |
| `foreach` over `INFORMATION_SCHEMA.COLUMNS` at login | Explicit `Permiso::KEYS` constant; no introspection |
| `$seccion` + `include session.php` guard | Route middleware `check.seccion:p_nomina` |
| `layouts/menu.php` flag checks | `<x-nav-menu :permisos="..."/>` component |
| AES-CBC password | `LegacyPasswordBridge`: verify AES, then `Hash::make()` and mark `password_algo='bcrypt'` |

---

## 5. Migration strategy (strangler)

1. **Same URLs.** Legacy uses extensionless paths (`/cargos?ca=1`). Laravel routes replicate them exactly for one release; only then introduce canonical paths with redirects.
2. **One module = one switch.** A module moves only when parity tests pass, with a feature flag per tenant (`empresas.modern_modules` JSON column) so a rollout can be reverted per customer in seconds.
3. **Dual-write prohibition.** All writes go to exactly one system at a time. The matrix tables are read-mostly, so for Phase 5 the legacy can keep writing until the switch.
4. **Freeze discipline.** Once a module is ported, its legacy folder is archived read-only; bug fixes are made only in Laravel.
5. **Parallel run.** 4 weeks of monitoring after each module switch; logs compared on error rate and response time.

---

## 6. Data migration: MySQL/MariaDB → PostgreSQL

### 6.1 Preconditions (blocking)

- [ ] Fresh dump from production: `mysqldump --single-transaction --routines --triggers --default-character-set=utf8mb4` (dump header says `phpMyAdmin 5.2.1`, so also grab raw access if available).
- [ ] Reconcile `token` and `log_operaciones` (present in code, absent in snapshot).
- [ ] Confirm which of the 33 unreferenced tables are still live before dropping them.
- [ ] Copy `uploads/` (22 files, ~14 MB, mostly law PDFs) and the `down/formato.xlsx` template.

### 6.2 Conversion rules

| MySQL | PostgreSQL |
|---|---|
| `latin1` / `utf8mb3` columns | UTF8 everywhere; run a mojibake audit on `descripcioncargos*` and `leyes` |
| `MyISAM` (4 tables: `cargos_10082023`, `matrizdatos`, `menu_sub_level_*`…) | InnoDB-equivalent (MVCC) or simply dropped as dead |
| `int(11)` | `integer` / `bigint` by FK usage |
| `char(1) DEFAULT '0'` permission flags | `boolean NOT NULL DEFAULT false` |
| `ENUM(...)` | `varchar` + `CHECK` constraint (easier iteration than PG enums) |
| `timestamp DEFAULT current_timestamp() ON UPDATE current_timestamp()` | `timestamptz DEFAULT now()`; update-on-write handled by Eloquent |
| `'0000-00-00 00:00:00'` (400 occurrences) | `NULL` — log every substitution for review |
| `AUTO_INCREMENT` | `GENERATED ALWAYS AS IDENTITY` |
| `SET NAMES utf8mb4` | N/A |
| No foreign keys | **Add** FKs; report and quarantine orphans |

### 6.3 Pipeline

```
dump.sql ──(parse)──> schema graph ──> Laravel migrations
                          │
                          └──(data extract)──> staging CSV ──COPY──> PostgreSQL
                                                      │
                                              parity report (counts, checksums, orphans)
```

### 6.4 Parity checks

| Check | Gate |
|---|---|
| Row count per table | exact match for kept tables |
| Column checksum (md5 of ordered concat) | exact for 6 numeric/date-heavy matrix tables |
| Orphans after FK inference | 0 blocking rows; each exception documented |
| Encoding audit | no `?`, `Ã`, `Â` in any text column sample of 50/table |
| Login | 10 known production users authenticate post-ETL |
| Matrix recomputation | 20 golden fixtures identical |

---

## 7. Phases & task backlog

> Estimates are **focused dev-days for a solo senior full-stack developer**, including tests for that task. Phases are sequential; task IDs inside a phase are not strictly ordered except where `Deps` says so.

### Phase 0 — Bootstrap & safety net · 5.5 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M0-01 | Confirm whether `Legacy/app` equals production (`bplaboral.free.nf`); log diffs | 0.5 | — | Diff report committed |
| M0-02 | **Fresh production dump** + rsync of `app/` and `uploads/` stored outside the repo | 0.5 | — | Checksums recorded; date ≥ 2026-12 |
| M0-03 | Recover/confirm `token`, `log_operaciones` schemas from live DB | 0.5 | M0-02 | `docs/db/missing-tables.md` |
| M0-04 | Baseline capture: screenshots + saved HTML for all 30 modules (`discovery/` extension) | 1.0 | M0-01 | 30 module captures |
| M0-05 | **Golden-master harness**: authenticated crawl that stores matrix HTML + JSON per fixture | 1.5 | M0-04 | Re-runnable script, fixtures versioned |
| M0-06 | Laravel skeleton: Pint, PHPStan L8, Pest, Docker Compose (app + pg16 + redis + mailpit), CI | 1.0 | — | `docker compose up` boots app on pg16; CI green |
| M0-07 | Repo hygiene: remove `.git`/zip from web root, rotate DB credentials, `.gitignore`, secret mgmt | 0.5 | — | Scanner finds no secrets; old creds revoked |
| M0-08 | UI discovery: inventory primary flows, define 3 target personas, capture screenshots, and approve visual direction | 2.0 | M0-04 | Approved wireframes and component priorities for login, dashboard, catalog, cargo, and matrix flows |
| M0-09 | UI baseline: define breakpoints, color/type tokens, accessibility rules, and component visual-regression setup | 1.0 | M0-08 | Lighthouse/axe baseline and Playwright visual snapshots committed |

**Exit:** staging clone of legacy data reachable, golden masters captured, Laravel boots against empty PG.

### Phase 1 — PostgreSQL schema + ETL · 8 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M1-01 | Table classification: 41 keep / 33 dead / 2 missing → `docs/db/table-map.md` | 0.5 | M0-02 | Business sign-off on drop list |
| M1-02 | Conversion-rules doc + mojibake audit | 0.5 | M1-01 | Encoding report clean or exceptions listed |
| M1-03 | Generate ~41 Laravel migrations from dump (script-assisted, hand-reviewed) | 2.0 | M1-02 | `migrate:fresh` succeeds on empty DB |
| M1-04 | Add indexes + foreign keys inferred from legacy query patterns | 1.0 | M1-03 | Orphan report produced |
| M1-05 | ETL: parse INSERTs → normalized CSV → `COPY`; idempotent and rerunnable | 1.5 | M1-03 | Re-running ETL yields identical checksums |
| M1-06 | Orphan quarantine + business review | 1.0 | M1-05 | Every orphan classified keep/fix/drop |
| M1-07 | Parity report (counts, checksums, encoding, login, spot checks) | 1.0 | M1-05 | All §6.4 gates green |
| M1-08 | Reference-data seeders (`paises`, `tipo_*`, `menu`, `periodos`) | 0.5 | M1-05 | `db:seed` reproduces a known-good tenant |

**Exit:** PostgreSQL holds a verified copy of production data; `php artisan migrate:fresh --seed` is deterministic.

### Phase 2 — Auth, tenancy, RBAC, layout · 10 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M2-01 | Login/logout, throttling, `prueba` trial gate middleware | 1.0 | M1-08 | Trial expiry redirects as today |
| M2-02 | `LegacyPasswordBridge` + rehash-on-login + sunset flag | 1.0 | M2-01 | 10 production hashes verify; new hashes bcrypt |
| M2-03 | `Permiso` model, `Permiso::KEYS` (22 enforced flags), policy, `check.seccion` middleware | 2.0 | M2-01 | Every legacy `$seccion` guard has a test |
| M2-04 | Tenant context + global scope + cross-tenant leakage tests | 1.5 | M2-01 | Foreign-tenant read returns 0 rows in all tests |
| M2-05 | Session hardening (regenerate, 2 h parity, fixed lifetime) | 0.5 | M2-01 | Security checklist signed |
| M2-06 | `<x-nav-menu>` port of `layouts/menu.php` (648 lines) with flag-driven visibility | 1.5 | M2-03 | Menu matches legacy for 3 permission profiles |
| M2-07 | App shell: responsive sidebar/topbar, breadcrumbs, Vite asset bundle, SweetAlert2/DataTables/Chart.js wiring | 2.0 | M2-06 | Modern shell approved at desktop/tablet/mobile; no CDN in prod build |
| M2-10 | Design-system foundation: Blade components for buttons, inputs, dialogs, toasts, cards, tables, alerts, badges, and states | 2.0 | M2-07 | Components documented in a local showcase; axe checks pass |
| M2-08 | Route scaffold for 30 module prefixes with `?ca=1` / `?ca=2` compatibility | 0.5 | M2-07 | Legacy URLs resolve (stub pages) |
| M2-09 | Dashboard redesign: replace the 3-slide onboarding carousel with role-aware actions and progress/status cards | 2.0 | M2-10 | 3 role-based prototypes pass UAT; key actions require ≤ 2 clicks |

**Exit:** users can log in with existing credentials, see the correct menu, and land on the correct dashboard.

### Phase 3 — Catalog CRUD modules · 12 d

Shared scaffold first, then 10 near-identical modules.

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M3-01 | Shared resource scaffold: modern table, filters, form drawer/page, export menu, states, and toasts | 3.0 | M2-10 | Reference module is responsive and passes accessibility/visual-regression gates |
| M3-02 | `competencias` | 1.0 | M3-01 | CRUD + export parity; new UI approved |
| M3-03 | `actividades` | 1.0 | M3-02 | " |
| M3-04 | `productos-servicios` | 1.0 | M3-02 | " |
| M3-05 | `sectores` (deactivates `tipo_categoria` mapping) | 1.0 | M3-02 | " |
| M3-06 | `relacion-externa` | 1.0 | M3-02 | " |
| M3-07 | `frecuencias` | 1.0 | M3-02 | " |
| M3-08 | `links` + `glosario` (shared shape) | 1.5 | M3-02 | " |
| M3-09 | `leyesdocumentos` + `leyesdocumentos2` **with safe uploads** (private storage, signed URLs, mime allowlist) | 1.5 | M3-02 | Upload/delete parity; path traversal test |
| M3-10 | `view-links`, `view-glosario` read-only views | 0.5 | M3-08 | " |
| M3-11 | `tipo_categoria` taxonomy + `p_setup` grouping parity | 1.0 | M3-05 | Setup tree matches legacy |
| M3-12 | Bulk export parity regression (all 10 modules, 3 formats) | 1.5 | M3-10 | Fixture diff empty |

**Exit:** a third of the app is modern with identical exports — first visible win and the template for Phases 4–6.

### Phase 4 — Job architecture: cargos, descriptions, valuation · 25.5 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M4-01 | `departamentos` (adm/taller, `?ca=1` / `?ca=2`) | 2.0 | M3-01 | Parity incl. department-scoped permissions |
| M4-02 | `escalas` (scale selection, company sizing) | 1.5 | M4-01 | Parity |
| M4-03 | `cargos` CRUD admin (`.crud.php` 1,446 lines) | 2.5 | M4-01 | Parity incl. `buscar_grado` JSON |
| M4-04 | `cargos` CRUD taller | 1.0 | M4-03 | Parity |
| M4-05 | **Description form — administrative** (3,709 lines) → sections, autosave-ready drafts, versioning, and modern print | 5.0 | M4-03 | Field-for-field data parity; long form passes tablet/desktop usability review |
| M4-06 | **Description form — taller** (3,353 lines) → modern sections and responsive layout | 4.0 | M4-05 | Data parity; usability review |
| M4-07 | Description save flows (`savedescripcion*.php`) as FormRequest + Action | 1.5 | M4-05 | Validation rules documented; no silent data loss |
| M4-08 | **Valuation — administrative** (2,582 lines, 37 fields) → `ValuationService` with unit tests | 4.5 | M4-05 | Scores identical on 20 golden fixtures |
| M4-09 | **Valuation — taller** | 2.5 | M4-08 | Parity |
| M4-10 | `nivel-empresarial` (org levels; currently unlinked from menu — decide keep/drop) | 1.0 | M4-01 | Decision recorded |
| M4-11 | Print/PDF templates for descriptions and valuations | 3.0 | M4-06 | Branded templates approved; data parity verified; repeatable headers/page breaks |

**Exit:** the entire point-and-grade pipeline runs on Laravel; valuation scores mathematically identical to legacy.

### Phase 5 — Matrices & performance evaluation · 46 d

Analytics engine first, then pages. **Golden masters from M0-05 are the gate.**

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M5-01 | `SalaryBandService`: min/median/max bands, grade interpolation | 3.0 | M4-02 | Unit tests vs legacy numbers |
| M5-02 | `PercentileService`: annual-package percentiles (75/50-75/25-50/<25) | 2.0 | M5-01 | Fixture parity |
| M5-03 | `IndicatorService`: salaries vs sales, salaries vs budget, regression line | 2.5 | M5-01 | Fixture parity |
| M5-04 | `matriz-nomina`: CRUD, Excel import (`importar.php`), chart endpoint | 5.0 | M4-03 | Import parity incl. error rows |
| M5-05 | `matriz-jerarquizacion`: matrix + bands + chart | 5.0 | M5-04 | Parity |
| M5-06 | `matriz-resultados`: matrix view | 4.5 | M5-05 | Parity |
| M5-07 | `percentiles.php` page (651 lines) | 3.0 | M5-02 | Parity |
| M5-08 | `indicadores.php` page (901 lines) | 3.5 | M5-03 | Parity |
| M5-09 | `matriz-beneficios`: levels, periods, calculations, detail, budget vs cost | 5.5 | M5-01 | Parity incl. `matriz_beneficios_empresa_detalle` |
| M5-10 | `matriz-desempeno` (1,954-line page) | 4.0 | M5-04 | Parity |
| M5-11 | `evaluacion_desempeno`: evaluation, competencies, tasks, import (5,825 lines) | 6.0 | M5-10 | Parity; per-worker evaluation reproducible |
| M5-12 | Matrix visual pass: modern chart cards, filters, legends, accessible summaries, and redesigned exports | 4.0 | M5-09 | Data parity approved; chart dashboard passes desktop/tablet and accessibility review |

**Exit:** every regulatory/financial number in the product is produced by tested code, not by untested page scripts.

### Phase 6 — Accounts, organization, onboarding · 12 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M6-01 | `usuarios` CRUD + permission editor (`data_permisos.php`) | 2.5 | M2-03 | Editor writes the exact flag row (22 enforced + rest preserved); audit trail |
| M6-02 | `empresa` profile (791-line form, modern multi-step flow) | 3.0 | M4-02 | Data parity; onboarding-oriented UAT approved |
| M6-03 | `insert-empresa` onboarding wizard (empty-menu flow) | 3.5 | M6-02 | New tenant reaches dashboard in one pass; mobile/tablet review approved |
| M6-04 | `registration` self-signup + email verification | 1.0 | M6-03 | Trial date set correctly |
| M6-05 | `perfil-usuario` | 1.0 | M6-01 | Parity |
| M6-06 | Audit log (`auditoria` / `log_operaciones` unify into one table) | 1.0 | M6-01 | Login/logout/write events captured |
| M6-07 | Dead-file cleanup: `menu2.php`, `class.menu.php`, `destroy_session.php`, `login/assets/css/class.crud.php` not ported | 0.5 | — | Deletion list signed |
| M6-08 | Password reset (dead link today — decide ship or remove) | 1.5 | M6-04 | Decision recorded |

**Exit:** full self-service lifecycle modern: signup → onboarding → users → permissions → logout.

### Phase 7 — QA, cutover, decommission · 15 d

| ID | Task | Est | Deps | Acceptance |
|---|---|---:|---|---|
| M7-01 | Full golden-master suite run across all fixtures | 3.0 | Phase 5 | 100% match or documented exceptions |
| M7-02 | Performance budget pass (matrix pages, exports, imports) | 2.0 | M7-01 | G5 met |
| M7-03 | UAT with 2 real companies (one adm-heavy, one taller-heavy) | 3.0 | M7-02 | Sign-off per module |
| M7-04A | Cross-device and accessibility pass across all released modules | 2.0 | M7-03 | 0 critical WCAG 2.2 AA issues; key flows pass desktop/tablet/mobile |
| M7-04 | Cutover runbook + per-tenant feature flags + rollback drill | 2.0 | M7-04A | Rollback executed in < 5 min in staging |
| M7-05 | Production cutover, 4-week parallel run | 2.0 | M7-04 | No P1 incidents |
| M7-06 | Legacy archive, redirects, credential rotation, secret sweep | 1.0 | M7-05 | Legacy unreachable; secrets rotated |
| M7-07 | Handover docs: architecture, runbook, permission matrix, matrix formulas | 2.0 | M7-05 | New dev can ship a fix unassisted |

**Exit:** legacy decommissioned, product fully on Laravel + PostgreSQL.

---

## 8. Testing & parity strategy

| Layer | Tool | Scope |
|---|---|---|
| Unit | Pest | Services: salary bands, percentiles, indicators, valuation scoring, permission resolution |
| Feature | Pest + `RefreshDatabase` | Every route × 3 permission profiles × 2 tenants |
| Golden master | Pest fixtures from M0-05 | Matrix and valuation outputs vs legacy HTML/JSON |
| Browser smoke | Dusk or Playwright | Login → one module → export → logout, per release |
| Visual regression | Playwright screenshots | App shell and every released module at desktop, tablet, and mobile sizes |
| Accessibility | axe and keyboard review | WCAG 2.2 AA, focus order, labels, contrast, and form errors |
| Data parity | ETL report | Counts, checksums, orphans, encoding |
| Performance | k6 or `ab` | P95 < 1.5 s on matrix pages |

**Rule:** a module is not "done" until its fixture diff is empty or the exception is written down and approved.

---

## 9. Security remediation checklist

- [ ] Rotate `u790948797_sidecoms` DB credentials; new secrets only in env/secret store
- [ ] Remove `.git` and archives from any web-served path
- [ ] Hash passwords (bcrypt/argon2) via lazy migration on login
- [ ] CSRF tokens on 100% of state-changing routes (Laravel default)
- [ ] Uploads: private storage, mime allowlist (pdf/xlsx/csv), size cap, randomized names, signed URLs
- [ ] Remove `error_reporting(E_ERROR|E_WARNING|E_PARSE)`; log instead of echo
- [ ] Parameterized queries only; ban string-interpolated SQL in review
- [ ] Session: regenerate ID on login, HttpOnly+Secure+SameSite, 2 h idle timeout parity
- [ ] Rate-limit login (legacy has none)
- [ ] Escape all output in Blade (legacy echoes `$_GET` values in ~9 files)
- [ ] Declare trial/subscription logic explicitly (`usuarios.prueba`), no client-side gating
- [ ] HTTPS-only, HSTS, security headers

---

## 10. Risk register

| ID | Risk | L | I | Mitigation |
|---|---|---|---|---|
| R1 | Production schema has drifted from the 2024 dump | **Med** (was High — Phase 0 found no code drift) | High | Fresh dump (B0-07) is a **gate**; `auditoria` (2,171 rows written by no code) is the one open signal |
| R2 | Matrix formulas exist only in page scripts | High | High | M0-05 golden masters + extraction into services with tests before UI work |
| R3 | Permission semantics lost in translation | Med | High | 1:1 flag table + profile-matrix tests per module |
| R4 | Encoding corruption (`latin1`) in descriptions/laws | Med | Med | Pre-conversion audit, UTF-8 everywhere, spot-check 50 rows/table |
| R5 | Zero-dates break ETL | High | Low | Explicit `NULL` mapping with a change log |
| R6 | Solo-dev bus factor / scope creep | High | High | Phase ordering produces shippable slices; MVP cut line below |
| R7 | UAT finds workflow gaps late | Med | High | UAT after Phase 5 (matrices) with 2 real tenants, not at the end |
| R8 | Dual-run data divergence | Med | Med | One writer per module; freeze rule; feature flags |
| R9 | Hosting: free.nf cannot run PostgreSQL 16 | High | Low | New host (Hetzner/DO + Forge or Ploi) budgeted in Phase 0 |
| R10 | Modern UI scope expands into broad UX redesign | Med | Med | Freeze the design system, component inventory, and five approved reference flows before scale-out |
| R11 | Responsive or accessibility requirements arrive late | High | Med | Component gates start in M2; every module release includes visual and axe reviews |
| R12 | New UI obscures or changes HR workflows | Med | High | Task-based UAT for each module; business meaning and permission outcomes are acceptance gates |

### MVP cut line

Ship in this order to get value early: **Phase 0 → 1 → 2 → 3 (catalogs) → 4 (cargos)**. This covers roughly 75–85 dev-days, including the shared modern shell and design-system foundation, and covers the data-entry half of the product; matrices continue in parallel on legacy until parity is proven.

---

## 11. Timeline (solo, full-time)

| Week | Milestone |
|---:|---|
| 1–2 | M0 complete — fresh dump, golden masters, UI discovery, and Laravel skeleton on pg16 |
| 3–4 | M1 — schema + ETL + parity report green |
| 5–7 | M2 — login, tenancy, modern app shell, dashboard, and design system |
| 8–10 | M3 — 10 catalog modules live behind flags (first visual and CRUD cutover) |
| 11–16 | M4 — cargos, descriptions, valuations, and PDF/print redesign |
| 17–28 | M5 — matrices, charts, performance evaluation, and UAT refinements |
| 29–32 | M6 — accounts, company, onboarding, and final UI consistency pass |
| 33–36 | M7 — QA, accessibility, UAT, cutover, decommission |

Part-time at 50%: ~14–16 months. Contingency: +20% on Phases 4–5 and UI integration (least understood).

---

## 12. Module inventory & disposition

| Legacy module | Tables (primary) | Phase | Disposition |
|---|---|---|---|
| `login` | usuarios, permisos, token*, empresas, paises | 2 | Port + hash upgrade |
| `dashboard` | — | 2 | Port |
| `competencias` | competencias | 3 | Port (scaffold) |
| `actividades` | tipo_sector_empresa, tipo_categoria | 3 | Port |
| `productos-servicios` | productos_servicios | 3 | Port |
| `sectores` | tipo_sector, tipo_categoria | 3 | Port |
| `relacion-externa` | relaciones_externas | 3 | Port |
| `frecuencias` | tipo_frecuencia_salarial | 3 | Port |
| `links` | links_interes | 3 | Port |
| `glosario` | glosario | 3 | Port |
| `leyesdocumentos` / `2` | documento | 3 | Port → merge into one module |
| `view-links` / `view-glosario` | links_interes, glosario | 3 | Port |
| `departamentos` | departamentos, permisos | 4 | Port |
| `escalas` | tipo_escala_* | 4 | Port |
| `cargos` | cargos, descripcion_cargos_*, valoracioncargos* | 4 | Port — highest UI risk |
| `nivel-empresarial` | nivel_organizativo | 4 | Decide keep/drop (unlinked) |
| `matriz-nomina` | matriz_nomina | 5 | Port + quantify import errors |
| `matriz-jerarquizacion` | matriz_jerarquizacion | 5 | Port |
| `matriz-resultados` | matriz_resultados, percentiles, indicadores | 5 | Port, split into 3 pages |
| `matriz-beneficios` | beneficios*, calculos_beneficios, periodos | 5 | Port |
| `matriz-desempeno` | matriz_desempeno | 5 | Port |
| `evaluacion_desempeno` | evaluacion_*, tarea, objetivo | 5 | Port |
| `usuarios` | usuarios, permisos | 6 | Port + editor |
| `empresa` | empresas, paises | 6 | Port |
| `insert-empresa` | empresas, usuarios | 6 | Port |
| `registration` | usuarios, permisos | 6 | Port |
| `perfil-usuario` | usuarios, permisos | 6 | Port |
| `beneficios` | beneficios | 5 (with matriz) | Port as catalog |
| `layouts` | — | 2 | Replaced by Blade layout |
| `tools` | — | 2 | Replaced by helpers |

### Do **not** port

**Code:** `layouts/menu2.php`, `layouts/class.menu.php`, `layouts/destroy_session.php`, `login/assets/css/class.crud.php`, every `*.zip` in the tree, `down/formato.xlsx` only if the import still needs it.
**Tables (33, pending business confirmation):** `menu*`, `menu_sub*`, `menu_sub_level_*`, `*_25072023`, `cargos_10082023`, `matriz_nomina_respaldo_fran`, `usuarios_marketing`, `temp_importar_matrizdatos`, `matriz_inicial_*`, `matriz_beneficios_empresa*`, `matrizdatos`, `matrizcalculo`, `matrizcalculodetalle`, `matrizresultados*`, `descripcioncargosadmon`, `descripcioncargostaller`, `archivos_subidos`, `revision`, `periodo` (duplicate), `departamentos_descripcion`, `relaciones_externas_descripcion`, `leyes`, `roles` (verify usage), `beneficios_*` duplicates.

---

## 13. Open decisions (need answers before Phase 1 exit)

| # | Decision | Recommendation |
|---|---|---|
| Q1 | Who can extract a fresh production dump (cPanel/hosting access)? | Assign an owner in Phase 0, task M0-02 |
| Q2 | Keep legacy URL shape (`/cargos?ca=1`) or move to `/cargos/adm`? | Keep for one release, then redirect |
| Q3 | Filament vs pure Livewire for the catalog modules | Filament for CRUDs, Blade/Livewire for `cargos` forms |
| Q4 | Hosting for PHP 8.3 + PostgreSQL 16 (free.nf can't) | Managed PaaS or VPS + Forge/Ploi (≈ $20–40/mo) |
| Q5 | Keep the free-trial gate and add billing, or drop it? | Product decision — code today only logs out |
| Q6 | Drop the 33 dead tables? | Yes, after R1 reconciliation |
| Q7 | Keep `nivel-empresarial` (unlinked from menu)? | Likely drop; confirm with product |
| Q8 | Is the current UI frozen (parity-first) or do we redesign? | Modernize in parallel; preserve behavior, workflows, and meaning, not legacy markup |
| Q9 | Spanish-only or i18n-ready? | Spanish-only now; extract strings so i18n is cheap later |
| Q10 | Move the 14 MB of law PDFs to object storage? | Yes in Phase 3 when `leyesdocumentos` is ported |

---

## 14. Definition of Done (per module)

1. Route reachable at the legacy URL, guarded by `check.seccion` and tenant scope.
2. All CRUD ops and importer/exporter paths reproduce legacy behaviour.
3. Form validation rules documented (legacy had none — new rules must be approved).
4. Golden-master diff empty, or exceptions documented and signed off.
5. Feature tests: happy path + one permission denial + one cross-tenant denial.
6. No new secrets, no interpolated SQL, PHPStan L8 clean, Pint clean.
7. Feature flag documented for rollback; legacy folder archived.
8. The module uses the shared design system and passes desktop, tablet, and mobile visual reviews.
9. The module passes axe/keyboard checks and has no critical WCAG 2.2 AA issues.
10. Short module note in `docs/modules/<name>.md` (purpose, tables, permission flag, quirks, UI decisions).

---

## Appendix A — Evidence base

All findings derive from direct inspection of `Legacy/`:

- `Legacy/app/**` — 131 PHP files, 30 modules, per-module `crud` classes (e.g. `cargos/class.crud.php`, 1,446 lines)
- `Legacy/u790948797_sidecoms (2).sql` — 74 tables, generated 2024‑04‑26 on MariaDB 10.11.7 / PHP 7.2.34
- `Legacy/app/layouts/` — `dbconexion_pdo.php` (credentials), `session.php` (guard), `menu.php` (648 lines)
- `Legacy/app/login/class.crud.php` — AES-CBC password scheme, `INFORMATION_SCHEMA` permission introspection
- `Legacy/app/matriz-*/` — JSON chart endpoints (`datos_grafica.php`), Chart.js rendering
- `Legacy/uploads/` — 22 files (~14 MB): 20 Venezuelan labour-law PDFs + 2 onboarding spreadsheets
- `discovery/` — captured screens of the live product

Live application: `https://bplaboral.free.nf` (dashboard and competencias captured).
