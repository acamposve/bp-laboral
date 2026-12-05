# Valuation semantics vs data quality (B0-24 clarification)

**Status:** technical note for B0-25 · 2026-12-05 · source: `Legacy/app` + the 2024-04-26 dump.
**Companion to:** [`README.md`](README.md) · **Fixtures:** [`valuation-fixtures.json`](valuation-fixtures.json).

This note separates two findings that the fixture catalogue currently reports under the same
`puntaje` classification:

1. a **calculation rule** in `Legacy/app` (formula, weights, scale), and
2. **persistence/read-path divergence** (a total stored without its breakdown, a stale total, or
   two tables disagreeing).

The distinction matters for B0-25: a formula can be replayed; a missing breakdown cannot.

## TL;DR

| Field | Rule in `Legacy/app` | Can it explain `puntaje != factor sum`? |
|---|---|---|
| `valoracion*.puntaje` | Unweighted sum of the 14 administrative or 12 workshop factor inputs, computed in the browser and posted as a hidden field. The server stores the posted value; it does not recompute it. | **No.** There is no weight, scale, or normalisation step applied to the factors. A mismatch is a persistence/read-path problem. |
| `cargos.puntaje` | A second copy of the total, written by both the detailed and the direct-format save paths. | **No**, but it can disagree with `valoracion*.puntaje` because the two copies are written by different paths. |
| `grado` | Separate lookup: score + the company's `tipo_escala_empresarial` row (`categoria` 1 or 2). It is not derived from the factor columns. | **Yes, as a scale/derivation rule**, but this is a `grado` issue, not a `puntaje` issue. |
| `acreditacion` | Boolean form flag set only when the posted education radio is `999` ("acreditación por experiencia laboral"). | **No.** It is not a scored factor and is absent from the sum. |

## 1. The score formula is an unweighted sum

Administrative (`ca=1`) sums 14 inputs; workshop (`ca=2`) sums 12. The code is a flat
`parseInt(...) + parseInt(...)` chain with no multipliers, caps, or scale lookup:

