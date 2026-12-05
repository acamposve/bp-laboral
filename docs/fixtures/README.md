# Fixture catalogue — B0-24 / B0-26 (PROVISIONAL)

**Status: PROVISIONAL.** Every fixture is derived from the 2024-04-26 MySQL snapshot, not from live production.
Re-verify all of them after **B0-07** (fresh dump) and **B0-11** (schema diff); the catalogues carry
`"provisional": true` and `"reverify_after": ["B0-07", "B0-11"]` on every entry.

| | |
|---|---|
| Source file | `Legacy/u790948797_sidecoms (2).sql` |
| Source SHA-256 | `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a` |
| Dump generated | 2024-04-26 15:57 (phpMyAdmin 5.2.1, MariaDB 10.11.7-cll-lve) |
| Parser | `tools/phase0/fixtures/dump_parser.py` |
| Selector | `tools/phase0/fixtures/select_fixtures.py` |
| Catalogues | `docs/fixtures/valuation-fixtures.json`, `docs/fixtures/matrix-fixtures.json` |
| Valuation fixtures | 20 (13 administrative + 7 workshop) |
| Matrix fixtures | 20 (7 payroll, 4 hierarchy, 3 results, 2 performance, 2 benefits, 2 cross-matrix) |
| Calculation note | [`valuation-semantics.md`](valuation-semantics.md) — formula vs missing/stale breakdown, and the `acreditacion` flag |
| Capture scaffold | [`capture-runner.md`](capture-runner.md) — offline `validate`/`plan`/orphan check; read-only, secret-redacting `record` gated on B0-01/B0-07/B0-11 + UAT answers |

## How the fixtures were selected

Selection is **deterministic**: the script parses the dump, classifies each candidate row, applies a
predicate per fixture slot, and picks the lowest id among unused matches (with an explicit preference
order where several rows qualify). Running `--emit` twice produces byte-identical catalogues.

```bash
python3 tools/phase0/fixtures/select_fixtures.py --emit   # regenerate catalogues
python3 tools/phase0/fixtures/select_fixtures.py --check  # 20 + 20, unique ids, source rows exist, provisional
```

Valuation rows are classified by comparing the stored `puntaje` with the sum of the 14 administrative
or 12 workshop factor columns:

| Class | ADM | TAL | Meaning |
|---|---:|---:|---|
| `recomputable` | 43 | 11 | factor sum > 0 and equals `puntaje` → the formula can be replayed |
| `detail_lost` | 189 | 39 | all factors are 0 but `puntaje` is set → the breakdown was never persisted (mostly direct-format saves) |
| `inconsistent` | 3 | 0 | factor sum > 0 but differs from the stored `puntaje` → stale total, direct-format total, or orphan row |
| `empty` | 88 | 34 | `puntaje` = 0 |

This classification is the single most important finding for B0-25: **the valuation formula can only be
replayed for 43 administrative and 11 workshop rows.** For the rest, parity must be established against
the stored `puntaje`, and the new UI must not pretend to reconstruct a breakdown it never received.

**Why the mismatch is not a weighting rule.** `Legacy/app` computes `puntaje` as a flat, unweighted
sum of the 14 administrative or 12 workshop factor inputs in the browser; the server stores the
posted value without recomputing it. `grado` is a separate lookup against
`tipo_escala_empresarial`, and `acreditacion` is a boolean form flag, not a scored factor. The
`inconsistent` rows are therefore persistence/read-path divergence (direct-format saves, stale
totals, duplicate rows, orphans), not a formula, weight or scale applied to the factors. The
evidence and the per-row explanation are in [`valuation-semantics.md`](valuation-semantics.md).
The catalogues' embedded `assumptions_to_reverify` retain their original wording; the JSON was not
modified. This README and the technical note are the clarified interpretation.

## Valuation coverage

