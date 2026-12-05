# BPlaboral Migration Task Backlog

| | |
|---|---|
| **Status** | Ready for implementation |
| **Source plan** | [modernization-plan.md](modernization-plan.md) |
| **Granularity** | Prefer tasks of 0.25–1.5 focused dev-days |
| **Execution rule** | Complete acceptance criteria and mark the checkbox before moving dependent work forward |

## Conventions

- **Checkbox:** `[ ]` not started, `[~]` in progress, `[x]` done.
- **Depends:** one or more backlog task IDs.
- **Acceptance:** observable output, test, or artifact required to complete the task.
- **Parallelism:** tasks with no dependencies may run in separate work sessions.
- Estimates include implementation and focused tests.

## Architecture and execution principles

The target implementation uses pragmatic boundaries rather than repository-heavy abstraction:

```text
app/
├── Domain/
│   ├── Valuation/
│   │   ├── Administrative/
│   │   └── Workshop/
│   ├── SalaryBands/
│   ├── Percentiles/
│   ├── Benefits/
│   └── Performance/
├── Application/
│   ├── Valuation/
│   ├── Matrix/
│   └── Company/
├── Infrastructure/
│   ├── Persistence/
│   ├── Imports/
│   └── Exports/
└── Http/
    ├── Controllers/
    ├── Middleware/
    └── Requests/
```

- **Presentation:** Blade views, controllers, form requests, and response resources.
- **Application:** use cases, commands, queries, and DTOs that coordinate domain behavior.
- **Domain:** calculations, business rules, validation, and invariants without Laravel, HTTP, Eloquent, or persistence dependencies.
- **Infrastructure:** Eloquent mappings, PostgreSQL, storage, imports, exports, queues, and external integrations.

The first implementation may use the structure above, but not every operation requires a repository or interface. Dependency inversion is required only where it provides independent testing or a real infrastructure boundary.

### Parallel workstreams

Work may proceed concurrently only inside these independent streams:

1. **Platform and infrastructure:** Laravel, CI, containers, PostgreSQL, monitoring, and deployments.
2. **Database and ETL:** schema, conversion rules, parser, loader, reconciliation, and restoration drills.
3. **Domain and calculations:** valuation, salary bands, percentiles, benefits, performance, and golden masters.
4. **Experience and UI:** design tokens, components, Blade flows, visual regression, and accessibility.

A workstream must stop if it depends on an unresolved business, authorization, tenant, or cutover decision. Final integration happens only after the relevant stream has observable acceptance evidence.

### Estimation convention

For tasks that have meaningful uncertainty, record **Best / Expected / Worst** as developer-hours in the task. The existing estimates are initial **Expected** estimates. Use this convention for the dump parser, tenant persistence, export service, complex forms, valuation extraction, matrix indicators, and production cutover.

---

## Phase 0 — Bootstrap, safety, and discovery

### Production and repository safety

- [ ] **B0-01 · Inventory production access** — Estimate: 1 h.
  - Depends: none.
  - Record cPanel/database/FTP/DNS owners and access for app, database, uploads, and scheduling.
  - Acceptance: access checklist with named owner and verified credential method.
- [x] **B0-02 · Verify legacy production identity** — 2 h.
  - Depends: B0-01.
  - Diff `Legacy/app` against production file inventory and compare module hashes.
  - Acceptance: committed diff report and list of unknown or changed files.
  - Evidence: `docs/phase0/M0-01-drift-report.md` — live probe of all paths, asset hashes match, 3 local artefacts byte-identical (332 files / 1,769 archive entries).
- [ ] **B0-03 · Rotate database credentials** — 2 h.
  - Depends: B0-01.
  - Create replacement database credentials, update staging config, and revoke old credentials.
  - Acceptance: old credentials fail; staging connects only with replacement credentials.
- [ ] **B0-04 · Remove secrets from source references** — 2 h.
  - Depends: B0-03.
  - Replace live values with environment variables and add secret scanning to CI.
  - Acceptance: secret scanner finds no database password or private key.
- [~] **B0-05 · Remove web-root repository exposure** — 1 h.
  - Depends: B0-01.
  - Remove `.git`, archives, dumps, and other sensitive files from served paths.
  - Acceptance: HTTP requests for `.git`, SQL, ZIP, and backup paths return no source.
  - Evidence: production returns reset/404 for `/.git/config`, `/.env`, `app (2).zip` (`artifacts/phase0/m0-01-probe.json`); removal on the host still blocked — `docs/phase0/M0-07-repo-hygiene.md`.
- [ ] **B0-06 · Configure secret storage** — 2 h.
  - Depends: B0-03.
  - Create local and hosting secret variables for database, session, mail, and storage credentials.
  - Acceptance: app starts with no secrets committed to the repository.
- [ ] **B0-07 · Capture production database dump** — 2 h.
  - Depends: B0-01.
  - Run a fresh transactional dump with routines and triggers, UTF-8 configuration, and a checksum.
  - Acceptance: dump is dated, readable, checksummed, and stored outside the repository.
- [ ] **B0-08 · Capture production uploads** — 1 h.
  - Depends: B0-01.
  - Archive uploads and down/formato.xlsx with file metadata and checksums.
  - Acceptance: 22 known upload records and template are recoverable offline.
- [ ] **B0-09 · Capture legacy source archive** — 1 h.
  - Depends: B0-02.
  - Archive the exact production source and store it separately from repository code.
  - Acceptance: archived source checksum and production timestamp are recorded.

### Database discovery

- [ ] **B0-10 · Generate live table inventory** — 2 h.
  - Depends: B0-07.
  - Export names, engines, row counts, sizes, columns, indexes, and referenced columns.
  - Acceptance: machine-readable and Markdown table inventories are committed.
- [ ] **B0-11 · Compare live schema to SQL snapshot** — 2 h.
  - Depends: B0-10.
  - Diff the dump snapshot against the fresh live inventory.
  - Acceptance: added, removed, and changed objects are listed by table and column.
- [~] **B0-12 · Recover missing `token` schema** — 1 h.
  - Depends: B0-11.
  - Inspect live SHOW CREATE TABLE output and code usage.
  - Acceptance: complete `token` schema and usage record exists.
  - Evidence (static only): `docs/db/missing-tables.md` — `token` has zero call sites, dead password-reset path; live `SHOW CREATE TABLE` blocked.
- [~] **B0-13 · Recover missing `log_operaciones` schema** — 1 h.
  - Depends: B0-11.
  - Inspect live SHOW CREATE TABLE output and code usage.
  - Acceptance: complete `log_operaciones` schema and usage record exists.
  - Evidence (static only): `docs/db/missing-tables.md` — the INSERT lists 4 columns but supplies 6 values, so every call fails; live schema blocked.
- [~] **B0-14 · Classify every live table** — 4 h.
  - Depends: B0-11, B0-12, B0-13.
  - Classify each table as keep, dead, archive, or needs-owner confirmation.
  - Acceptance: `docs/db/table-map.md` has an owner and disposition for every table.
  - Evidence: `docs/db/table-map.md` — 74 tables classified (36 keep / 11 needs-owner / 27 dead) with rows, engine, charset and using modules. Owner sign-off pending.
- [x] **B0-15 · Audit SQL string interpolation** — 4 h.
  - Depends: B0-02.
  - Inventory dangerous SQL concatenation and map each occurrence to a route/action.
  - Acceptance: finding list includes file, line, input source, and remediation task.
  - Evidence: `docs/phase0/sql-injection-audit.md` — 0 direct superglobal interpolations, 1 exploitable column-name injection (`evaluacion_desempeno`), 9 session-composed tenant scopes, 0/27 save endpoints with CSRF.
- [~] **B0-16 · Audit live session and permission behavior** — 3 h.
  - Depends: B0-02.
  - Record login, logout, idle timeout, flags, route guards, and menu visibility.
  - Acceptance: permission behavior matrix for at least three representative profiles.
  - Evidence (static only): `docs/phase0/permission-audit.md` — login/session/menu rules, route→flag map, 12 behaviours to preserve. Live profile checks blocked.
### Discovery captures

- [x] **B0-17 · Inventory all 30 modules** — 2 h.
  - Depends: B0-02.
  - Record URL, CRUD, import, export, print, chart, and permission behavior.
  - Acceptance: module inventory is complete and cross-linked to source files.
  - Evidence: `artifacts/phase0/module-inventory.json` + `docs/phase0/permission-audit.md` — 33 folders, per-module guard, files, features (import/export/chart/upload), tables, menu reachability.
- [~] **B0-18 · Capture login and dashboard** — 1 h.
  - Depends: B0-17.
  - Save desktop and mobile screenshots plus HTML and network observations.
  - Acceptance: captures are reproducible and stored outside the source tree.
  - Evidence: `artifacts/phase0/public/` — login + registration + root screenshots and HTML (3 pages, 0 errors). Dashboard requires credentials.
- [~] **B0-19 · Capture 28 remaining modules** — 6 h.
  - Depends: B0-17.
  - Capture one representative state and key actions for each module.
  - Acceptance: every module has screenshot and route metadata.
  - Evidence: `tools/phase0/capture.mjs auth` implements 34 module captures with per-module guard and manifest; blocked on credentials.
- [~] **B0-20 · Identify three target personas** — 2 h.
  - Depends: B0-16.
  - Define administrative, tallers/factory, and company-administration profiles.
  - Acceptance: persona list records goals, common tasks, permissions, and devices.
  - Evidence: `docs/phase0/discovery.md` — three personas (compensation analyst, plant supervisor, company administrator) derived from flag clusters; product-owner validation pending.
- [~] **B0-21 · Record five key workflows** — 3 h.
  - Depends: B0-20.
  - Record login, setup catalog, job description, valuation, and matrix review.
  - Acceptance: each workflow has steps, decisions, expected result, and owner.
  - Evidence: `docs/phase0/discovery.md` — five workflows (first login, catalogs, job description, valuation, matrix review) with steps, decisions, expected results and risks.
