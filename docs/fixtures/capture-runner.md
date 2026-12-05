# B0-25 / B0-27 capture runner (scaffold)

**Status:** scaffolding only — no live capture has been run. B0-25 and B0-27 remain blocked until
B0-01 access is gathered, B0-07 (fresh dump) and B0-11 (schema diff) are complete, and the UAT
decisions in the checklist below are answered.

Current offline status: `validate` reports 0 errors; `plan` selects 40 fixtures / 42 pages / 80
JSON endpoints with 2 known orphan skips; `check-orphans.py` passes. `record` remains blocked.

The runner consumes the committed catalogues without modifying them:

- [`valuation-fixtures.json`](valuation-fixtures.json) — 20 B0-24 fixtures
- [`matrix-fixtures.json`](matrix-fixtures.json) — 20 B0-26 fixtures

## Commands

```bash
# Structural check of both catalogues. No credentials, no network.
node tools/phase0/fixtures/capture-fixtures.mjs validate

# Offline capture plan: counts, pages, JSON endpoints, skipped orphans, gate status.
node tools/phase0/fixtures/capture-fixtures.mjs plan --label TBD

# Machine-readable plan, optionally restricted to the future UAT tenant.
node tools/phase0/fixtures/capture-fixtures.mjs plan --tenant 57 --json

# Write the plan next to the future captures (artifacts/ is git-ignored).
node tools/phase0/fixtures/capture-fixtures.mjs plan --label uat-2026-12 --out artifacts/phase0/fixtures/captures/uat-2026-12/plan.json

# Offline tests for the loader/validator/planner.
node --test tools/phase0/fixtures/capture-fixtures.test.mjs

# Verify the two page-null fixtures are genuine orphan cargos (not parser/schema mismatches).
python3 tools/phase0/fixtures/check-orphans.py
```

`plan` is the default command. `validate`, `plan`, and `check-orphans.py` never call Playwright
and never open a browser.

## Why `record` is gated

`record` is implemented but deliberately refuses to start until **all** of these are present.
B0-01 access is the upstream prerequisite for the credentials and UAT answers; the CLI enforces
the flags and gates below.

```bash
BP_USER=… BP_PASS=… \
node tools/phase0/fixtures/capture-fixtures.mjs record \
  --label uat-2026-12 \
  --enable-live \
  --confirm-b0-01 \
  --confirm-uat-decisions \
  --tenant 57 \
  --gates B0-07,B0-11 \
  --uat-tenant 57
```

The command exits `2` with a list of missing prerequisites and makes **no network calls** if any
gate or confirmation is missing. `--confirm-b0-01` and `--confirm-uat-decisions` are explicit
acknowledgements that B0-01 access exists and checklist a–d has been answered. `--tenant` is
required so a live run cannot accidentally walk every tenant; fixture tenants may still differ
(shared catalog 83, tenant 0), so pass the scope you actually intend to capture. `--tenant` filters
the fixture's `tenant_id`, not the login session; a shared catalog run is a separate `--tenant 83`
invocation. Credentials are read only from `BP_USER` / `BP_PASS`; they are never written to disk.

`BP_BASE_URL` overrides the default `https://bplaboral.free.nf`.

## Read-only and secret handling

`record` installs a Playwright request guard **before login**:

- `GET`, `HEAD`, and `OPTIONS` pass.
- The single login `POST` is allowed only until the login redirect completes. After that,
  `POST` / `PUT` / `PATCH` / `DELETE` are blocked.
- `--allow-mutations` is the only override. It is **off by default** and is not used for
  B0-25/B0-27 yet; it unlocks non-GET requests but the scaffold still does not submit forms. It
  requires the explicit disposable-UAT-save decision in checklist item b.
- Any blocked request is recorded in `manifest.guard.blocked` and makes the run exit non-zero.
  Nothing is silently allowed.

No cookies are written to disk. Before any artifact is written, the runner redacts:

- `BP_USER` / `BP_PASS` values;
- cookie values obtained after login;
- field values whose name/id matches `password`, `token`, `csrf`/`xsrf`, `session`, `auth`,
  `cookie`, `secret`, or `api_key`;
