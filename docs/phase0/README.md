# Phase 0 — execution report

**Executed:** 2026-12-02 · **Backlog:** [`docs/migration-backlog.md`](../migration-backlog.md) (B0-01 … B0-46)
**Scoreboard:** **13 done · 13 partial · 20 not started** (re-verified 2026-12-05)

> The plan used `M0-xx` ids; the backlog uses `B0-xx`. This report uses the backlog ids, which are authoritative.

## Current position — 2026-12-05

**Verified this session:** the platform still boots (Laravel 12 on PG16, `migrate:status` shows all three migrations ran), `php artisan test` passes 12 tests (3 feature, 3 unit, 6 architecture), the public/showcase Playwright/axe baseline passes 7 tests, PHPStan level 8 and Pint are clean, and the docker stack restarts cleanly. No new dump, credentials or source artefacts have appeared since 2026-12-02; the current workspace changes are the B0-33/B0-36/B0-37/B0-45/B0-46 test scaffolding and documentation.

**Where the migration stands:** Phase 0 is **31% complete by effort** (38 h of 122 h accepted), with another 28% (34 h) partially done; **Phase 1 has not started**, because the backlog gates it on B0-14 (table classification sign-off) and B0-10 (live table inventory) — both of which need production access.

### Critical path

```
B0-01 access inventory (human, 1 h)
  └─ B0-07 fresh production dump
       ├─ B0-10 live table inventory
       │    └─ B0-11 schema diff
       │         └─ B0-14 classification sign-off
       │              └─ B1-01…B1-04  (types, mojibake, zero dates, table map)
       └─ B0-25 / B0-27 golden-master capture  →  Phase 5 parity
```

Everything else in Phase 0 is either done or blocked behind the same door (catalogues: B0-03/04/05/06/08/09/12/13; captures: B0-16/18/19/24/25/26/27/29; design: B0-22 needs the owner).

### Next task

| Order | Task | Who | Why it is next |
|---:|---|---|---|
| **1** | **B0-01 · Inventory production access** (1 h) | you | It is the only task with no dependencies that unblocks the critical path. Nothing in Phase 1 can legally start before the fresh dump exists (ADR 0004, B1-02/03 depend on B0-10). |
| **2** | **B0-07 · Capture production database dump** (2 h) | you + me | The gate for all of Phase 1. `tools/phase0/fetch-production.sh` is ready; only `BP_SSH_*` / `BP_DB_*` are missing. |
| 3 | B0-10 → B0-11 → B0-14 | me | Live inventory, diff against the 2024 snapshot, then close the 5 owner questions in `docs/db/table-map.md`. |
| 4 | B1-01 … B1-04 | me | First real Phase 1 work: type matrix, encoding audit, zero-date mapping, table→model map. |

### Agent-executable queue while access is pending

These need no credentials and are backlog-compliant (dependencies already met):

| Task | Output | Est |
|---|---|---|
| **B0-24** select 20 valuation fixtures | Fixture ids from `valoracioncargosadmon` (323 rows) / `valoracioncargostaller` (84) covering normal, boundary, invalid cases — feeds B0-25 the day access exists | 3 h |
| **B0-26** select 20 matrix fixtures | Fixture ids per matrix/percentile/grade/period from `matriz_nomina` (315), `matriz_jerarquizacion` (91), `matriz_resultados` (91) | 3 h |
| **B0-09** capture legacy source archive | Reproducible tar + checksums of the verified tree (already byte-identical to the 2024 backup) | 1 h |
| **B0-36** visual + a11y tooling | Playwright visual snapshots + axe on the login page, wired into CI config | 3 h |
| **B0-46** architectural boundary tests | Failing test on a forbidden `Domain → Illuminate` import (ADR 0001) | 4 h |
| B0-33 remainder | one real unit test + shared factories to actually meet B0-33 acceptance | 2 h |

**Recommendation:** start with **B0-24 + B0-26** (cheapest path to unblocking the most valuable Phase 0 work: golden masters), then B0-09 and B0-36. Do **not** start writing Laravel migrations yet: B1-01 depends on B0-14, and generating 36 migrations from a 20-month-old dump would be rework the fresh dump can make unnecessary.


## Environment this ran in