- [ ] **B0-22 · Approve visual direction** — 3 h.
  - Depends: B0-18, B0-19, B0-20.
  - Create approved wireframes for login, dashboard, catalog, cargo, and matrix flows.
  - Acceptance: product owner sign-off and image exports are committed.
- [~] **B0-23 · Define UI component inventory** — 3 h.
  - Depends: B0-22.
  - List shell, navigation, table, form, chart, dialog, toast, alert, and empty states.
  - Acceptance: component priority list and ownership are documented.
  - Evidence: `docs/design/component-inventory.md` — tokens, shell/nav, table, form, feedback and permission primitives with states and a11y requirements; final list depends on B0-22.
### Golden masters

- [~] **B0-24 · Select 20 valuation fixtures** — 3 h.
  - Depends: B0-17.
  - Choose administrative and taller examples covering normal, boundary, and invalid cases.
  - Acceptance: fixture inputs and owners are approved.
  - Evidence: `docs/fixtures/valuation-fixtures.json` — 13 administrative + 7 workshop fixtures (20), each with tenant, source pk, selection reason, edge cases and capture URL; `tools/phase0/fixtures/select_fixtures.py --check` passes. Owner approval and post-B0-11 re-verification pending.
- [ ] **B0-25 · Capture valuation legacy outputs** — 4 h.
  - Depends: B0-24.
  - Re-run and store inputs, intermediate calculation values, final values, rounding behavior, NULL handling, HTML, and source records.
  - Acceptance: 20 fixtures have reproducible inputs, intermediate state, relevant database context, and expected outputs.
  - Scaffolding: `tools/phase0/fixtures/capture-fixtures.mjs` — offline `validate`/`plan` over the catalogue; `record` gated on B0-01/B0-07/B0-11 + UAT answers, read-only by default (GET/HEAD/OPTIONS + login POST only), secret-redacting; no live capture run. Orphan skips checked by `tools/phase0/fixtures/check-orphans.py`. Calculation-vs-data-quality evidence in `docs/fixtures/valuation-semantics.md`; readiness checklist in `docs/fixtures/capture-runner.md`.
- [~] **B0-26 · Select 20 matrix fixtures** — 3 h.
  - Depends: B0-17.
  - Cover each matrix, percentile, grade, period, and benefits scenario.
  - Acceptance: fixture matrix and tenant scope are approved.
  - Evidence: `docs/fixtures/matrix-fixtures.json` — 20 matrix fixtures (7 nomina, 4 jerarquizacion, 3 resultados, 2 desempeno, 2 beneficios, 2 cross-matrix) with period/grade/percentile coverage; provisional pending B0-07/B0-11 and tenant-scope approval.
- [ ] **B0-27 · Capture matrix HTML and JSON** — 6 h.
  - Depends: B0-26.
  - Store input records, intermediate values, final outputs, rounding behavior, missing-value behavior, canonical HTML, JSON, chart configuration, and source database context.
  - Acceptance: authenticated reruns produce matching canonical fixtures with intermediate and final values.
  - Scaffolding: `tools/phase0/fixtures/capture-fixtures.mjs` — offline `validate`/`plan`; expands the cross-matrix page strings into three pages and captures all four JSON endpoints per fixture when live capture is unlocked. Read-only request guard and secret redaction apply; UAT chart/export decision is checklist item c in `docs/fixtures/capture-runner.md`.
- [~] **B0-28 · Add fixture runner** — 4 h.
  - Depends: B0-25, B0-27.
  - Create an authenticated runner that regenerates and versions canonical fixtures.
  - Acceptance: one command reproduces the full fixture set locally.
  - Evidence: `tools/phase0/golden-masters.mjs` — record/verify modes, structured extraction (tables, fields, headings), JSON endpoints, normalisation of volatile values. Unrun (needs credentials).
- [ ] **B0-29 · Add fixture documentation** — 1 h.
  - Depends: B0-28.
  - Document fixture purpose, data sensitivity, and reproduction procedure.
  - Acceptance: new developer can run fixtures using documented commands.

### Laravel and UI foundation

- [x] **B0-30 · Create Laravel skeleton** — 4 h.
  - Depends: none.
  - Create Laravel 12 app, environment files, directories, and base configuration.
  - Acceptance: clean `artisan about` and health route.
  - Evidence: `platform/` Laravel 12 on PHP 8.4; `php artisan migrate:status` green against PG16.
- [x] **B0-31 · Configure PostgreSQL container** — 2 h.
  - Depends: B0-30.
  - Add app, PostgreSQL 16, Redis, and Mailpit services.
  - Acceptance: `docker compose up` reaches a healthy app and database.
  - Evidence: `platform/docker-compose.yml` (app, postgres:16-alpine, redis, mailpit) — all services healthy; migrations ran on PG16.
- [x] **B0-32 · Configure Pint and PHPStan** — 2 h.
  - Depends: B0-30.
  - Add formatting and static analysis configuration.
  - Acceptance: existing skeleton passes level 8 after baseline setup.
  - Evidence: `platform/phpstan.neon` (larastan, level 8) and `platform/pint.json` — `phpstan analyse` OK, `pint --test` PASS 25 files.
- [x] **B0-33 · Configure Pest** — 2 h.
  - Depends: B0-30.
  - Install Pest, RefreshDatabase, and shared test factories.
  - Acceptance: one feature test and one unit test pass.
  - Evidence: `php artisan test` — 12 passed / 29 assertions: 3 feature, 3 unit, 6 architecture. Unit test `tests/Unit/Domain/Valuation/ValuationScoreTest.php` is isolated from Laravel/DB and uses shared `tests/Support/Factories/ValuationScoreFactory.php` (plus the existing `database/factories/UserFactory.php`). Pest setup in `tests/Pest.php`.
  - Note: feature/unit tests stay class-based; B0-46 arch tests use Pest `arch()` with two scoped PHPStan ignores for Pest dynamic macros (see `docs/phase0/README.md` deviations).
  - `RefreshDatabase`: not configured or used; the current feature tests are HTTP-only, so no DB trait is needed yet (documented in `platform/tests/Pest.php`).
- [x] **B0-34 · Configure CI pipeline** — 3 h.
  - Depends: B0-31, B0-32, B0-33.
  - Run migrations, seeds, formatting, static analysis, and tests.
  - Acceptance: pull request and main branch checks block failures.
  - Evidence: `acamposve/bp-laboral` is now **public** so GitHub Free can enforce protection. Live `main` protection is enabled via `scripts/apply-main-protection.sh` + `scripts/main-branch-protection.json`: PR required (0 approvals, conversation resolution), required checks exactly `Backend quality & tests` and `Frontend build & browser checks`, strict up-to-date branches, force pushes and deletions blocked, and `enforce_admins:false` leaves owner/admin bypass. `acamposve` is the sole collaborator/admin; classic protection has no per-user bypass list. Branch is verified `protected:true`; CI runs `47516753768` (PR) and `47516842885` (post-merge main) were green. Local PG16 migration, Pint, PHPStan, Pest, and Playwright/axe also pass. `release-validation.yml` is manual and secret-free; local `scripts/hooks/pre-push` remains an extra guard under untracked `.git/hooks/`.
- [x] **B0-35 · Configure Tailwind and Vite** — 3 h.
  - Depends: B0-30.
  - Add design tokens, base typography, breakpoints, and asset compilation.
  - Acceptance: production asset build succeeds and has no legacy CDN dependency.
  - Evidence: Tailwind v4 + Vite configured in the skeleton; `npm run build` produced `public/build/assets/app-*.css|js`.
- [~] **B0-36 · Configure visual and accessibility tools** — 3 h.
  - Depends: B0-35.
  - Add Playwright visual snapshots and axe checks.
  - Acceptance: baseline login/dashboard fixtures run in CI.
  - Evidence: `platform/playwright.config.js` and `platform/tests/Browser/public-accessibility.spec.js` — Chromium visual snapshot, axe WCAG 2 A/AA scan, and an explicit external-font-block test for the current public `/` page; 3 public browser tests pass. External font requests are blocked for determinism; the web server runs without a database.
  - Gap: the skeleton has no `/login` or `/dashboard` route yet, so the acceptance's login/dashboard baseline and CI wiring are not met. B0-36 remains partial; see `platform/tests/Browser/README.md`.
- [x] **B0-37 · Create component showcase route** — 3 h.
  - Depends: B0-35.
  - Render representative buttons, fields, tables, states, dialogs, and alerts.
  - Acceptance: component showcase works at three breakpoints.
  - Evidence: `GET /showcase` + `resources/views/showcase.blade.php` render buttons, form fields/validation, responsive table, empty/loading states, dialogs, and alerts with Tailwind utilities. `tests/Feature/ShowcaseTest.php` covers the route; `tests/Browser/showcase.spec.js` covers axe WCAG 2 A/AA and desktop/tablet/mobile snapshots with no page-level horizontal overflow (4 browser tests). Static primitives only; B0-22 still owns the approved visual direction.
- [x] **B0-38 · Record UI baseline metrics** — 2 h.
  - Depends: B0-36.
  - Capture Lighthouse and accessibility baselines.
  - Acceptance: baseline report is committed and excluded from product secrets.
  - Evidence: `docs/phase0/b0-38-ui-baseline.md` + `.json` — local Lighthouse 13.7.0, external fonts blocked, sample run for `/` and `/showcase`: `/` mobile 99/100/100/91 (LCP 1683 ms, CLS 0, TBT 22 ms); `/` desktop 100/100/100/91 (LCP 476 ms); `/showcase` mobile 99/100/100/91 (LCP 785 ms, TBT 126 ms); `/showcase` desktop 100/100/100/91 (LCP 237 ms). Raw reports live under git-ignored `artifacts/phase0/b0-38/`; only the small summary is committed. Reproduce with `node tools/phase0/lighthouse-baseline.mjs` or `npm --prefix platform run test:metrics`.