- token-like values found in `<meta>` tags or JS assignments.

HTML, structured page JSON, and endpoint bodies are saved in redacted form; hashes are computed
after redaction. `manifest.security` records `read_only`, `mutations_allowed`,
`credentials_persisted: false`, and the redaction count.

Screenshots are **off by default**. `--screenshots` captures visible page output, which cannot
be value-redacted; use it only when the screen has been reviewed and contains no token/password.

## What the planner produces

For each fixture the plan carries:

| Field | Meaning |
|---|---|
| `fixture_id` | `V-*` or `M-*` stable id from the catalogue |
| `catalogue` | `valuation` or `matrix` |
| `tenant_id` / `category` | fixture tenant and administrative/workshop category |
| `source_rows` | table + primary key to re-check after B0-07/B0-11 |
| `page_urls` | one or more page paths; cross-matrix fixtures expand `" + "` into three pages |
| `json_endpoints` | endpoints the matrix page fetches (`datos_grafica.php`, `datos_indicadores.php`) |
| `skip_reason` | set for the two orphan fixtures (`V-ADM-11`, `V-TAL-05`), whose `capture.page` is `null` |
| `output_dir` | `artifacts/phase0/fixtures/captures/<label>/<fixture_id>` |
| `observed` | the snapshot baseline already in the catalogue; not overwritten by capture |

Current offline plan (before any UAT selection): 40 fixtures, 42 pages, 80 JSON endpoints, 2
skipped. The cross-matrix fixtures each contribute three pages.

## Orphan skip mapping

The two skips are **known orphan records**, not parser or schema mismatches:

| Fixture | Source row | Referenced cargo | Cargo present? |
|---|---|---|---|
| `V-ADM-11` | `valoracioncargosadmon.id=238` | `280` | no |
| `V-TAL-05` | `valoracioncargostaller.id=28` | `182` | no |

`check-orphans.py` verifies the invariant and also checks that every page-present valuation
fixture resolves to an existing cargo. It reports `409` parsed cargo rows with max id `483`, so
the two missing ids are not beyond a truncated parse; 18 page-present valuation fixtures resolve
correctly. A page-null fixture with an existing cargo, or a page-present fixture with a missing
cargo, is treated as an error.

```bash
python3 tools/phase0/fixtures/check-orphans.py
```

## Capture output layout

`record` writes only under the git-ignored `artifacts/` tree:

```
artifacts/phase0/fixtures/captures/<label>/
  manifest.json                     # run, gates, per-fixture status/errors
  V-ADM-01/
    fixture.json                    # plan job + capture metadata + expected observed values
    pages/page-01.html              # redacted rendered HTML
    pages/page-01.png               # only with --screenshots
    pages/page-01.json              # redacted structured fields/tables/headings/summary/canvases
  M-CROSS-01/
    fixture.json
    pages/page-01.html|.png|.json
    pages/page-02.html|.png|.json
    pages/page-03.html|.png|.json
    json/01-…json                   # redacted endpoint body + redacted/normalised hashes
```

The structured page payload includes all named form fields (value, checked, readOnly, disabled),
tables, headings, `#puntaje` / `#grado` / `#puntajetotal` / `#gradototal`, canvas count, and
likely Excel/PDF links. Volatile timestamps, dates, long hex ids, and canvas dimensions are
normalised before hashing HTML and endpoint payloads; the structured page JSON is hashed after
redaction.

Redacted HTML is stored because B0-25/B0-27 need canonical page output. It may still contain
tenant or personal data (names, salaries): `artifacts/` is git-ignored and must not be committed
or shared outside the engagement. Credentials, tokens, and session values are removed by the
redaction step; optional screenshots are not value-redacted.

## Per-catalogue contract

### B0-25 — valuation

For every fixture with a non-null page:

1. open `capture.page` (the `idc` parameter is the **cargo id**, not the valuation primary key);
2. record the rendered HTML and the form fields, including `formatodetallado` if exposed by the
   page;