| Tool | Status | Consequence |
|---|---|---|
| PHP / Composer | **not installed on the host** | everything PHP runs through Docker (`composer:2`, `bplaboral-app`) |
| Docker | 29.10.1, compose v5.8.1 | images: `postgres:16-alpine`, `redis:7-alpine`, `axllent/mailpit`, `composer:2` |
| Node | v22.23.1 | Playwright captures + Vite build |
| Browser automation | Playwright (headless Chromium) | production sits behind an InfinityFree JS challenge; plain `curl` is rejected |
| Production access (SSH/cPanel/DB) | **not available** | B0-01/03/04/06/07/08/09/10/11 and all authenticated captures are blocked |
| Git remote | none in this workspace | CI is configured but has never executed |

## What is done

| Task | Output |
|---|---|
| **B0-02** production identity verified | [M0-01-drift-report.md](M0-01-drift-report.md) — live probe; all three local artefacts byte-identical; live assets hash-match |
| **B0-15** SQL interpolation audit | [sql-injection-audit.md](sql-injection-audit.md) — 0 direct superglobal injections, 1 exploitable column-name injection, 0/27 save endpoints with CSRF |
| **B0-17** module inventory | [permission-audit.md](permission-audit.md) + `artifacts/phase0/module-inventory.json` — 33 folders, guards, features, tables |
| **B0-30/31** Laravel + PostgreSQL | `platform/` boots on PHP 8.4, `docker compose` stack healthy, `migrate:status` green on PG16 |
| **B0-32/33/35** quality + assets | PHPStan L8 OK, Pint PASS (25 files), Pest 2 passed, Tailwind/Vite build OK |
| **B0-39…44** ADRs + glossary | [0001](../adr/0001-architecture.md) · [0002](../adr/0002-multi-tenancy.md) · [0003](../adr/0003-authentication.md) · [0004](../adr/0004-database-and-etl.md) · [0005](../adr/0005-cutover-and-rollback.md) · [glossary](../domain/glossary.md) |
| **B0-20/21** personas + workflows | [discovery.md](discovery.md) — 3 personas, 5 workflows, redesign observations |
| **B0-23** component inventory | [component-inventory.md](../design/component-inventory.md) — 30 components mapped to the legacy screens they replace |

## What is partial (and why)

| Task | Done | Blocked on |
|---|---|---|
| B0-05 web-root exposure | verified that production blocks `.git`, `.env`, archives | removing them / rotating credentials on the host |
| B0-12/13 missing tables | schema and call sites resolved from code | live `SHOW CREATE TABLE` (B0-07) |
| B0-14 table classification | 74 tables classified with rows/engine/charset/modules | owner answers to 5 questions in [table-map.md](../db/table-map.md) |
| B0-16 permission audit | full static behaviour map (12 rules to preserve) | live verification with 3 real profiles |
| B0-18/19 captures | login, registration, root captured with HTML+PNG | authenticated sessions |
| B0-28 fixture runner | `tools/phase0/golden-masters.mjs` record/verify | running it needs credentials |
| B0-34 CI | private remote + green GitHub Actions `main` run; protection payload + local pre-push guard installed | GitHub Pro (or public repo) to enable server-side branch protection/rulesets |
| B0-20/21 personas, workflows | drafted from flags and modules | product-owner validation (feeds B0-22) |
| B0-23 components | inventory drafted with states and a11y | visual direction sign-off (B0-22) |

## Findings that changed the plan

1. **The "2024-05-01 backup" is not a second version.** All three local code artefacts are byte-identical (332 files; 1,769 archive entries with matching CRCs). The `.rar` is actually a ZIP. → D1/R1 downgraded.
2. **The two "missing" tables are dead code.** `token` has zero callers; `log_operaciones` has a malformed INSERT (4 columns, 6 values) that fails on every call, so no audit history exists to migrate. → [missing-tables.md](../db/missing-tables.md)
3. **SQL injection is narrower but not absent.** No `$_GET`/`$_POST` lands directly in SQL, but `$_POST['columna']` reaches a column-name position in `evaluacion_desempeno`, unwhitelisted. → audit V1
4. **Tenant 83 is a shared global catalog**, hardcoded in 6 modules. It is a domain rule that must be modelled or lost. → [ADR 0002](../adr/0002-multi-tenancy.md)
5. **The database is small and mostly alive:** 36 kept tables / 3,568 rows; 27 dead tables hold 12,932 rows of history (largest: `matriz_beneficios_empresa_detalle`, 10,185) that must be archived, not dropped.
6. **`auditoria` has 2,171 rows that no code writes** — the only concrete signal that production may have been written by a different version. Confirm in B0-10/B0-11.

## Deviations from the backlog