- [x] **B0-39 · Write application architecture ADR** — 3 h.
  - Depends: B0-30.
  - Decide presentation, application, domain, and infrastructure boundaries; include dependency rules and the limited role of repositories.
  - Acceptance: ADR records the decision, rejected alternatives, and enforceable package constraints.
  - Evidence: `docs/adr/0001-architecture.md`.
- [x] **B0-40 · Write multi-tenancy ADR** — 3 h.
  - Depends: B0-16.
  - Decide tenant context, authorization, explicit query constraints, global scopes, and the investigation status of PostgreSQL RLS.
  - Acceptance: ADR includes shared-record rules and the special `id_empresa = 83` behavior.
  - Evidence: `docs/adr/0002-multi-tenancy.md` — includes the `id_empresa = 83` shared-catalog rule and the deferred RLS decision.
- [x] **B0-41 · Write authentication migration ADR** — 3 h.
  - Depends: B0-16.
  - Define legacy AES verification, password rehash-on-login, session, reset, and account-lockout behavior.
  - Acceptance: ADR records security decisions and legacy compatibility requirements.
  - Evidence: `docs/adr/0003-authentication.md` — AES verify + rehash-on-login, kill switch, 90-day sunset.
- [x] **B0-42 · Write database and ETL ADR** — 3 h.
  - Depends: B0-07, B0-10, B0-14.
  - Decide schema ownership, migration strategy, conversion rules, quarantine, reconciliation, and sequence handling.
  - Acceptance: ADR identifies authoritative systems and prohibits undocumented data transformations.
  - Evidence: `docs/adr/0004-database-and-etl.md` — migrations as schema source of truth, conversion rules, quarantine, reconciliation gates.
- [x] **B0-43 · Write cutover and rollback ADR** — 3 h.
  - Depends: B0-07.
  - Decide authoritative writers, read routing, feature flags, transaction handling, uploads, database rollback, and application rollback.
  - Acceptance: ADR names one authoritative writer per stage and defines recovery triggers.
  - Evidence: `docs/adr/0005-cutover-and-rollback.md` — one authoritative writer per table, per-tenant flags, rollback triggers.
- [x] **B0-44 · Create domain glossary** — 4 h.
  - Depends: B0-17.
  - Define companies, employees, departments, categories, grades, scores, salary bands, percentiles, benefits, and performance terms.
  - Acceptance: glossary distinguishes legacy field names from stable domain names and is linked to modules.
  - Evidence: `docs/domain/glossary.md` — legacy identifiers, 4 open terminology questions.
- [~] **B0-45 · Document domain invariants** — 4 h.
  - Depends: B0-44, B0-24, B0-26.
  - List approved invariants for valuation, salary bands, percentiles, benefits, performance, and historical matrices.
  - Acceptance: every invariant has a source, owner, and test or golden-master reference.
  - Evidence: `docs/domain/invariants.md` — 16 invariants (V-01–V-10, M-01–M-06) with source, owner, and code/test/golden-master references. V-01–V-09 and M-01–M-06 are provisional pending B0-07/B0-11/B0-25/B0-27; V-10 is the verified architecture rule. Matrix/data rules cover localized `matriz_resultados` strings, annual-package factor/rounding, base vs monthly pay, `periodo`, benefits totals, and zero dates. Salary bands, percentiles, benefits formula, performance, and historical matrices remain explicitly not grounded.
- [x] **B0-46 · Add architectural boundary tests** — 4 h.
  - Depends: B0-39.
  - Add automated checks preventing Domain packages from depending on Laravel, HTTP, Eloquent, or infrastructure.
  - Acceptance: an intentional forbidden import causes a failing CI check.
  - Evidence: `tests/Architecture/BoundaryTest.php` — Domain only uses Domain code; Application/Infrastructure/Http allowlists enforce the ADR direction; a token scan rejects `Illuminate`, `Eloquent`, `request()`, and `DB::` references; a scanner audit covers comments/strings and `\request()` / `DB ::` variants. A deliberate `Illuminate\Support\Str` import in `App\Domain` failed both the arch and source-scan checks; the temp file was removed and the suite is green.
  - ADR discrepancy: the skeleton has no `app/Application` or `app/Infrastructure` yet, and `App\Models\User` remains under `app/Models`. Application/Infrastructure assertions are forward-looking and become active when those namespaces exist; outer-layer allowlists deliberately exclude `App\Models` so the future move is enforced. Recorded in `docs/phase0/README.md` deviations.

**Phase 0 exit:** production behavior and artifacts are understood and recoverable; the legacy UI is captured; golden masters are reproducible; architecture ADRs and domain boundaries are approved; Laravel boots against PostgreSQL.

---

## Phase 1 — PostgreSQL schema and ETL

- [~] **B1-01 · Confirm PostgreSQL data types** — 3 h.
  - Depends: B0-14.
  - Map MySQL integers, decimals, booleans, dates, enums, text, blobs, and timestamps.
  - Acceptance: conversion matrix is reviewed and committed.
  - Evidence: `docs/phase1/B1-01-data-types.md` + ignored `artifacts/phase1/b1-01-type-matrix.json`; 74 tables/1,111 columns, 15 type families. **Provisional only**; waiver **W-B1-01** (B0-10/B0-11/B0-14 bypassed). No migrations generated; live type review pending.
- [~] **B1-02 · Audit mojibake risk** — 3 h.
  - Depends: B0-10.
  - Scan candidate text tables and sample output for Latin1 and UTF-8 corruption.
  - Acceptance: clean report or exceptions are recorded per table.
  - Evidence: `docs/phase1/B1-02-encoding.md` + ignored `artifacts/phase1/b1-02-encoding-audit.json`; 117,660 text cells scanned, only 8 cells containing `??` (10 occurrences) in `archivos_subidos.nombre_archivo` and `auditoria.usuario`. **Provisional only**; waiver **W-B1-02** (B0-10/B0-11 bypassed). Live encoding re-check pending.
- [~] **B1-03 · Map zero-date values** — 2 h.
  - Depends: B0-10.
  - Find zero dates and decide NULL or legacy semantic date mapping.
  - Acceptance: field-level mapping and substitution log format exist.
  - Evidence: `docs/phase1/B1-03-zero-dates.md` + ignored `artifacts/phase1/b1-03-zero-dates.json`; 7 fields/544 cells, 3 `NOT NULL` fields need owner-approved nullability changes. **Provisional only**; waiver **W-B1-03** (B0-10/B0-11 bypassed). Live scan and owner decision pending.
- [~] **B1-04 · Map all kept tables to Laravel** — 4 h.
  - Depends: B0-14, B1-01.
  - Create table, model, primary-key, tenant-key, timestamps, and soft-delete mapping.
  - Acceptance: 41-table or verified live-table map is complete.
  - Evidence: `docs/phase1/B1-04-table-model-map.md` + ignored `artifacts/phase1/b1-04-table-model-map.json`; 36/36 keep tables mapped, 11 needs-owner unresolved, 27 dead excluded. **Provisional/partial**; waiver **W-B1-04** (B0-14 sign-off bypassed). The “41-table” target cannot be reconciled with the current 36 keep + 11 needs-owner map; no migrations generated.
- [ ] **B1-05 · Generate migrations for reference tables** — 4 h.
  - Depends: B1-04.
  - Add paises, menus, categories, frequencies, sectors, and period reference migrations.
  - Acceptance: migrations migrate:fresh cleanly and include indexes.
- [ ] **B1-06 · Generate migrations for auth tables** — 3 h.
  - Depends: B1-04.
  - Create users, empresas, permisos, token, and log tables.
  - Acceptance: auth migration set is complete and reversible.
- [ ] **B1-07 · Generate migrations for job tables** — 4 h.
  - Depends: B1-04.
  - Create departamentos, escalas, cargos, descriptions, and valuation tables.
  - Acceptance: migration set reproduces required fields and constraints.
- [ ] **B1-08 · Generate migrations for matrix tables** — 5 h.
  - Depends: B1-04.
  - Create payroll, hierarchy, results, benefits, performance, and evaluation tables.
  - Acceptance: migration set is complete and hand-reviewed.
- [ ] **B1-09 · Generate migrations for remaining kept tables** — 5 h.
  - Depends: B1-04.
  - Cover company, registration, uploads, links, glossary, laws, and remaining catalogs.
  - Acceptance: no live kept table lacks a migration.
- [ ] **B1-10 · Infer foreign keys** — 4 h.
  - Depends: B1-04.
  - Inspect joins and field names, then propose constraints.
  - Acceptance: FK list is documented with enforced/proposed status.
- [ ] **B1-11 · Add tenant-key indexes** — 3 h.
  - Depends: B1-05, B1-06, B1-07, B1-08, B1-09.
  - Add indexes on id_empresa plus the natural lookup keys used by legacy queries.
  - Acceptance: EXPLAIN reports index use for representative queries.
- [ ] **B1-12 · Implement zero-date ETL conversion** — 2 h.
  - Depends: B1-03.
  - Replace invalid MySQL dates with NULL and write substitution records.
  - Acceptance: rerun has no invalid PostgreSQL date values.
- [ ] **B1-13 · Implement encoding ETL conversion** — 4 h.
  - Depends: B1-02.
  - Convert supported fields to UTF-8 and quarantine suspected mojibake.
  - Acceptance: encoding audit reports no known corruption markers.
- [ ] **B1-14 · Build idempotent dump parser** — 5 h.
  - Depends: B1-05, B1-06, B1-07, B1-08, B1-09.
  - Parse INSERT statements safely and generate normalized staging CSV.
  - Acceptance: rerunning parser against the same dump produces identical CSV checksums.
  - Estimate: Best 3 h / Expected 5 h / Worst 10 h.