3. record **both** stored totals — `cargos.puntaje` / `cargos.grado` and
   `valoracion*.puntaje` / `valoracion*.grado` — plus `acreditacion`;
4. record the hidden/rendered `puntaje` and `grado` values (the administrative page initialises
   its hidden total from `cargos.puntaje`, not from the valuation row — see
   [`valuation-semantics.md`](valuation-semantics.md));
5. persist the row(s) afterwards. This scaffold leaves `persisted_row` null and documents the
   requirement; it does not connect to MySQL. The runner does **not** submit the valuation form
   by default — save/reload is checklist item b.

The two orphan fixtures are recorded as skipped ("cannot open"): their absence is part of the
expected contract, not a runner failure. See [Orphan skip mapping](#orphan-skip-mapping).

### B0-27 — matrix

For every fixture:

1. open each page in `capture.page` (cross-matrix fixtures have three);
2. record every table, heading, form field and canvas;
3. fetch each `capture.json` endpoint with the authenticated browser context and store the
   normalised body and hashes;
4. enumerate export links (`.xls`, `.xlsx`, `.csv`, `.pdf`, or text matching export/download);
5. record the fixture's expected `observed` values in `fixture.json` so the later parity harness
   has the snapshot baseline beside the live capture.

Chart configuration/axis labels and Excel/PDF byte capture are intentionally not implemented in
this scaffold. They need a UAT page to determine whether the legacy charts expose a JS object or
only a canvas; the structured payload records canvas count and dimensions as a starting point.

## Consumer API

Downstream code (B0-28 and the Phase 5 parity harness) can import the pure loader instead of
re-parsing JSON:

```js
import {
  loadFixtures,
  validateAll,
  buildPlan,
} from './tools/phase0/fixtures/fixture-catalogue.mjs';

const fixtures = await loadFixtures();
const check = validateAll(fixtures);
if (!check.ok) throw new Error(check.errors.join('\n'));

const plan = buildPlan(fixtures, {
  label: 'uat-2026-12',
  tenant: 57,            // optional
  catalogue: 'valuation', // optional
  gates: ['B0-07', 'B0-11'],
  uatTenant: 57,
});
```

`buildPlan()` is deterministic and has no side effects. `formatPlan()` renders the human summary.

## Readiness & UAT decision checklist

Answer these in one pass after B0-01. `record` stays blocked until B0-01, B0-07, B0-11 and all
four answers are recorded.

| # | Decision | Evidence / options | Answer (owner) |
|---|---|---|---|
| a | **Primary UAT tenant and any secondary tenant** | Tenant 57 has 10 fixtures (6 valuation + 4 matrix) and all three matrices. Tenant 93 has 5 matrix fixtures and no valuation fixture. Tenant 83 is the shared catalog, not a customer; it holds 8 fixtures, including the recomputable V-ADM-12 and the recomputable mid-range V-ADM-01. Decide: 57 primary + 83 read-only reference if the UAT login can read it, or a synthetic recomputable fixture. | |
| b | **B0-25 post-save source and mutation policy** | Read-only DB export / fixture snapshot, or a disposable cargo save/reload. Save/reload requires explicit UAT approval and a future `record --allow-mutations` path; the scaffold does not submit forms. The default remains read-only. State which source supplies `persisted_row`. | |
| c | **B0-27 chart/export coverage** | Inspect the target tenant's matrix screens for Chart.js config/axis labels and Excel/PDF links. Decide whether canvas dimensions plus HTML are sufficient or export bytes must be captured. | |
| d | **`acreditacion=1` fixture** | Add a synthetic B0-25 case now, or wait for B0-07/B0-11/a UAT row. The 2024 dump has only `'0'`; the administrative UI cannot set `999`. Do not modify the B0-24 JSON without a data bug. | |

After B0-07/B0-11 also re-check fixture row ids/values, `formatodetallado`, the V-ADM-10
duplicate-row read order, and the two orphan mappings. `check-orphans.py` fails if a page-null
fixture gains a cargo or a page-present fixture loses one.