| Dimension | Count | Fixtures |
|---|---:|---|
| `normal` | 2 | V-ADM-01, V-ADM-04 |
| `boundary` | 4 | V-ADM-02, V-ADM-03, V-ADM-05, V-TAL-02 |
| `invalid_reference` | 2 | V-ADM-11, V-TAL-05 |
| `duplicate` | 1 | V-ADM-10 |
| `inactive` | 1 | V-ADM-09 |
| `zero_score` | 2 | V-ADM-07, V-TAL-03 |
| `ungraded` | 3 | V-ADM-03, V-ADM-08, V-TAL-04 |
| `missing_factor_detail` | 3 | V-ADM-04, V-ADM-05, V-TAL-02 |
| `inconsistent_sum` | 1 | V-ADM-06 |
| `shared_catalog_tenant` | 2 | V-ADM-12, V-TAL-06 |
| `unassigned_tenant` | 6 | V-ADM-02, V-ADM-06, V-ADM-07, V-ADM-13, V-TAL-03, V-TAL-07 |
| `grade_vocabulary` | 1 | V-ADM-01 |
| `grade_mismatch` | 1 | V-ADM-03 |
| `workshop_factor_set` | 1 | V-TAL-01 |


## Matrix coverage

| Dimension | Count | Fixtures |
|---|---:|---|
| `percentile_inputs` | 5 | M-CROSS-01, M-CROSS-02, M-NOM-01, M-NOM-05, M-NOM-07 |
| `category_workshop` | 1 | M-NOM-05 |
| `grade_bands` | 4 | M-JER-01, M-JER-02, M-JER-03, M-JER-04 |
| `periods` | 3 | M-BEN-01, M-BEN-02, M-NOM-04 |
| `rounding` | 2 | M-NOM-01, M-NOM-02 |
| `localized_numbers` | 2 | M-RES-01, M-RES-02 |
| `duplicates` | 1 | M-NOM-07 |
| `zero_dates` | 1 | M-DES-02 |
| `currency` | 3 | M-NOM-04, M-NOM-05, M-NOM-06 |
| `zero_factor` | 1 | M-NOM-03 |
| `empty_state` | 1 | M-RES-03 |
| `benefits_cost` | 2 | M-BEN-01, M-BEN-02 |
| `shared_catalog_tenant` | 2 | M-BEN-01, M-JER-02 |
| `unassigned_tenant` | 2 | M-NOM-02, M-NOM-04 |
| `cross_matrix` | 2 | M-CROSS-01, M-CROSS-02 |
| `matrices` | 6 | beneficios, cross_matrix, desempeno, jerarquizacion, nomina, resultados |


## What B0-25 and B0-27 must capture

Each fixture carries a `capture` object with the legacy URL(s) to open. The offline planner reads
these catalogues without modifying them:

```bash
node tools/phase0/fixtures/capture-fixtures.mjs validate
node tools/phase0/fixtures/capture-fixtures.mjs plan --label TBD
node --test tools/phase0/fixtures/capture-fixtures.test.mjs
python3 tools/phase0/fixtures/check-orphans.py
```

Live capture is gated on B0-01, B0-07, B0-11 and the UAT decisions in
[`capture-runner.md`](capture-runner.md). `record` is read-only by default (GET/HEAD/OPTIONS plus
the login POST only) and redacts credentials, cookies, and token/session fields before writing
artifacts.

**B0-25 (valuation legacy outputs)** — per fixture: rendered valuation form HTML, the posted field values,
server-rendered `puntaje` and `grado`, and the persisted row afterwards. Record **both** stored
copies: `cargos.puntaje` / `cargos.grado` and `valoracion*.puntaje` / `valoracion*.grado`, plus
`cargos.formatodetallado` and `acreditacion`. The administrative page initialises its hidden
`puntaje` from `cargos.puntaje`, not from the valuation row, so the two can disagree. Note the URL
contract: `/cargos/valoracion-adm?idc={cargo_id}&ca=1` uses the **cargo id**, not the `valoracion`
primary key, so an orphan fixture has `capture.page = null`.

**B0-27 (matrix HTML/JSON)** — per fixture: every rendered table, the JSON payloads fetched by the page
(`datos_grafica.php`, `datos_indicadores.php`), chart configuration/axis labels, and the Excel/PDF export
when available.

Both catalogues include a `capture_contract` array with the same information in machine-readable form.

## Data-quality findings baked into the fixtures

These are observed in the snapshot and must be re-verified after B0-11:

1. **`grado` mixes vocabularies.** 315/323 administrative grades are numeric, 8 are Roman (`II`, `VI`, `X`…); workshop: 81 numeric, 3 Roman. Tenant 83 alone uses Roman numerals.
2. **Stored grades contradict the company scale.** Tenant 74 (size type 2) has a valuation with `puntaje` 1000 and `grado` 0, while the type-2 scale maps 616–1000 to grade II. `grado` is written at save time from a separate `tipo_escala_empresarial` lookup; it is not re-derived when the scale changes. This is a scale/derivation issue, separate from the `puntaje` sum.
3. **`puntaje` is usually not the sum of the factor columns** (189/323 ADM, 39/84 TAL). The formula *is* a flat sum; the mismatch comes from the write path. A direct-format save writes only `cargos.puntaje` and leaves the detailed factors at zero (`detail_lost`); a few rows carry a stale total or an orphan cargo (`inconsistent`). It is not a weight or scale applied to the factors.
4. **`acreditacion` is a boolean flag, not an unpopulated field.** The column exists as `char(1) DEFAULT '0'`; the save path sets it to `1` only when the posted education radio is `999` ("acreditación por experiencia laboral"). The 2024 dump is `'0'` in **323/323 ADM and 84/84 TAL** rows — the default false value, not NULL. The `1` path is not exercised in this dataset (and the administrative UI has no `999` radio), so it still needs a synthetic fixture.
5. **No NULLs** exist in the valuation factors or payroll numeric inputs; NULL behaviour needs synthetic fixtures.
6. **`sueldo_base > sueldomensual` in 40 rows**, 39 of them tenant 57 (e.g. 8600 vs 4300 — exactly double). For most other rows `sueldomensual = sueldo_base + 100`.
7. **Annual package is not always 12× monthly.** The dominant rule is `paqueteanual = sueldomensual × factor` with factor 14 (214/315 rows match exactly); 4 rows have factor 0 and a package smaller than one month; one row differs by 1 unit from the multiplication (float rounding).
8. **`matriz_resultados` stores localized strings** (`"588.000,00"`) in `varchar` columns — 88 of 91 rows are the literal `'0'`.
9. **`periodo` is a serial-like integer** (24248, 24252…) that does not exist in `periodos`; every row with a non-zero period belongs to tenant 0.
10. **Tenant 0 is not a company.** 152/315 payroll rows and 129/323 administrative valuations belong to it.
11. **Duplicate documents exist.** Placeholders `'3'` (20 rows) and `'123123'` (15 rows) are test junk; `'456123'` is reused across three tenants; `'1'`, `'2'`, `'4'`… repeat inside tenant 57.
12. **Benefits totals are not stored.** `calculos_beneficios.total` and `.diferencia` are 0 for every sampled row; the page computes them.
13. **Zero dates exist** (`'0000-00-00'` in `matriz_desempeno.efectivo_a_partir`), invalid in PostgreSQL and mapped to NULL in Phase 1.

## Coverage gaps (cannot be filled from this snapshot)

| Gap | Why | Action |
|---|---|---|
| `acreditacion=1` path | column is populated (`char(1) DEFAULT '0'`) but `'0'` in all 407 rows; no `999` radio in the administrative form and the workshop one is hidden | synthetic `acreditacion=1` fixture in B0-25, or a UAT row that reaches the hidden path |
| NULL attributes | zero NULLs in valuation and payroll inputs | synthetic fixtures; the new schema may allow NULL |
| Negative amounts | none exist | synthetic fixtures |
| Live row identity | 20-month-old snapshot | re-check every `source_rows` pk after B0-07 |

## Assumptions to re-verify after B0-07 / B0-11

The catalogues embed this list as `assumptions_to_reverify`; summarised:

- Row ids and values still exist in production.
- Grade vocabulary was not normalised elsewhere.
- `acreditacion` may contain `'1'` in live data even though the dump has only `'0'`.
- `formatodetallado` and the `cargos` vs `valoracion*` totals still diverge the same way after B0-11.
- NULLs may exist in the live schema even though the dump has none.
- The `periodo` serial ↔ `periodos.id` mapping (unknown today).
- Tenant 0 rows may have been reassigned.
- Tenant 83 is still the shared catalog.
- `matriz_resultados` strings may have been normalised.
- `calculos_beneficios` totals may be stored in newer code.

## Open questions

**For B0-01 (access):** which of the 91 companies is a usable UAT tenant for B0-25/B0-27? The fixtures
point at tenants 57, 74, 75, 83, 93 plus tenant 0; a real customer with a complete matrix
(nomina + jerarquización + resultados + benefits) is needed, and today only 57, 83 and 93 have all three.

**For B0-22 (visual direction):** the matrix and valuation screens are the ones being redesigned. The
component inventory assumes data tables with per-column filters, a score-input control, and an
empty-state treatment for "band not configured" (M-JER-04) and "no benefits calculated" (M-BEN costs).