- [ ] **B1-15 · Build PostgreSQL COPY loader** — 4 h.
  - Depends: B1-14.
  - Load staging CSV using PostgreSQL COPY and transaction boundaries.
  - Acceptance: rerun clears staging target or fails before partial commit.
- [ ] **B1-16 · Add ETL dry-run mode** — 2 h.
  - Depends: B1-14.
  - Validate row shapes, foreign keys, encodings, and date values without writes.
  - Acceptance: dry run exits nonzero with a file-and-row report on failures.
- [ ] **B1-17 · Add ETL rerun reset** — 3 h.
  - Depends: B1-15.
  - Truncate staging-compatible tables in dependency-safe order.
  - Acceptance: ETL rerun yields identical row counts and checksums.
- [ ] **B1-18 · Quarantine orphan rows** — 4 h.
  - Depends: B1-15, B1-10.
  - Load orphans into a documented quarantine table or excluded report.
  - Acceptance: every orphan has a business classification.
- [ ] **B1-19 · Reconcile orphan exceptions** — 4 h.
  - Depends: B1-18.
  - Confirm keep/fix/drop for each orphan with a business owner.
  - Acceptance: zero unexplained blocking orphan records remain.
- [ ] **B1-20 · Build table row-count report** — 2 h.
  - Depends: B1-15.
  - Compare source and destination counts for every kept table.
  - Acceptance: exact-match report or documented exception exists.
- [ ] **B1-21 · Build table checksum report** — 4 h.
  - Depends: B1-15.
  - Check ordered numeric/text/date-heavy values for matrix tables.
  - Acceptance: six or all designated tables pass canonical checksums.
- [ ] **B1-22 · Implement encoding report** — 2 h.
  - Depends: B1-13.
  - Detect ?, Ã, Â, replacement characters, and invalid UTF-8.
  - Acceptance: table and column evidence is included for every finding.
- [ ] **B1-23 · Add login parity check** — 3 h.
  - Depends: B1-15, B0-16.
  - Verify ten known users and three permission profiles after migration.
  - Acceptance: login parity report passes without exposing passwords.
- [ ] **B1-24 · Create reference-data seeders** — 3 h.
  - Depends: B1-05.
  - Seed countries and known-good setup taxonomy, periods, and menus.
  - Acceptance: known tenant can be reproduced using migrate:fresh --seed.
- [ ] **B1-25 · Add migrate/seed smoke test** — 2 h.
  - Depends: B1-24.
  - Verify empty database migration and deterministic seeding.
  - Acceptance: repeatable seed run produces the same reference IDs or stable names.
- [ ] **B1-26 · Restore backup into isolated PostgreSQL** — 6 h.
  - Depends: B0-07, B1-15.
  - Restore the production backup artifact into an isolated PostgreSQL environment and run integrity checks.
  - Acceptance: restoration is documented and reproducible; source-to-destination integrity is verified.
- [ ] **B1-27 · Document collation and case-sensitivity differences** — 3 h.
  - Depends: B1-01.
  - Compare MySQL collation behavior with PostgreSQL locale behavior for identifiers, names, lookup keys, and sorting.
  - Acceptance: field-level collation rules and known case-sensitive exceptions are approved.
- [ ] **B1-28 · Document NULL and empty-string semantics** — 3 h.
  - Depends: B1-02.
  - Identify each nullable text, numeric, and date field with legacy NULL versus empty-string behavior.
  - Acceptance: conversion rules prevent unintended data or query changes.
- [ ] **B1-29 · Document decimal and rounding conversion** — 3 h.
  - Depends: B1-01.
  - Map MySQL decimal, float, and currency values to PostgreSQL precision and rounding rules.
  - Acceptance: precision, scale, and rounding fixtures are approved for matrix and valuation fields.
- [ ] **B1-30 · Implement boolean conversion** — 2 h.
  - Depends: B1-01.
  - Convert permission and char/integer boolean representations to explicit booleans.
  - Acceptance: legacy values 0/1, Y/N, and existing defaults are documented and tested.
- [ ] **B1-31 · Reconcile sequences and identity values** — 3 h.
  - Depends: B1-15.
  - Set sequences beyond migrated maximum IDs and document bigint/int decisions.
  - Acceptance: insert smoke tests use unique IDs and sequences match source behavior.
- [ ] **B1-32 · Document timestamp and timezone semantics** — 3 h.
  - Depends: B1-01.
  - Convert local timestamps, ON UPDATE behavior, audit fields, and trial dates to timestamptz or approved fields.
  - Acceptance: timezone fixtures and update behavior pass.
- [ ] **B1-33 · Reconcile SQL aggregation and grouping differences** — 4 h.
  - Depends: B1-15.
  - Test legacy aggregate, group, distinct, and join behavior against PostgreSQL counterparts.
  - Acceptance: discrepancy report includes SQL source, data, and approved conversion.
- [ ] **B1-34 · Define JSON conversion where applicable** — 2 h.
  - Depends: B1-04.
  - Identify JSON-like columns or strings and decide text versus jsonb with migration validation.
  - Acceptance: any JSON field has conversion and round-trip tests.

**Phase 1 exit:** PostgreSQL schema and ETL are reproducible and reconciled; a restored backup has passed isolated integrity verification; source/destination counts and checksums are reviewed.

---

## Phase 2 — Auth, tenancy, permissions, shell, and UI foundation

### Authentication and sessions

- [ ] **B2-01 · Create legacy users model mapping** — 3 h.
  - Depends: B1-06.
  - Map empresa, prueba, password, email, timestamps, and session fields.
  - Acceptance: test fixtures load existing users and permissions.
- [ ] **B2-02 · Implement Laravel login route** — 3 h.
  - Depends: B2-01.
  - Add form, validation, session guard, throttling, and redirect behavior.
  - Acceptance: valid and invalid credentials have expected responses.
- [ ] **B2-03 · Implement legacy password bridge** — 4 h.
  - Depends: B2-01.
  - Verify AES-CBC legacy values and rehash accepted passwords using bcrypt/Argon.
  - Acceptance: ten legacy hashes verify and become modern hashes on login.
- [ ] **B2-04 · Set password sunset flag** — 2 h.
  - Depends: B2-03.
  - Record password algorithm and migration status per user.
  - Acceptance: migrated and unmigrated users are distinguishable.
- [ ] **B2-05 · Implement logout and session cleanup** — 2 h.
  - Depends: B2-02.
  - Invalidate Laravel session and session data while recording audit events.
  - Acceptance: reused session is denied and logout state is repeatable.
- [ ] **B2-06 · Implement trial middleware** — 3 h.
  - Depends: B2-01.
  - Port prueba/trial-expiry behavior explicitly.
  - Acceptance: expired, active, and no-trial states are covered by tests.
- [ ] **B2-07 · Implement session security settings** — 2 h.
  - Depends: B2-02.
  - Regenerate IDs, set secure/HttpOnly/SameSite, and configure idle timeout.
  - Acceptance: security checklist passes in staging.
- [ ] **B2-08 · Add login throttling** — 2 h.
  - Depends: B2-02.
  - Configure IP/account limits and lockout feedback.
  - Acceptance: repeated failure test blocks further attempts temporarily.
- [ ] **B2-09 · Implement password reset decision** — 3 h.
  - Depends: B2-02.
  - Implement or remove reset according to product decision.
  - Acceptance: recorded decision and tested endpoint flow are complete.

### Tenancy and authorization

- [ ] **B2-10 · Create TenantContext middleware** — 3 h.
  - Depends: B2-02.
  - Set tenant context from authenticated empresa and validate it.
  - Acceptance: unauthenticated and missing-company requests fail safely.
- [ ] **B2-11 · Create tenant-aware model trait** — 4 h.
  - Depends: B2-10.
  - Apply global tenant scope to every model with id_empresa.
  - Acceptance: cross-tenant query returns zero rows in tests.
- [ ] **B2-12 · Add tenant write guard** — 3 h.
  - Depends: B2-11.
  - Reject create/update/delete writes targeting another tenant.
  - Acceptance: foreign-tenant mutation test returns an authorization failure.
- [ ] **B2-13 · Create Permiso model** — 3 h.
  - Depends: B1-06.
  - Preserve all permission columns and cast enforced booleans.
  - Acceptance: model round-trips legacy permission values.
- [ ] **B2-14 · Define explicit permission keys** — 2 h.
  - Depends: B2-13.
  - Replace INFORMATION_SCHEMA discovery with 22 explicit keys plus preserved extras.
  - Acceptance: every enforced legacy flag is declared once.
- [ ] **B2-15 · Create check.seccion middleware** — 3 h.
  - Depends: B2-13, B2-14.
  - Require one named permission flag per route.
  - Acceptance: denied, allowed, and missing-flag cases are tested.
- [ ] **B2-16 · Create authorization policies** — 4 h.
  - Depends: B2-15.
  - Define view/create/update/delete policy behavior for protected resources.
  - Acceptance: 22 enforced permissions map to tested policy methods.
- [ ] **B2-17 · Add route permission matrix tests** — 4 h.
  - Depends: B2-15, B2-16.
  - Run every route under three permission profiles.
  - Acceptance: exact allow/deny matrix has no unexpected 200/403 result.
- [ ] **B2-18 · Document shared catalog tenant rules** — 2 h.
  - Depends: B2-11.
  - Determine when id_empresa = 83 means a shared versus private record.
  - Acceptance: shared-record policy is explicit and tested.

### Modern app shell

- [ ] **B2-19 · Build Blade app layout** — 4 h.
  - Depends: B0-35, B2-10.
  - Add main page structure, metadata, Vite assets, flash area, and skip link.
  - Acceptance: shell passes desktop and mobile smoke tests.