- [`valoracion-adm.js` `sumPuntaje()`](../../Legacy/app/cargos/assets/js/valoracion-adm.js#L400-L434)
- [`valoracion-taller.js` `sumPuntaje()`](../../Legacy/app/cargos/assets/js/valoracion-taller.js#L370-L395)

`sumPuntaje()` writes the total into the hidden `#puntaje` field and posts it to
`buscar_grado.php` only to obtain a **grade**. The save endpoint receives the already-computed
total:

- [`editar_valoracion_adm()`](../../Legacy/app/cargos/class.crud.php#L253-L344)
- [`editar_valoracion_taller()`](../../Legacy/app/cargos/class.crud.php#L376-L463)

There is no server-side recomputation. If the browser posts a stale total, the stale total is
what gets stored. That is a persistence bug, not a weighted formula.

## 2. The grade rule is separate — and can itself be stale

The score→grade mapping lives in
[`get_grado_x_puntaje_adm()`](../../Legacy/app/cargos/class.crud.php#L1300-L1317) and
[`get_grado_x_puntaje_taller()`](../../Legacy/app/cargos/class.crud.php#L1319-L1336), called by
[`buscar_grado.php`](../../Legacy/app/cargos/buscar_grado.php):

- administrative grades use `empresas.id_escala_administrativo` and `categoria = 1`;
- workshop grades use `empresas.id_escala_planta` and `categoria = 2`;
- the lookup selects the `tipo_escala_empresarial` band where `minimo <= puntaje <= maximo`.

`grado` is stored when the form is saved, so it can contradict the current scale if the scale is
edited later, or if the row was written by the direct-format path. This is the already-documented
"stored grades contradict the company scale" finding (README item 2). Do not use it to explain a
`puntaje` mismatch.

## 3. Why `puntaje` is usually not the factor sum

The catalogue's four classes are correct; the original "partial write" wording is too narrow for
the `inconsistent` class. The observed mechanisms are:

### 3.1 `detail_lost` — total saved, breakdown never persisted

`detail_lost` is 189/323 administrative and 39/84 workshop rows. On cargo creation, the valuation
row is inserted with zero factors and no total:

- [`crear_cargo()` insert into `valoracioncargos*`](../../Legacy/app/cargos/class.crud.php#L127-L133)

The direct-format save (`btn-save-val-direct`) updates only `cargos.puntaje` / `cargos.grado`
and does **not** touch `valoracion*`:

- [`editar_valoracion_adm_direct()`](../../Legacy/app/cargos/class.crud.php#L349-L374)
- [`editar_valoracion_taller_direct()`](../../Legacy/app/cargos/class.crud.php#L465-L490)

`formatodetallado` is set to `1` only by a detailed save; direct edits leave it at its default
`0`:

- [`editar_valoracion_adm()` sets `formatodetallado = 1`](../../Legacy/app/cargos/class.crud.php#L274-L339)
- the read path exposes it through [`get_formato_cargo()`](../../Legacy/app/cargos/class.crud.php#L1218-L1226)

Evidence from the dump:

| Table | `detail_lost` | `formatodetallado = 0` | `cargos.puntaje == valoracion.puntaje` |
|---|---:|---:|---:|
| `valoracioncargosadmon` | 189 | 186 | 176 |
| `valoracioncargostaller` | 39 | 35 | 33 |

This is the dominant path: the user entered a direct score, so only the total exists. A handful of
rows do not fit the correlation (one administrative `formatodetallado=1` row, two/four rows with
no cargo) and should be treated individually during B0-25.

### 3.2 `inconsistent` — factors exist, stored total is stale or comes from another path

There are only three administrative rows and zero workshop rows. All three are explained by
persistence, not by weights:

| Fixture / row | Cargo | `cargos.formatodetallado` | `cargos.puntaje` | `valoracion.puntaje` | Factor sum |
|---|---|---:|---:|---:|---:|
| V-ADM-06 / `valoracioncargosadmon.id=72` | 26 | `0` | 636 | 257 | 507 |
| V-ADM-11 / `valoracioncargosadmon.id=238` | 280 (missing) | — | — | 10 | 130 |
| (not selected) `valoracioncargosadmon.id=259` | 310 | `0` | 350 | 0 | 330 |

- **V-ADM-06:** the cargo was last saved in direct format (`636`), while the detailed row still
  carries a stale `257` and a factor sum of `507`. The page's hidden `puntaje` is initialised from
  `cargos.puntaje` (`$puntaje2`), not from `valoracion.puntaje`:
  [`get_valoracion_adm()`](../../Legacy/app/cargos/class.crud.php#L1231-L1245) and
  [`valoracion-adm.php` hidden field](../../Legacy/app/cargos/valoracion-adm.php#L2381).
  B0-25 must capture **both** totals: the fixture's `observed.puntaje` (257) is not the total the
  page displays (636).
- **V-ADM-11:** the cargo row is gone, so the legacy page cannot be opened (`capture.page = null`).
  The residual valuation row has `puntaje=10` against a factor sum of `130`; there is no cargo to
  provide a second total. This is an orphan, not a formula case.
- **Row 259:** same pattern as V-ADM-06 (direct-format cargo 350, detailed row 0, factors 330). It
  is not part of the B0-24 set, but it is useful evidence that the mechanism is systematic.

The duplicate fixture V-ADM-10 is a variant of the same read-path problem: cargo 166 has
`formatodetallado=0` and `cargos.puntaje=829`, while two detailed rows exist (`id=159`,
`puntaje=980`, factors 0; `id=160`, `puntaje=829`, factors 829). `get_valoracion_adm()` has no
`ORDER BY`, so "which row wins" is not a documented contract. B0-25 should record the rendered
row rather than assume the lowest/highest id.

### 3.3 The two total columns disagree widely

For rows with an existing cargo:

| Table | Rows with a cargo | `puntaje` differs | `grado` differs | Either differs |
|---|---:|---:|---:|---:|
| `valoracioncargosadmon` | 298 | 61 | 156 | 157 |
| `valoracioncargostaller` | 72 | 21 | 31 | 32 |

So a parity harness that reads only one table will produce false mismatches. B0-25 should record
`cargos.puntaje`, `cargos.grado`, `valoracion*.puntaje`, `valoracion*.grado`,
`cargos.formatodetallado`, and the rendered `#puntaje` / `#puntajetotal`.

## 4. `acreditacion` is a boolean flag, not an unpopulated field

The schema is `char(1) DEFAULT '0'` on both valuation tables:

- [`valoracioncargosadmon` schema](<../../Legacy/u790948797_sidecoms (2).sql#L20891>)
- [`valoracioncargostaller` schema](<../../Legacy/u790948797_sidecoms (2).sql#L21251>)

The save path sets it from the education radio:

```php
$acre = $_POST['radio_Edu'];
if ($acre[0] == "999") {
    $acreditacion = 1;
} else {
    $acreditacion = 0;
}
```

See [`editar_valoracion_adm()`](../../Legacy/app/cargos/class.crud.php#L277-L282) and
[`editar_valoracion_taller()`](../../Legacy/app/cargos/class.crud.php#L398-L403).

What `999` means: "Acreditación por experiencia laboral" — the committee may assign education
points for work experience rather than a formal level. The flag controls which education radio is
checked when the form is reopened:

- workshop: [`radio_Edu20` value `999`](../../Legacy/app/cargos/valoracion-taller.php#L386-L388),
  inside a `<tbody hidden>`;
- administrative: the `tbleducacion2` table exists but has no `999` radio rows
  ([`valoracion-adm.php`](../../Legacy/app/cargos/valoracion-adm.php#L479-L489)), so the
  administrative `1` state is only reachable by a crafted POST or a dormant UI path.

The dump contains `'0'` in **323/323 administrative and 84/84 workshop rows**. That is the
default/false value, not a NULL and not an unpopulated column. The catalogue's phrase
"`acreditacion` special codes" is imprecise: the field has only two meaningful values (`0`/`1`),
and no row exercises `1`. This is why the coverage gap remains: a synthetic `acreditacion=1`
fixture (or a UAT capture that reaches the hidden path) is required. Do not add `acreditacion` to
the factor sum.

The domain glossary currently lists `acreditacion` among the 15 "scored dimensions"; that is
incorrect and has been corrected in [`docs/domain/glossary.md`](../domain/glossary.md).

## 5. Implications for B0-25

1. **Formula replay is valid only for `recomputable` rows:** 43 administrative + 11 workshop.
   For those, assert `sum(14|12 factors) == valoracion.puntaje`.
2. **`detail_lost` parity must use the stored total** and the rendered page. Do not invent a
   breakdown. Record the direct-format flag so the UI can explain why the breakdown is absent.
3. **`inconsistent` parity must capture all copies:** cargo total/grade, valuation total/grade,
   factor inputs, hidden `#puntaje`, rendered `#puntajetotal`, `formatodetallado`, duplicate rows,
   and orphan status. The fixture's `observed.puntaje` alone is insufficient.
4. **`acreditacion` needs a synthetic `1` fixture.** The 2024 dump cannot exercise it, and the
   administrative UI cannot currently set it.
5. **Grade parity is a scale test, not a sum test.** Compare stored `grado` to the company's
   `tipo_escala_empresarial` band separately from the score check.

## Reproduction

```bash
python3 tools/phase0/fixtures/select_fixtures.py --check
node tools/phase0/fixtures/capture-fixtures.mjs validate
node tools/phase0/fixtures/capture-fixtures.mjs plan --label TBD
```

The SQL evidence in this note was read from
`Legacy/u790948797_sidecoms (2).sql` (SHA-256
`aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a`) with
`tools/phase0/fixtures/dump_parser.py`. No fixture catalogue was modified.
