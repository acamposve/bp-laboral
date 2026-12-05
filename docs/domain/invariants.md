# Domain invariants — B0-45 draft

**Status:** DRAFT / PROVISIONAL · 2026-12-05 · owner: engineering
**Scope:** only the valuation and calculation rules already grounded in `Legacy/app`, the 2024 snapshot,
the B0-24 fixtures, and `ValuationScore`. Salary-band, percentile, benefits, performance, and
historical-matrix invariants are not yet grounded and are listed as open at the end.

> **Provisional rule.** Every invariant marked `provisional` must be re-checked after **B0-07**
> (fresh dump), **B0-11** (schema diff), **B0-25** (valuation capture), and **B0-27** (matrix
> capture). A stale snapshot is not evidence for a production invariant.

## Sources

| Source | What it grounds |
|---|---|
| [`docs/fixtures/valuation-semantics.md`](../fixtures/valuation-semantics.md) | formula vs. persistence, `detail_lost`/`inconsistent`, `acreditacion`, dual totals |
| [`docs/domain/glossary.md`](glossary.md) | stable domain terms and legacy field names |
| [`platform/app/Domain/Valuation/ValuationScore.php`](../../platform/app/Domain/Valuation/ValuationScore.php) | pure unweighted-score value object |
| [`platform/tests/Unit/Domain/Valuation/ValuationScoreTest.php`](../../platform/tests/Unit/Domain/Valuation/ValuationScoreTest.php) | executable score invariant |
| [`docs/fixtures/valuation-fixtures.json`](../fixtures/valuation-fixtures.json) | B0-24 fixture rows (provisional) |
| [`docs/fixtures/matrix-fixtures.json`](../fixtures/matrix-fixtures.json) | B0-26 matrix rows (provisional) |

## Invariants

| ID | Invariant | Status | Source / owner | Verification |
|---|---|---|---|---|
| V-01 | `puntaje` is an **unweighted sum** of the 14 administrative or 12 workshop factor inputs. No weights, caps, or scale lookup are applied to the factors. | verified in source; **provisional** for live data | `valuation-semantics.md` §1; engineering | `sumPuntaje()` in `Legacy/app/cargos/assets/js/valoracion-adm.js` / `valoracion-taller.js`; `ValuationScoreTest` for the pure-sum rule |
| V-02 | `grado` is a **separate lookup** against the company's `tipo_escala_empresarial` band; it is not derived from the factor columns and can be stale after a scale change. | verified in source; **provisional** for live data | `valuation-semantics.md` §2; engineering | `get_grado_x_puntaje_adm()` / `_taller()` in `Legacy/app/cargos/class.crud.php`; B0-24 documented grade mismatches |
| V-03 | `cargos.puntaje` and `valoracion*.puntaje` are **separate stored copies** and are not guaranteed to agree. Parity must capture both. | observed, **provisional** | `valuation-semantics.md` §3.3; engineering | B0-24 counts: 61/298 ADM and 21/72 TAL rows differ on `puntaje`; 157/298 and 32/72 differ on `puntaje` or `grado` |
| V-04 | A **`detail_lost`** row (all factors 0, stored total > 0) means the factor breakdown was never persisted. A new implementation must not invent or reconstruct the missing factors. | observed, **provisional** | `valuation-semantics.md` §3.1; engineering | B0-24: 189/323 ADM and 39/84 TAL rows; 186/189 ADM and 35/39 TAL have `formatodetallado = 0` |
| V-05 | An **`inconsistent`** row (factor sum > 0, stored total differs) is a persistence/read-path problem — direct-format total, stale total, duplicate row, or orphan — **not** a weighting formula. | observed, **provisional** | `valuation-semantics.md` §3.2; engineering | B0-24: 3 ADM rows; V-ADM-06, V-ADM-11, plus source row 259 |
| V-06 | When the factor breakdown is absent or stale, the **stored total is the legacy parity value**; the rendered page total may come from `cargos.puntaje` and can differ from the valuation row. | observed, **provisional** | `valuation-semantics.md` §3.2–3.3; engineering | B0-24 V-ADM-06: cargo 636 vs valuation 257, factor sum 507 |
| V-07 | `acreditacion` is a **boolean flag** (`char(1)`, `0`/`1`), set to `1` only when the posted education radio is `999` ("acreditación por experiencia laboral"). It is **not** a scored factor and never enters `puntaje`. | verified in source; **provisional** for live data | `valuation-semantics.md` §4; engineering | `class.crud.php` save paths; schema `char(1) DEFAULT '0'`; 323/323 ADM + 84/84 TAL rows are `0` in the snapshot |
| V-08 | `id_empresa = 83` is the **shared reference catalog**, not a customer; tenant `0` is not a company either. Neither may be treated as a normal tenant-owned dataset without an explicit exception. | observed, **provisional** | `glossary.md`; ADR 0002; engineering | B0-24/B0-26 tenant distributions; `docs/db` tenant notes |
| V-09 | Valuation factor inputs are **non-negative integers** for score calculation; the pure domain object rejects negative or non-integer values. The 2024 dump has no NULL factors. | verified in code; **provisional** for NULL/negative behavior | `ValuationScore.php`; engineering | `ValuationScoreTest` negative case; B0-24 NULL gap |
| V-10 | The pure valuation score has **no Laravel, Eloquent, HTTP, or database dependency**. | verified | ADR 0001; engineering | B0-46 `tests/Architecture/BoundaryTest.php`; B0-33 unit test |

## Provisional register

| Gate | What must be re-checked | Invariants affected |
|---|---|---|
| **B0-07** fresh dump | same rows/ids/values still exist; `acreditacion` may contain `1`; NULL/negative cases may appear | V-01…V-09 |
| **B0-11** schema diff | factor columns, `formatodetallado`, `acreditacion`, duplicate rows, and `cargos`/`valoracion` copies unchanged | V-01…V-09 |
| **B0-25** valuation capture | rendered total/grade vs both stored copies, direct-format behavior, orphan and duplicate-row handling, `acreditacion = 1` | V-01…V-07, V-09 |
| **B0-27** matrix capture | grade-band lookup inputs, percentile/rounding inputs, shared-catalog visibility, tenant scope | V-02, V-08 |

## Not yet grounded

These are in B0-45's eventual scope but are **not** asserted here; they need their own owner-reviewed
sources and golden masters:

- salary-band computation and grade-band boundaries beyond the observed scale lookup;
- percentile buckets and rounding rules;
- benefits cost/presupuesto comparison and period rules;
- performance aggregation and evaluation history;
- historical matrix recomputation and period mappings.

## Implementation consequences

1. The new valuation form must compute the **unweighted** factor sum; if it persists a total, it must
   persist the factors and total atomically, unlike the legacy client-side/direct-format split.
2. The new model must represent the **direct-format** state explicitly and must not fabricate a
   factor breakdown for `detail_lost` rows.
3. Parity for `detail_lost`/`inconsistent` fixtures must compare the stored/rendered total, not a
   reconstructed sum.
4. `acreditacion` must remain a boolean flag and must not be added to the score.
5. Shared-catalog tenant `83` and tenant `0` need explicit scoping in any query or fixture used for
   parity.

## Open questions

1. Should `cargos.puntaje` or `valoracion*.puntaje` be the canonical total for the new read model when
   both exist and disagree? (V-03/V-06)
2. Should `grado` be derived on read or stored and re-derived when the company scale changes? (V-02)
3. Does the new system need a synthetic `acreditacion = 1` invariant case, or should it wait for a UAT
   row? (V-07)
4. Which tenant is the UAT scope for V-08: 57 primary, 93 alternative, or 83 shared catalog only?