- [ ] **B2-20 · Build responsive sidebar** — 4 h.
  - Depends: B2-19.
  - Add desktop sidebar and mobile drawer with active-route behavior.
  - Acceptance: keyboard and touch navigation work at supported breakpoints.
- [ ] **B2-21 · Build topbar component** — 2 h.
  - Depends: B2-19.
  - Add company/user context, profile actions, trial state, and notifications.
  - Acceptance: component exposes no unauthorized company/user data.
- [ ] **B2-22 · Build breadcrumb component** — 2 h.
  - Depends: B2-19.
  - Render module and subpage context consistently.
  - Acceptance: every module route has a valid breadcrumb.
- [ ] **B2-23 · Port menu from legacy flags** — 5 h.
  - Depends: B2-14, B2-20.
  - Replace menu.php logic with an explicit permission-aware component.
  - Acceptance: menu matches three legacy permission profiles.
- [ ] **B2-24 · Build button and action components** — 2 h.
  - Depends: B0-37.
  - Provide primary, secondary, danger, icon, loading, and disabled variants.
  - Acceptance: component showcase and axe checks pass.
- [ ] **B2-25 · Build form field components** — 4 h.
  - Depends: B0-37.
  - Create labels, help text, inline errors, date, select, checkbox, and file fields.
  - Acceptance: fields expose labels, descriptions, and error associations.
- [ ] **B2-26 · Build table wrapper** — 4 h.
  - Depends: B0-37.
  - Add search, sort, pagination, sticky header, bulk actions, and empty/loading states.
  - Acceptance: one reference table passes desktop, tablet, and mobile snapshots.
- [ ] **B2-27 · Build dialog and confirmation components** — 3 h.
  - Depends: B0-37.
  - Support delete, discard, warning, and success confirmations.
  - Acceptance: focus is trapped and restored after close.
- [ ] **B2-28 · Build toast and alert components** — 2 h.
  - Depends: B0-37.
  - Add success, warning, error, and informational states.
  - Acceptance: screen readers receive live-region announcements.
- [ ] **B2-29 · Build dashboard data summary cards** — 3 h.
  - Depends: B2-21.
  - Add role-relevant status and action cards.
  - Acceptance: data loads only for the authenticated tenant.
- [ ] **B2-30 · Replace dashboard carousel** — 4 h.
  - Depends: B2-29.
  - Create role-aware dashboard actions and setup progress.
  - Acceptance: three role prototypes pass UAT and key actions take at most two clicks.
- [ ] **B2-31 · Add route compatibility scaffold** — 2 h.
  - Depends: B2-23.
  - Expose all legacy module prefixes and `?ca=1/2` query patterns.
  - Acceptance: route checks for all 30 prefixes pass.
- [ ] **B2-32 · Add shell visual snapshots** — 3 h.
  - Depends: B2-19, B0-36.
  - Snapshot login, navigation, dashboard, and component showcase.
  - Acceptance: CI detects intentional visual changes only.
- [ ] **B2-33 · Investigate PostgreSQL RLS** — 6 h.
  - Depends: B0-40, B2-10, B2-11.
  - Evaluate RLS against Laravel connection roles, pooling, jobs, migrations, admin operations, tests, and shared catalog records.
  - Acceptance: ADR records an approve/reject decision and, if approved, a tested implementation model.
- [ ] **B2-34 · Cover tenant isolation in uploads** — 3 h.
  - Depends: B2-11.
  - Verify private storage paths, generated signed URLs, deletes, and direct access are tenant-scoped.
  - Acceptance: cross-tenant file download and delete tests fail.
- [ ] **B2-35 · Cover tenant isolation in imports** — 3 h.
  - Depends: B2-11.
  - Bind uploaded import ownership to authenticated tenant context and validate referenced tenant IDs.
  - Acceptance: foreign tenant references and files are rejected.
- [ ] **B2-36 · Cover tenant isolation in exports** — 3 h.
  - Depends: B2-11.
  - Bind export jobs and downloaded files to the authenticated tenant.
  - Acceptance: a foreign tenant cannot request or retrieve another tenant's export.
- [ ] **B2-37 · Cover tenant isolation in background jobs** — 3 h.
  - Depends: B2-10.
  - Carry and restore tenant context for queued imports, exports, and notifications.
  - Acceptance: job test verifies tenant context and rejects missing or foreign tenant context.
- [ ] **B2-38 · Cover tenant isolation in audit logs** — 3 h.
  - Depends: B2-11.
  - Add tenant constraints to audit writes and reads.
  - Acceptance: cross-tenant audit list/query tests fail.
- [ ] **B2-39 · Review Redis necessity** — 3 h.
  - Depends: B0-30.
  - Compare PostgreSQL-backed queues, database sessions, and cache needs against Redis cache/queues.
  - Acceptance: ADR states Redis purpose and operational requirements or chooses PostgreSQL-backed initial services.
- [ ] **B2-40 · Decide initial queue and session infrastructure** — 3 h.
  - Depends: B2-39.
  - Select database/Redis-backed queues and database/session/cache behavior for initial deployment.
  - Acceptance: infrastructure owner approves the operation, retention, and failure model.

**Phase 2 exit:** authentication, authorization, tenancy, application boundaries, and architecture decisions are validated; tenant isolation covers HTTP, files, imports, exports, jobs, shared records, and audit operations.

---

## Phase 3 — Catalog CRUD modules

### Shared catalog scaffold

- [ ] **B3-01 · Create resource route conventions** — 2 h.
  - Depends: B2-31.
  - Standardize index, create, store, edit, update, and delete routes.
  - Acceptance: route names and middleware are consistent across one module.
- [ ] **B3-02 · Create shared resource controller** — 4 h.
  - Depends: B3-01.
  - Provide index, store, update, delete, filter, and export hooks.
  - Acceptance: reference CRUD passes feature tests.
- [ ] **B3-03 · Create shared form request layer** — 3 h.
  - Depends: B3-02.
  - Validate and authorize create/update payloads.
  - Acceptance: invalid records are blocked and errors remain field-associated.
- [ ] **B3-04 · Create server-side DataTable action** — 4 h.
  - Depends: B2-26, B3-02.
  - Support tenant scope, search, sort, pagination, and export.
  - Acceptance: result parity and SQL binding tests pass.
- [ ] **B3-05 · Create export service** — 5 h.
  - Depends: B3-04.
  - Add Excel, PDF, print, and CSV-compatible export hooks.
  - Acceptance: export fixture matches legacy values and column set.
- [ ] **B3-06 · Create shared delete action** — 2 h.
  - Depends: B2-27, B3-02.
  - Confirm destructive action and handle in-use/dependency failures.
  - Acceptance: successful and blocked deletes have visible outcomes.
- [ ] **B3-07 · Create shared empty/loading states** — 2 h.
  - Depends: B2-26.
  - Add no-row, loading, filter-no-result, and error states.
  - Acceptance: reference module screenshots cover all states.

### Catalog module ports

- [ ] **B3-08 · Port competencias as vertical-slice candidate** — 8 h.
  - Depends: B3-07.
  - Recreate migration/model, application/domain boundaries, tenant scope, authorization, Form Requests, CRUD, Blade UI, export, feature tests, visual tests, and accessibility checks.
  - Acceptance: PostgreSQL migration, complete CRUD/export flow, tenant and permission tests, visual regression, and accessibility checks pass; the implementation is deployed to staging.
- [ ] **B3-09 · Port actividades** — 6 h.
  - Depends: B3-23.
  - Recreate activity/economic-sector catalog behavior.
  - Acceptance: parity and permission tests pass.
- [ ] **B3-10 · Port productos-servicios** — 6 h.
  - Depends: B3-23.
  - Recreate shared/global and tenant-specific record rules.
  - Acceptance: row visibility and mutation parity pass.
- [ ] **B3-11 · Port sectores** — 6 h.
  - Depends: B3-23.
  - Recreate sector and tipo_categoria mapping behavior.
  - Acceptance: taxonomy mapping and CRUD parity pass.
- [ ] **B3-12 · Port relacion-externa** — 5 h.
  - Depends: B3-23.
  - Recreate external relationship catalog.
  - Acceptance: CRUD, export, and permission tests pass.
- [ ] **B3-13 · Port frecuencias** — 5 h.
  - Depends: B3-23.
  - Recreate salary-frequency catalog.
  - Acceptance: CRUD and export parity pass.
- [ ] **B3-14 · Port links** — 5 h.
  - Depends: B3-23.
  - Recreate links of interest and signed sharing behavior.
  - Acceptance: CRUD and tenant visibility parity pass.
- [ ] **B3-15 · Port glosario** — 5 h.
  - Depends: B3-23.
  - Recreate glossary CRUD and read-only view.
  - Acceptance: CRUD and public view parity pass.
- [ ] **B3-16 · Merge leyesdocumentos modules** — 8 h.
  - Depends: B3-05, B3-23.
  - Replace both legacy law-document modules with one secure module.
  - Acceptance: legacy links redirect and all documents remain accessible.
- [ ] **B3-17 · Move laws to private storage** — 4 h.
  - Depends: B3-16.
  - Use private storage, random filenames, signed URLs, and MIME validation.
  - Acceptance: direct public URL fails and authorized PDF opens.
- [ ] **B3-18 · Port view-links** — 3 h.
  - Depends: B3-14.
  - Recreate read-only links page.
  - Acceptance: same rows and tenant scope are visible.
- [ ] **B3-19 · Port view-glosario** — 3 h.
  - Depends: B3-15.
  - Recreate read-only glossary page.
  - Acceptance: same rows and tenant scope are visible.
- [ ] **B3-20 · Port tipo_categoria setup grouping** — 5 h.
  - Depends: B3-11.
  - Recreate p_setup taxonomy tree and sector mapping.
  - Acceptance: setup tree matches legacy fixture.
- [ ] **B3-21 · Run cross-catalog export parity** — 5 h.
  - Depends: B3-08 through B3-20.
  - Export all ten modules as Excel/PDF/print.
  - Acceptance: generated fixture diff has no unexplained differences.