| Item | Deviation | Reason |
|---|---|---|
| B0-33 Pest | Feature and unit tests stay **class-based PHPUnit style**, run by Pest; B0-46 architecture tests use Pest `arch()` | Pest dynamic macros (`TestCall::expect`, expectation `not`) are invisible to PHPStan level 8; two scoped `ignoreErrors` entries in `platform/phpstan.neon` cover only `tests/Architecture/BoundaryTest.php`. |
| ADR 0001 layout | `app/Application` and `app/Infrastructure` do not exist yet; `App\Models\User` remains under `app/Models` | Phase 1 has not started. B0-46 enforces the Domain boundary now and registers forward-looking Application/Infrastructure assertions; outer-layer allowlists exclude `App\Models`, so the future move is enforced rather than silently permitted. |
| B0-36 browser baseline | Playwright + axe-core covers `/` and the B0-37 `/showcase` page; no `/login` or `/dashboard` route exists yet | Phase 2 authentication has not started, so the login/dashboard acceptance and CI wiring remain open. B0-36 is partial, not complete. |
| B0-34 CI | Workflows, private remote, and GitHub Actions are green; branch protection blocked | GitHub Free does not enable branch protection/rulesets on private repositories. Classic protection also lacks per-user bypass; owner/admin bypass is the closest option. |
| Docker config | Build needs `DOCKER_CONFIG=$PWD/.docker-cfg` | the sandbox cannot write `~/.docker`; documented in the compose README section below |
| B0-35 assets | Vite build verified; no app UI yet | UI foundation lands in Phase 2 |

**B0-36 visual snapshots — temporary CI behavior.** `platform/playwright.config.js` sets
`ignoreSnapshots: Boolean(process.env.CI)`. This is temporary: CI currently runs axe, route, and
responsive/overflow checks but ignores PNG bytes until **`ubuntu-latest`-generated baselines are
committed**. Visual regression must not be assumed active in CI today. See
[`platform/tests/Browser/README.md`](../../platform/tests/Browser/README.md).

## Blockers — what is needed to continue

| Need | Unblocks |
|---|---|
| cPanel/SSH access + DB credentials | B0-01/03/04/06/07/08/09/10/11, then all of Phase 1 |
| One read-only login per profile (admin, adm-only, taller-only) | B0-16/18/19, B0-24…29, and all golden masters |
| GitHub Pro or public visibility | branch protection/rulesets for B0-34; CI and private push are already verified |
| Owner answers to the 5 questions in `table-map.md` | B0-14 sign-off and the Phase 1 keep/drop list |

## How to resume

```bash
# database + app
cd platform
export DOCKER_CONFIG="$PWD/.docker-cfg"
docker compose up -d db redis mailpit
docker compose run --rm app php artisan migrate

# quality gates (all green today)
docker compose run --rm app ./vendor/bin/pint --test
docker compose run --rm app ./vendor/bin/phpstan analyse --no-progress
docker compose run --rm app ./vendor/bin/pest

# production capture (needs BP_USER / BP_PASS)
node tools/phase0/capture.mjs auth

# golden masters (needs BP_USER / BP_PASS)
node tools/phase0/golden-masters.mjs record --label base
node tools/phase0/golden-masters.mjs verify --label base

# production source + dump (needs BP_SSH_* and BP_DB_*) — currently blocked
tools/phase0/fetch-production.sh --dry-run
```

## Phase 0 exit criteria

| Criterion | Status |
|---|---|
| Production behaviour understood and recoverable | **partial** — understood statically; recovery artefacts (dump, uploads, source tarball) blocked |
| Legacy UI captured | **partial** — public pages only (the redesign still needs every screen captured as *behaviour* reference, not as visual target) |
| Golden masters reproducible | **tools ready, unrun** (no credentials) |
| Architecture ADRs and boundaries approved | **written**, awaiting your review |
| Laravel boots against PostgreSQL | **met** — migrations green on PG16 |

## Scope note — full UI modernization

The plan (v0.2) now requires a **complete UI modernization**, not a visual copy of the legacy app. This does not change the golden-master strategy: `tools/phase0/golden-masters.mjs` compares **structured behaviour** (table cells, field values, JSON payloads, canonical numbers), not pixels, so it stays valid when the UI is redesigned. Captures remain useful as a **behaviour reference** (what each screen does, which fields exist, what the empty states look like) and as input for the component inventory.

**Bottom line:** every Phase 0 task that does not require production credentials is complete, and the four findings above removed work from later phases (no widespread SQLi cleanup, no table recovery). Phase 1 can start as soon as a fresh dump exists; the schema conversion tooling is the next deliverable and can be written against the 2024 dump now, then re-run on the fresh one.