- [ ] **B3-22 · Run catalog visual/accessibility gate** — 5 h.
  - Depends: B3-08 through B3-20.
  - Snapshot and axe-check all catalog modules.
  - Acceptance: responsive and accessibility gates pass.
- [ ] **B3-23 · Promote the competencias implementation pattern** — 3 h.
  - Depends: B3-08.
  - Review and document the validated migration, test, UI, export, tenant, and authorization patterns for subsequent catalog modules.
  - Acceptance: subsequent task dependencies reuse an approved checklist and no competing catalog implementation pattern remains.

**Phase 3 exit:** the competencias vertical slice is deployed and proven in staging; subsequent catalog modules reuse the validated implementation pattern; all catalog modules cut over with modern UI and equivalent exports.

---

## Phase 4 — Departments, scales, cargos, descriptions, and valuation

- [ ] **B4-01 · Port departamentos model** — 3 h.
  - Depends: B2-31.
  - Recreate administrative and taller department categories.
  - Acceptance: tenant, category, and permission behavior pass tests.
- [ ] **B4-02 · Port departamentos CRUD** — 5 h.
  - Depends: B4-01.
  - Add modern create/edit/delete and legacy URL compatibility.
  - Acceptance: parity fixtures and UI gate pass.
- [ ] **B4-03 · Port escalas selection** — 6 h.
  - Depends: B4-02.
  - Recreate company size and administrative/taller scale selection.
  - Acceptance: all scale combinations match legacy fixtures.
- [ ] **B4-04 · Port cargos administrative CRUD** — 8 h.
  - Depends: B4-02.
  - Recreate cargo listing, search, grade lookup, create/update/delete.
  - Acceptance: CRUD, JSON grade lookup, and permission parity pass.
- [ ] **B4-05 · Port cargos taller CRUD** — 5 h.
  - Depends: B4-04.
  - Recreate the taller-specific cargo behavior.
  - Acceptance: parity fixture and UI gate pass.
- [ ] **B4-06 · Split cargo description data model** — 4 h.
  - Depends: B4-04.
  - Add versioned administrative and taller description records.
  - Acceptance: legacy rows map unambiguously to new records.
- [ ] **B4-07 · Build description form sections** — 6 h.
  - Depends: B4-06, B2-25.
  - Rebuild the administrative 37+ field form in logical sections.
  - Acceptance: every legacy field has a visible, named destination.
- [ ] **B4-08 · Add description conditional fields** — 4 h.
  - Depends: B4-07.
  - Implement category/type-dependent field visibility.
  - Acceptance: all legacy branches are fixture-tested.
- [ ] **B4-09 · Add description draft validation** — 3 h.
  - Depends: B4-07.
  - Separate save-draft and submit validation.
  - Acceptance: no required-field loss occurs between saves.
- [ ] **B4-10 · Port administrative description save action** — 5 h.
  - Depends: B4-09.
  - Recreate saved fields, versioning, tenant scope, and audit events.
  - Acceptance: database state matches fixture and old save flow.
- [ ] **B4-11 · Port taller description form** — 6 h.
  - Depends: B4-06, B4-10.
  - Rebuild the taller form in responsive sections.
  - Acceptance: field and save parity pass.
- [ ] **B4-12 · Add description print/PDF template** — 6 h.
  - Depends: B4-10, B4-11.
  - Create branded, paginated PDF and print layouts.
  - Acceptance: all fields appear, repeated headers work, and data parity passes.
- [ ] **B4-13 · Extract administrative valuation rules** — 8 h.
  - Depends: B4-10.
  - Implement 37-field scoring as named domain methods.
  - Acceptance: every score formula has unit tests and source references.
- [ ] **B4-14 · Implement administrative ValuationService** — 6 h.
  - Depends: B4-13.
  - Calculate totals and produce identical results for fixtures.
  - Acceptance: 20 valuation fixtures pass exactly or have approved rounding exceptions.
- [ ] **B4-15 · Build administrative valuation UI** — 6 h.
  - Depends: B4-14, B2-25.
  - Rebuild the form with sections, inline totals, validation, and save.
  - Acceptance: desktop/tablet UI and data parity pass.
- [ ] **B4-16 · Extract taller valuation rules** — 5 h.
  - Depends: B4-14.
  - Implement taller-specific factors and formulas.
  - Acceptance: rules have fixture coverage and source references.
- [ ] **B4-17 · Implement taller valuation UI** — 6 h.
  - Depends: B4-16.
  - Rebuild taller valuation and result presentation.
  - Acceptance: score and save parity pass.
- [ ] **B4-18 · Add valuation PDF template** — 4 h.
  - Depends: B4-15, B4-17.
  - Create branded valuation result PDF.
  - Acceptance: totals and factor labels match approved fixtures.
- [ ] **B4-19 · Decide nivel-empresarial disposition** — 2 h.
  - Depends: B4-02.
  - Confirm keep/drop with product owner and document links.
  - Acceptance: disposition, migration, or removal task is recorded.
- [ ] **B4-20 · Port nivel-empresarial if kept** — 4 h.
  - Depends: B4-19.
  - Recreate current behavior or mark as deprecated.
  - Acceptance: approved disposition has tests or removal evidence.
- [ ] **B4-21 · Run cargo/valuation visual gate** — 5 h.
  - Depends: B4-12, B4-15, B4-17, B4-18.
  - Test screenshots, keyboard, validation, PDF, and responsive behavior.
  - Acceptance: zero critical accessibility issues and product sign-off.
- [ ] **B4-22 · Verify valuation domain independence** — 3 h.
  - Depends: B4-14, B4-16.
  - Add architectural tests proving valuation rules do not import Laravel, HTTP, Eloquent, or infrastructure packages.
  - Acceptance: valuation fixtures and boundary/invalid-input tests run as pure unit tests.

**Phase 4 exit:** job architecture and valuation rules are independently tested; every legacy field and valuation formula has reviewed behavior and modern forms.

---

## Phase 5 — Matrices and performance evaluation

### Reusable calculation services

- [ ] **B5-01 · Document salary-band formulas** — 4 h.
  - Depends: B0-27.
  - Record min/median/max, interpolation, grade, and null behavior.
  - Acceptance: formula specification is owner-approved.
- [ ] **B5-02 · Implement SalaryBandService** — 6 h.
  - Depends: B5-01.
  - Add the salary-band calculation with named methods.
  - Acceptance: fixture suite passes and edge cases are tested.
- [ ] **B5-03 · Document percentile formulas** — 3 h.
  - Depends: B0-27.
  - Define 75/50-75/25-50/<25 bands and rounding.
  - Acceptance: specification and fixtures are owner-approved.
- [ ] **B5-04 · Implement PercentileService** — 5 h.
  - Depends: B5-03.
  - Recreate percentile calculations and filtering.
  - Acceptance: legacy fixtures match exactly.
- [ ] **B5-05 · Document indicator formulas** — 4 h.
  - Depends: B0-27.
  - Define salary/sales, salary/budget, and regression behavior.
  - Acceptance: equations and edge cases are documented.
- [ ] **B5-06 · Implement IndicatorService** — 6 h.
  - Depends: B5-05.
  - Recreate indicators and regression with stable decimal behavior.
  - Acceptance: fixture suite matches legacy values.
- [ ] **B5-07 · Add chart data resource layer** — 4 h.
  - Depends: B5-02, B5-04, B5-06.
  - Return Chart.js-compatible labels, datasets, and accessible summary text.
  - Acceptance: chart JSON snapshots pass parity fixtures.

### Matrix modules

- [ ] **B5-08 · Port matriz-nomina import** — 6 h.
  - Depends: B4-04.
  - Support the existing Excel template and report row-level errors.
  - Acceptance: valid, invalid, duplicate, and missing rows are covered.
- [ ] **B5-09 · Port matriz-nomina CRUD** — 6 h.
  - Depends: B5-08.
  - Recreate matrix list/edit/filter behavior.
  - Acceptance: import and CRUD parity pass.
- [ ] **B5-10 · Build matriz-nomina chart and modern UI** — 5 h.
  - Depends: B5-09, B5-07.
  - Add filters, summary cards, chart, export, and empty/error states.
  - Acceptance: visual and accessibility gate pass.
- [ ] **B5-11 · Port matriz-jerarquizacion** — 8 h.
  - Depends: B5-02, B5-09.
  - Recreate matrix, bands, and chart.
  - Acceptance: 20 fixtures and charts pass.
- [ ] **B5-12 · Port matriz-resultados** — 8 h.
  - Depends: B5-11.
  - Split broad legacy page into matrix/result-focused components.
  - Acceptance: rows, filters, calculations, and exports match fixtures.
- [ ] **B5-13 · Port percentiles page** — 5 h.
  - Depends: B5-04.
  - Recreate 651-line legacy page with modern filters and chart.
  - Acceptance: percentile outputs and UI gate pass.
- [ ] **B5-14 · Port indicadores page** — 6 h.
  - Depends: B5-06.
  - Recreate 901-line legacy indicators page.
  - Acceptance: indicator and regression fixtures pass.
- [ ] **B5-15 · Port matriz-beneficios** — 8 h.
  - Depends: B5-02.
  - Recreate levels, periods, costs, budget, and detail behavior.
  - Acceptance: benefits fixtures match and permissions pass.
- [ ] **B5-16 · Port beneficios catalog** — 4 h.
  - Depends: B5-15.
  - Recreate benefit catalog separately from matrix calculations.
  - Acceptance: catalog CRUD and matrix references pass.
- [ ] **B5-17 · Port matriz-desempeno** — 7 h.
  - Depends: B5-09.
  - Recreate performance matrix, filters, and charts.
  - Acceptance: fixture outputs and UI gate pass.
- [ ] **B5-18 · Port evaluation task and competency model** — 5 h.
  - Depends: B5-17.
  - Map evaluations, competencies, tasks, objectives, and employee records.
  - Acceptance: database mapping and authorization are complete.
- [ ] **B5-19 · Port evaluacion_desempeno import** — 5 h.
  - Depends: B5-18.
  - Add existing Excel/CSV import and row-level errors.
  - Acceptance: valid and invalid import fixtures pass.
- [ ] **B5-20 · Port evaluacion_desempeno list and evaluation pages** — 6 h.
  - Depends: B5-19.
  - Recreate worker evaluation, competency, and task screens with responsive states.
  - Acceptance: evaluation list and read/edit screens reproduce legacy data and authorization.
- [ ] **B5-28 · Implement evaluacion_desempeno save and approval actions** — 5 h.
  - Depends: B5-20.
  - Recreate save, update, repeat-evaluation, and any approval/task transitions with transaction boundaries.
  - Acceptance: 20 per-worker fixture saves reproduce legacy state and invalid transitions are rejected.
- [ ] **B5-21 · Create accessible chart wrappers** — 5 h.
  - Depends: B5-07.
  - Add legends, tooltips, export controls, summary text, and empty states.
  - Acceptance: each matrix chart meets keyboard and screen-reader checks.
- [ ] **B5-22 · Run matrix visual pass** — 6 h.
  - Depends: B5-10 through B5-21, B5-28.
  - Compare charts and dashboards and approve intentional modernization.
  - Acceptance: product-owner visual and data approval is recorded.
- [ ] **B5-23 · Run full matrix golden-master suite** — 6 h.
  - Depends: B5-22.
  - Execute all valuation, payroll, hierarchy, benefit, and performance fixtures.
  - Acceptance: 100% match or every exception is signed off.
- [ ] **B5-24 · Document historical matrix invariants** — 4 h.
  - Depends: B0-45, B5-23.
  - Define invariants for historical periods, salary-frequency changes, missing values, rounding, and benefit/performance calculations.
  - Acceptance: every invariant has source references, owner approval, unit tests, and golden-master coverage.
- [ ] **B5-25 · Verify calculation services are infrastructure-independent** — 4 h.
  - Depends: B5-02, B5-04, B5-06, B5-24.
  - Add architectural tests and pure unit tests for salary bands, percentiles, indicators, benefits, and performance calculations.
  - Acceptance: domain calculations run without Laravel, HTTP, database, or storage dependencies.
- [ ] **B5-26 · Add calculation boundary and invalid-input tests** — 5 h.
  - Depends: B5-24.
  - Test null, zero, negative, boundary, missing, duplicate, and extreme values for every calculation service.
  - Acceptance: invalid inputs fail explicitly or have approved legacy-compatible behavior.
- [ ] **B5-27 · Reconcile salary-frequency historical behavior** — 4 h.
  - Depends: B5-24.
  - Capture historical period and salary-frequency changes and verify their effect on matrices.
  - Acceptance: historical fixture results are approved with intermediate values documented.

**Phase 5 exit:** matrix calculations are reproducible and approved; all critical formula services are independently testable and have documented rounding, missing-value, and historical behavior.

---

## Phase 6 — Users, company, onboarding, audit, and cleanup

- [ ] **B6-01 · Port usuario list and CRUD** — 6 h.
  - Depends: B2-15.
  - Recreate tenant-scoped users and profile fields.
  - Acceptance: CRUD and cross-tenant tests pass.
- [ ] **B6-02 · Build permission editor** — 8 h.
  - Depends: B6-01, B2-14.
  - Add exact legacy flag editing while preserving undeclared columns.
  - Acceptance: three profile fixtures write exact flag rows.
- [ ] **B6-03 · Add permission editor audit trail** — 3 h.
  - Depends: B6-02.
  - Record actor, affected user, before/after values, and time.
  - Acceptance: every permission change produces an immutable audit event.
- [ ] **B6-04 · Port empresa profile form** — 6 h.
  - Depends: B2-25.
  - Recreate company profile and multi-step layout.
  - Acceptance: field parity and UI UAT pass.
- [ ] **B6-05 · Port insert-empresa onboarding** — 8 h.
  - Depends: B6-04.
  - Recreate empty-menu tenant setup and initial reference data.
  - Acceptance: new tenant reaches the dashboard in one pass.
- [ ] **B6-06 · Add registration validation** — 3 h.
  - Depends: B6-05.
  - Add server-side signup and trial-date behavior.
  - Acceptance: invalid and duplicate registrations are rejected.
- [ ] **B6-07 · Add email verification** — 4 h.
  - Depends: B6-06.
  - Implement signed verification, resend, expiry, and confirmed state.
  - Acceptance: verification and resend flows pass feature tests.
- [ ] **B6-08 · Port perfil-usuario** — 4 h.
  - Depends: B6-01.
  - Recreate profile view/edit and password update behavior.
  - Acceptance: profile and cross-tenant tests pass.
- [ ] **B6-09 · Create unified audit event table** — 3 h.
  - Depends: B1-06.
  - Store login, logout, create, update, delete, and permission events.
  - Acceptance: migration and event schema are complete.
- [ ] **B6-10 · Add login/logout audit events** — 3 h.
  - Depends: B6-09, B2-02, B2-05.
  - Record actor, IP, tenant, outcome, and timestamp.
  - Acceptance: success and failure events appear in the audit table.
- [ ] **B6-11 · Add write audit events** — 5 h.
  - Depends: B6-09.
  - Record protected CRUD and matrix mutations.
  - Acceptance: each audited mutation has before/after or action details.
- [ ] **B6-12 · Build audit log viewer** — 4 h.
  - Depends: B6-11.
  - Add tenant-scoped, permission-protected filtering and export.
  - Acceptance: cross-tenant audit records are inaccessible.
- [ ] **B6-13 · Remove dead legacy files** — 2 h.
  - Depends: B0-02.
  - Archive or remove menu2, class.menu, destroy_session, and dead CSS/CRUD files.
  - Acceptance: deletion list is approved and no route references remain.
- [ ] **B6-14 · Remove dead legacy routes** — 3 h.
  - Depends: B6-13.
  - Remove or redirect unported dead modules.
  - Acceptance: HTTP route inventory has no orphan or 404 admin entry.
- [ ] **B6-15 · Run account/onboarding visual gate** — 4 h.
  - Depends: B6-01 through B6-08.
  - Snapshot desktop/mobile flows and run axe checks.
  - Acceptance: visual and accessibility sign-off is recorded.

**Phase 6 exit:** account management, onboarding, permissions, audit, and dead-route cleanup are operational and tenant-protected in Laravel.

---

## Phase 7 — QA, cutover, decommission, and handover

### Automated quality gates

- [ ] **B7-01 · Cover all released routes** — 6 h.
  - Depends: all prior module tasks.
  - Add smoke tests for route, auth, tenant, permission, and 404 behavior.
  - Acceptance: route inventory has a feature test or explicit legacy fallback.
- [ ] **B7-02 · Add two-tenant cross-leak test** — 4 h.
  - Depends: B7-01.
  - Prove all models, routes, uploads, and exports reject foreign tenants.
  - Acceptance: suite has zero cross-tenant read/write cases.
- [ ] **B7-03 · Run full golden-master suite** — 6 h.
  - Depends: B5-23.
  - Execute every fixture and export canonical report.
  - Acceptance: 100% match or signed exception issue exists.
- [ ] **B7-04 · Run SQL interpolated query review** — 3 h.
  - Depends: B0-15.
  - Verify every legacy SQL replacement uses bindings.
  - Acceptance: review result has no new concatenated SQL input.
- [ ] **B7-05 · Confirm every legacy module disposition** — 3 h.
  - Depends: B7-01.
  - Classify ported, archive, redirect, or intentionally removed.
  - Acceptance: module inventory has no unclassified entry.

### Performance and UAT

- [ ] **B7-06 · Add matrix performance fixtures** — 3 h.
  - Depends: B5-23.
  - Load representative matrix, chart, import, and export data.
  - Acceptance: k6/ab scenarios are reproducible.
- [ ] **B7-07 · Measure matrix P95** — 4 h.
  - Depends: B7-06.
  - Verify server-side P95 is below 1.5 seconds.
  - Acceptance: report shows passed budget or named optimization task.
- [ ] **B7-08 · Measure LCP** — 3 h.
  - Depends: B7-06.
  - Verify LCP remains below 2.5 seconds on key routes.
  - Acceptance: Lighthouse report meets the performance budget.
- [ ] **B7-09 · Run import/export load tests** — 4 h.
  - Depends: B7-06.
  - Test CSV, Excel, PDF, and print under representative data volume.
  - Acceptance: no stalled jobs or partial export is accepted.
- [ ] **B7-10 · Run administrative UAT** — 6 h.
  - Depends: B7-03.
  - Exercise setup, cargos, valuation, matrix, and users with real tenant staff.
  - Acceptance: role sign-off and issue list are documented.
- [ ] **B7-11 · Run taller/factory UAT** — 6 h.
  - Depends: B7-03.
  - Exercise taller departments, descriptions, valuations, and matrices.
  - Acceptance: role sign-off and issue list are documented.
- [ ] **B7-12 · Run onboarding UAT** — 4 h.
  - Depends: B6-15.
  - Exercise registration, company setup, users, and first dashboard.
  - Acceptance: tenant owner can complete setup unassisted.
- [ ] **B7-13 · Run cross-device UI pass** — 6 h.
  - Depends: all module UI gates.
  - Verify common desktop, tablet, and mobile sizes.
  - Acceptance: key flows pass without clipping or unusable controls.
- [ ] **B7-14 · Run accessibility pass** — 6 h.
  - Depends: B7-13.
  - Verify WCAG 2.2 AA, keyboard, focus, labels, contrast, and screen-reader names.
  - Acceptance: no critical or serious issues remain.

### Cutover and decommission

- [ ] **B7-15 · Create per-tenant feature flags** — 4 h.
  - Depends: B2-31.
  - Store module states and default behavior for each tenant.
  - Acceptance: flag change applies or reverts one module in isolation.
- [ ] **B7-16 · Document module cutover steps** — 4 h.
  - Depends: B7-15.
  - Add precheck, switch, smoke test, observe, and rollback commands.
  - Acceptance: another operator can execute runbook in staging.
- [ ] **B7-17 · Document database cutover steps** — 4 h.
  - Depends: B1-25.
  - Define final dump, ETL, verification, DNS/proxy switch, and fallback.
  - Acceptance: cutover and data reconciliation steps are signed off.
- [ ] **B7-18 · Drill module rollback** — 3 h.
  - Depends: B7-16.
  - Switch, smoke test, and revert a module in staging.
  - Acceptance: rollback completes in less than five minutes.
- [ ] **B7-19 · Drill database rollback** — 4 h.
  - Depends: B7-17.
  - Restore or route fallback to the last verified data state.
  - Acceptance: staging database and app recovery pass.
- [ ] **B7-20 · Add production monitoring** — 4 h.
  - Depends: B7-15.
  - Monitor errors, latency, queues, database, disk, and failed exports.
  - Acceptance: alert test reaches owner and runbook.
- [ ] **B7-21 · Freeze legacy writes before cutover** — 3 h.
  - Depends: B7-17.
  - Confirm dual-write prohibition and maintenance-window process.
  - Acceptance: cutover order makes exactly one system the writer.
- [ ] **B7-22 · Run production cutover** — 1 day.
  - Depends: B7-14, B7-18, B7-19, B7-20, B7-21, B7-52.
  - Switch modules and database according to the signed runbook.
  - Acceptance: no P1 incident and smoke routes pass.
- [ ] **B7-23 · Run 4-week parallel observation** — 20 workdays.
  - Depends: B7-22.
  - Operate under the owner matrix: modern Laravel is preferred as writer only for switched modules; legacy remains the authoritative writer for unswitched modules, with no dual writes.
  - Monitor errors, response time, calculations, uploads, and data divergence.
  - Acceptance: four-week operation follows B7-51; two consecutive stable weeks have no blocking defect.
- [ ] **B7-24 · Archive legacy application** — 3 h.
  - Depends: B7-23.
  - Store source and database snapshot outside the served repository.
  - Acceptance: archive checksum and retention owner are documented.
- [ ] **B7-25 · Rotate final production secrets** — 3 h.
  - Depends: B7-22.
  - Rotate database, sessions, mail, storage, and third-party secrets.
  - Acceptance: old credentials fail and secret scanner passes.
- [ ] **B7-26 · Make legacy unreachable** — 2 h.
  - Depends: B7-24.
  - Remove legacy PHP routes and replace them with redirects or archive-only access.
  - Acceptance: public probes cannot execute legacy application code.
- [ ] **B7-27 · Remove legacy source from web root** — 2 h.
  - Depends: B7-26.
  - Delete legacy deployment files only after archive verification.
  - Acceptance: web root contains no legacy PHP or secret file.
- [ ] **B7-28 · Write architecture handover** — 4 h.
  - Depends: B7-22.
  - Document architecture, deployment, tenancy, auth, ETL, jobs, and recovery.
  - Acceptance: another developer can deploy and troubleshoot staging.
- [ ] **B7-29 · Write permission handover** — 3 h.
  - Depends: B6-03.
  - Document permission flags, policy mapping, and route protections.
  - Acceptance: developer can add a protected route safely.
- [ ] **B7-30 · Write matrix formula handover** — 5 h.
  - Depends: B5-23.
  - Document every formula, rounding rule, source, and fixture.
  - Acceptance: another developer can fix a matrix defect using tests and docs.
- [ ] **B7-31 · Run unassisted fix drill** — 4 h.
  - Depends: B7-28, B7-29, B7-30.
  - Have a second developer ship a small tested change to staging.
  - Acceptance: developer completes deploy and test without original author intervention.
- [ ] **B7-32 · Implement queue architecture** — 5 h.
  - Depends: B2-40.
  - Configure worker processes, queues, jobs, timeouts, and the selected PostgreSQL/Redis backing service.
  - Acceptance: staging can run a representative import/export job with documented operation limits.
- [ ] **B7-33 · Implement long-running import and export jobs** — 6 h.
  - Depends: B7-32.
  - Move large imports and exports off synchronous requests with progress and artifact handling.
  - Acceptance: job completion, timeout, partial failure, and download behavior are tested.
- [ ] **B7-34 · Implement job retries and failure handling** — 4 h.
  - Depends: B7-32.
  - Define retry counts, backoff, terminal failures, notifications, and operator replay.
  - Acceptance: transient and permanent failures have separate observable outcomes.
- [ ] **B7-35 · Enforce idempotent background jobs** — 5 h.
  - Depends: B7-33.
  - Use stable job keys and repeat-safe insert/update behavior for imports and exports.
  - Acceptance: replaying representative jobs produces no duplicate data or files.
- [ ] **B7-36 · Add dependency vulnerability scanning** — 3 h.
  - Depends: B0-34.
  - Scan Composer, Node, container, and CI dependencies and define severity policy.
  - Acceptance: CI blocks critical/high findings according to the approved policy.
- [ ] **B7-37 · Add application error tracking** — 3 h.
  - Depends: B7-20.
  - Configure production exception, queue, and release tracking without secret or payload disclosure.
  - Acceptance: test exception reaches the alert system with environment and release context.
- [ ] **B7-38 · Define production log retention** — 2 h.
  - Depends: B7-20.
  - Define log levels, redaction, retention, access, and incident export behavior.
  - Acceptance: logging owner approves a documented retention and security policy.
- [ ] **B7-39 · Define audit and data retention policies** — 3 h.
  - Depends: B6-09.
  - Define audit event retention, business-record retention, deletion, archive, and legal hold requirements.
  - Acceptance: policy owner approves retention periods and purge/deletion procedures.
- [ ] **B7-40 · Create module ownership matrix** — 4 h.
  - Depends: B7-05, B7-15.
  - Record legacy or Laravel as authoritative for reads and writes for every module and shared table.
  - Acceptance: no table or module has two write owners during a migration stage.
- [ ] **B7-41 · Decide data synchronization strategy** — 4 h.
  - Depends: B7-40.
  - Determine cutover-time final reconciliation and prohibit dual writes unless synchronization is explicitly justified and tested.
  - Acceptance: ADR records the selected no-dual-write or justified synchronization pattern.
- [ ] **B7-42 · Analyze cutover rollback data loss** — 4 h.
  - Depends: B7-17, B7-40.
  - Identify transactions and uploads created after cutover that would be lost or conflict during rollback.
  - Acceptance: loss and recovery procedures are approved for every module.
- [ ] **B7-43 · Run cutover rehearsal** — 1 day.
  - Depends: B7-16, B7-17, B7-18, B7-19.
  - Rehearse module switch, final data reconciliation, smoke tests, and rollback in staging.
  - Acceptance: rehearsal is timed, operators follow the runbook, and defects have owners.
- [ ] **B7-44 · Implement cutover recovery verification** — 4 h.
  - Depends: B7-43.
  - Verify counts, checksums, uploads, generated files, user sessions, and representative transactions after rehearsal.
  - Acceptance: recovery report proves staging returned to a consistent state.
- [ ] **B7-45 · Document production deployment strategy** — 4 h.
  - Depends: B7-20.
  - Choose rolling, maintenance-window, reverse-proxy, or blue-green deployment and required health checks.
  - Acceptance: deployment runbook has prechecks, execution, validation, and rollback.
- [ ] **B7-46 · Reconcile uploads and generated files** — 4 h.
  - Depends: B7-08, B7-40.
  - Compare source/private files with destination storage and test signed URLs after cutover.
  - Acceptance: file inventory has no unexplained missing or duplicate artifact.
- [ ] **B7-47 · Define RPO and RTO** — 2 h.
  - Depends: B7-17.
  - Record recovery-point and recovery-time targets for database, files, and application.
  - Acceptance: product and infrastructure owners approve measurable RPO/RTO targets.
- [ ] **B7-48 · Perform backup restoration drill** — 6 h.
  - Depends: B7-26, B7-47.
  - Restore database and private files into isolated staging within approved RPO/RTO targets.
  - Acceptance: restored application passes integrity, login, and representative feature smoke tests.
- [ ] **B7-49 · Define database migration rollback strategy** — 3 h.
  - Depends: B1-25, B7-17.
  - Record reversible migrations, irreversible transformations, restore points, and application incompatibility constraints.
  - Acceptance: database rollback differs explicitly from application rollback and is testable.
- [ ] **B7-50 · Create incident response procedure** — 4 h.
  - Depends: B7-20, B7-37.
  - Define severity levels, contacts, containment, communications, evidence preservation, recovery, and postmortem.
  - Acceptance: staged alert exercise reaches owners and creates a documented incident record.
- [ ] **B7-51 · Clarify observation-period ownership** — 2 h.
  - Depends: B7-40, B7-41.
  - Define whether the four-week period is monitoring-only or permits legacy read/write operation; preserve one writer by module.
  - Acceptance: runbook states authoritative system, read route, write route, and rollback behavior for every day of observation.
- [ ] **B7-52 · Update cutover dependencies** — 2 h.
  - Depends: B7-42, B7-43, B7-44, B7-46, B7-51.
  - Link production cutover only after rehearsal, data-loss analysis, file reconciliation, and monitoring design are complete.
  - Acceptance: B7-22 dependency is explicit and no cutover blocker is omitted.

**Phase 7 exit:** production migration, recovery, observation, decommissioning, and handover are complete; database and application rollback models are verified separately.
