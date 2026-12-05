#!/usr/bin/env python3
"""B0-24 + B0-26 — select PROVISIONAL fixture sets from the 2024 SQL snapshot.

Reads the dump (never writes it) and emits two catalogues consumed later by
B0-25 (valuation legacy outputs) and B0-27 (matrix HTML/JSON capture).

Usage:
    python3 tools/phase0/fixtures/select_fixtures.py --emit
    python3 tools/phase0/fixtures/select_fixtures.py --check

Every fixture is marked provisional until B0-07 (fresh dump) and B0-11
(schema diff) confirm that the rows still exist with the same values.
"""
from __future__ import annotations

import argparse
import collections
import hashlib
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import dump_parser as dp  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
DUMP = ROOT / "Legacy" / "u790948797_sidecoms (2).sql"
OUT_DIR = ROOT / "docs" / "fixtures"
ART_DIR = ROOT / "artifacts" / "phase0" / "fixtures"

REVERIFY = ["B0-07", "B0-11"]
CATALOGUE_VERSION = "0.1.0-provisional"

F_ADM = ["educacion", "experiencia", "problemas", "supervision", "financiera", "maquinarias",
         "contactos", "decisiones", "informacion", "esfuerzo", "mental", "sensorial", "ambiental", "riesgo"]
F_TAL = ["educacion", "experiencia", "problemas", "maquinarias", "contactos", "decisiones",
         "informacion", "esfuerzo", "mental", "sensorial", "ambiental", "riesgo"]


def num(value) -> int:
    if value in (None, ""):
        return 0
    try:
        return int(float(value))
    except (TypeError, ValueError):
        return 0


# --------------------------------------------------------------------------- data

def load() -> dict:
    sql = dp.load_dump(DUMP)
    tables = {name: dp.load_table(sql, name) for name in (
        "valoracioncargosadmon", "valoracioncargostaller", "cargos", "departamentos",
        "empresas", "matriz_nomina", "matriz_jerarquizacion", "matriz_resultados",
        "matriz_desempeno", "beneficios", "calculos_beneficios", "beneficios_nivel_organizativo",
        "tipo_escala_empresarial", "periodos")}
    return {"sql": sql, "dump_sha256": hashlib.sha256(DUMP.read_bytes()).hexdigest(), "tables": tables}


def enrich_valuation(rows, factors, table, template, data) -> list[dict]:
    cargos = {c["id"]: c for c in data["tables"]["cargos"]}
    out = []
    for r in rows:
        cargo = cargos.get(r["id_cargo"])
        total = sum(num(r[f]) for f in factors)
        puntaje = num(r["puntaje"])
        kind = ("recomputable" if total > 0 and total == puntaje
                else "detail_lost" if total == 0 and puntaje > 0
                else "inconsistent" if total > 0 else "empty")
        out.append({
            "table": table, "template": template, "row": r, "factors": factors,
            "factor_sum": total, "puntaje": puntaje, "kind": kind,
            "nonzero_factors": sum(1 for f in factors if num(r[f]) != 0),
            "tenant": (cargo or {}).get("id_empresa"),
            "cargo": cargo, "cargo_categoria": (cargo or {}).get("categoria"),
            "departamento": r["id_departamento"],
        })
    return out


def enrich_matrix(data) -> dict:
    t = data["tables"]
    cargos = {c["id"]: c for c in t["cargos"]}
    nomina_by_id = {r["id"]: r for r in t["matriz_nomina"]}
    out = {"nomina": [], "jerarquizacion": [], "resultados": [], "desempeno": [], "beneficios": []}
    for r in t["matriz_nomina"]:
        cargo = cargos.get(r["id_cargo"])
        expected = None if not r["sueldomensual"] else round((r["paqueteanual"] or 0) - r["sueldomensual"] * (r["factor"] or 0), 4)
        out["nomina"].append({"table": "matriz_nomina", "row": r, "cargo": cargo,
                              "tenant": r["id_empresa"], "cargo_categoria": (cargo or {}).get("categoria"),
                              "annualisation_delta": expected})
    for r in t["matriz_jerarquizacion"]:
        out["jerarquizacion"].append({"table": "matriz_jerarquizacion", "row": r, "tenant": r["id_empresa"],
                                      "categoria": r["categoria"]})
    for r in t["matriz_resultados"]:
        out["resultados"].append({"table": "matriz_resultados", "row": r, "tenant": r["id_empresa"],
                                  "categoria": r["categoria"]})
    for r in t["matriz_desempeno"]:
        out["desempeno"].append({"table": "matriz_desempeno", "row": r,
                                 "tenant": (nomina_by_id.get(r["id_matriz_nomina"]) or {}).get("id_empresa"),
                                 "categoria": (cargos.get((nomina_by_id.get(r["id_matriz_nomina"]) or {}).get("id_cargo")) or {}).get("categoria")})
    for r in t["beneficios"]:
        out["beneficios"].append({"table": "beneficios", "row": r, "tenant": r["id_empresa"], "categoria": None})
    return out


# ------------------------------------------------------------------------ picking

def row_pk(c):
    """Primary key of the source row, whatever its name."""
    return c["row"].get("id", c["row"].get("id_matriz_resultado"))


def pick(candidates, used, prefer=None, key=None):
    """Deterministic pick: sort by (preference rank, id) and skip used rows."""
    def rank(c):
        if prefer:
            for i, test in enumerate(prefer):
                if test(c):
                    return i
        return len(prefer or [])
    ordered = sorted(candidates, key=lambda c: (rank(c), row_pk(c)))
    for c in ordered:
        if (c["table"], row_pk(c)) not in used:
            return c
    return None


def fixture(fid, kind, item, reason, tags, edge_cases, observed, extra=None):
    f = {
        "fixture_id": fid,
        "kind": kind,
        "provisional": True,
        "reverify_after": REVERIFY,
        "source_rows": [{"table": item["table"], "pk": row_pk(item)}],
        "tenant_id": item.get("tenant"),
        "category": item.get("cargo_categoria") or item.get("categoria"),
        "selection_reason": reason,
        "coverage_tags": tags,
        "expected_edge_cases": edge_cases,
        "observed": observed,
    }
    if f["tenant_id"] == 0 and "tenant_zero" not in f["coverage_tags"]:
        f["coverage_tags"].append("tenant_zero")
    if extra:
        f.update(extra)
    return f


def valuation_observed(it):
    r = it["row"]
    return {
        "puntaje": it["puntaje"], "grado": r["grado"], "factor_sum": it["factor_sum"],
        "nonzero_factors": it["nonzero_factors"], "status": r["status"],
        "id_realizado_por": r["id_realizado_por"],
        "factors": {f: num(r[f]) for f in it["factors"]},
        "derivation": it["kind"],
        "cargo_id": r["id_cargo"], "cargo_categoria": it["cargo_categoria"],
        "departamento_id": r["id_departamento"],
    }


def threshold_lookup(data, tenant, puntaje):
    """Where a score sits relative to the company-size salary scales.

    `tipo_escala_empresarial` defines one band table per company size (`tipo_empresa`).
    The same score can therefore map to different grades depending on the company size.
    """
    bands = data["tables"]["tipo_escala_empresarial"]
    touching = [b for b in bands if num(b["minimo"]) == puntaje or num(b["maximo"]) == puntaje]
    empresas = {e["id"]: e for e in data["tables"]["empresas"]}
    emp = empresas.get(tenant)
    result = {
        "puntaje": puntaje,
        "matching_scale_rows": [
            {"tipo_empresa": b["tipo_empresa"], "grado": b["grado"], "minimo": b["minimo"],
             "maximo": b["maximo"], "categoria": b["categoria"],
             "touches": "minimo" if num(b["minimo"]) == puntaje else "maximo"}
            for b in touching][:8],
        "matching_scale_row_count": len(touching),
        "tenant_has_company_scale": emp is not None,
        "tenant_tipo_empresa": emp.get("id_tipoempresa") if emp else None,
        "tenant_escala_administrativo": emp.get("id_escala_administrativo") if emp else None,
        "tenant_escala_planta": emp.get("id_escala_planta") if emp else None,
        "expected_grade_for_tenant_scale": None,
    }
    if emp:
        band = next((b for b in bands if b["tipo_empresa"] == emp.get("id_tipoempresa")
                     and num(b["minimo"]) <= puntaje <= num(b["maximo"])), None)
        if band:
            result["expected_grade_for_tenant_scale"] = band["grado"]
    return result


# ------------------------------------------------------------------------- specs

def valuation_specs(data):
    t = data["tables"]
    adm = enrich_valuation(t["valoracioncargosadmon"], F_ADM, "valoracioncargosadmon", "administrative", data)
    tal = enrich_valuation(t["valoracioncargostaller"], F_TAL, "valoracioncargostaller", "workshop", data)
    used: set = set()
    fixtures, gaps = [], []

    def add(fid, pool, predicate, prefer, reason, tags, edge, extra_fn=None):
        cands = [c for c in pool if predicate(c)]
        if not cands:
            gaps.append({"fixture_id": fid, "reason": "no candidate row matches predicate", "tags": tags})
            return None
        c = pick(cands, used, prefer=prefer)
        if c is None:
            gaps.append({"fixture_id": fid, "reason": "all matching rows already used", "tags": tags})
            return None
        used.add((c["table"], row_pk(c)))
        obs = valuation_observed(c)
        extra = extra_fn(c, obs) if extra_fn else None
        f = fixture(fid, "valuation", c, reason, tags, edge, obs, extra)
        fixtures.append(f)
        return f

    # --- administrative (13) ---
    add("V-ADM-01", adm, lambda c: c["kind"] == "recomputable" and 400 <= c["puntaje"] <= 700,
        [lambda c: c["tenant"] == 83],
        "Fully recomputable mid-range valuation. Data-quality note: only tenants 0 and 83 have recomputable mid-range rows; no regular customer does. This row also uses a Roman-numeral grade (VI) while 315/323 administrative rows use numeric grades.",
        ["recomputable", "normal_range", "mixed_grade_vocabulary"],
        ["Baseline parity: recompute puntaje from the 14 factors.",
         "grado mixes numeric and Roman vocabularies; the port must normalise both."])

    def obs_boundary_616(c, o):
        o["threshold_616"] = threshold_lookup(data, c["tenant"], 616)
        return {"observed": o}
    add("V-ADM-02", adm, lambda c: c["puntaje"] == 616,
        [], "Score sits exactly on the 615/616 grade threshold of tipo_escala_empresarial.",
        ["boundary_threshold", "recomputable"],
        ["Grade must map to the band whose minimo is 616.", "Off-by-one at 615 must NOT qualify."],
        obs_boundary_616)

    def obs_max_1000(c, o):
        o["threshold_1000"] = threshold_lookup(data, c["tenant"], 1000)
        o["stored_grade_matches_tenant_scale"] = (
            str(o["grado"]) == str(o["threshold_1000"]["expected_grade_for_tenant_scale"]))
        return {"observed": o}
    add("V-ADM-03", adm, lambda c: c["kind"] == "recomputable" and c["puntaje"] == 1000,
        [], "Maximum score (1000) with a full factor breakdown, but stored grade 0. Company 74 is size type 2, whose scale maps 1000 to grade II.",
        ["boundary_max", "recomputable", "ungraded", "grade_mismatch"],
        ["Upper bound of the scale.", "Stored grade contradicts the tenant's scale: gradings were not derived."],
        obs_max_1000)

    add("V-ADM-04", adm, lambda c: c["kind"] == "detail_lost" and 400 <= c["puntaje"] <= 700,
        [lambda c: c["tenant"] == 57, lambda c: c["tenant"] == 78],
        "Factors are all zero while puntaje is set: the legacy UI did not persist the breakdown.",
        ["detail_lost", "normal_range"],
        ["New app must not render a 0-point breakdown; must fall back to persisted puntaje."])

    add("V-ADM-05", adm, lambda c: c["kind"] == "detail_lost" and c["puntaje"] == 1000,
        [lambda c: c["tenant"] == 57],
        "Maximum score with no persisted factor detail (legacy partial save).",
        ["detail_lost", "boundary_max"],
        ["Same as V-ADM-04 at the scale ceiling."])

    add("V-ADM-06", adm, lambda c: c["kind"] == "inconsistent",
        [], "Factor columns sum to a value different from the stored puntaje (partial/inconsistent write).",
        ["inconsistent"],
        ["Parity target is the stored puntaje; the factor vector must be flagged as suspect."])

    add("V-ADM-07", adm, lambda c: c["puntaje"] == 0,
        [], "Score zero with all factors zero.",
        ["zero_score"],
        ["Zero must be distinguishable from missing/ungraded."])

    add("V-ADM-08", adm, lambda c: c["kind"] == "recomputable" and num(c["row"]["grado"]) == 0 and c["puntaje"] > 0,
        [], "Scored but ungraded: grade was never assigned.",
        ["ungraded"],
        ["Grade derivation must produce a band even when the legacy grade is 0/empty."])

    add("V-ADM-09", adm, lambda c: str(c["row"]["status"]) == "0",
        [], "Inactive valuation record (status = 0).",
        ["inactive"],
        ["Must be excluded from matrices/derivations, not silently included."])

    pair = [c for c in adm if c["row"]["id_cargo"] == 166]
    if len(pair) == 2:
        for c in pair:
            used.add((c["table"], row_pk(c)))
        fixtures.append({
            "fixture_id": "V-ADM-10", "kind": "valuation", "provisional": True, "reverify_after": REVERIFY,
            "source_rows": [{"table": c["table"], "pk": row_pk(c)} for c in pair],
            "tenant_id": pair[0]["tenant"], "category": pair[0]["cargo_categoria"],
            "selection_reason": "Two valuation rows exist for the same cargo (166) with different scores.",
            "coverage_tags": ["duplicate_row"],
            "expected_edge_cases": ["Which row wins on read?", "Ordering must be deterministic (e.g. highest id)."],
            "observed": {"puntajes": [c["puntaje"] for c in pair], "grados": [c["row"]["grado"] for c in pair],
                         "cargo_id": 166, "derivations": [c["kind"] for c in pair]},
        })
    else:
        gaps.append({"fixture_id": "V-ADM-10", "reason": "duplicate cargo 166 not found twice"})

    add("V-ADM-11", adm, lambda c: c["cargo"] is None,
        [], "Valuation references a cargo id that no longer exists (orphan).",
        ["invalid_reference"],
        ["Must not crash; must surface as missing cargo in the UI and be excluded from matrices."])

    add("V-ADM-12", adm, lambda c: c["tenant"] == 83,
        [lambda c: c["kind"] == "recomputable"],
        "Row belongs to the shared catalog tenant 83.",
        ["shared_tenant_83"],
        ["Tenant 83 is visible to every company (see ADR 0002); must not be treated as a customer."])

    add("V-ADM-13", adm, lambda c: c["tenant"] == 0,
        [lambda c: c["kind"] == "recomputable"],
        "Row belongs to tenant 0, which is not a company in empresas (unassigned legacy data).",
        ["tenant_zero", "recomputable"],
        ["Tenant 0 must be handled explicitly: excluded from tenant scopes or migrated to a synthetic owner."])

    # --- workshop (7) ---
    add("V-TAL-01", tal, lambda c: c["kind"] == "recomputable",
        [lambda c: c["tenant"] == 57],
        "Fully recomputable workshop valuation (workshop has fewer factors than administrative).",
        ["recomputable", "workshop_factor_set"],
        ["Workshop factors exclude financiera/supervision; sum must use the 12 workshop factors."])

    add("V-TAL-02", tal, lambda c: c["kind"] == "detail_lost" and c["puntaje"] == 1000,
        [], "Workshop maximum score with no persisted factor detail.",
        ["detail_lost", "boundary_max"],
        ["Ceiling with missing breakdown."])

    add("V-TAL-03", tal, lambda c: c["puntaje"] == 0,
        [], "Workshop score zero.",
        ["zero_score"],
        ["Zero vs missing."])

    add("V-TAL-04", tal, lambda c: num(c["row"]["grado"]) == 0 and c["puntaje"] > 0,
        [], "Workshop scored but ungraded.",
        ["ungraded"],
        ["Grade derivation for workshop scales."])

    add("V-TAL-05", tal, lambda c: c["cargo"] is None,
        [], "Workshop valuation referencing a deleted cargo.",
        ["invalid_reference"],
        ["Orphan handling in the workshop track."])

    add("V-TAL-06", tal, lambda c: c["tenant"] == 83,
        [], "Workshop row in the shared catalog tenant.",
        ["shared_tenant_83"],
        ["Shared catalog in the workshop track."])

    add("V-TAL-07", tal, lambda c: c["tenant"] == 0,
        [], "Workshop row with unassigned tenant 0.",
        ["tenant_zero"],
        ["Tenant 0 in the workshop track."])

    # --- coverage gaps that this dataset cannot fill ---
    gaps.append({
        "tag": "acreditacion_special_codes",
        "reason": "acreditacion is '0' in 100% of rows (323/323 ADM, 84/84 TAL); no special codes exist to test.",
        "action": "Create synthetic fixtures in B0-25 or wait for the fresh dump (B0-07).",
    })
    gaps.append({
        "tag": "null_attributes",
        "reason": "There are 0 NULLs in the 14/12 factor columns of both valuation tables; MySQL NOT NULL defaults were used everywhere.",
        "action": "Synthetic NULL fixtures required for B0-25 (the new schema may allow NULL).",
    })
    return fixtures, gaps


def matrix_specs(data):
    m = enrich_matrix(data)
    used: set = set()
    fixtures, gaps = [], []

    def add(fid, matrix, pool, predicate, prefer, reason, tags, edge, observed_fn, extra=None):
        cands = [c for c in pool if predicate(c)]
        if not cands:
            gaps.append({"fixture_id": fid, "reason": "no candidate matches predicate", "tags": tags})
            return None
        c = pick(cands, used, prefer=prefer)
        if c is None:
            gaps.append({"fixture_id": fid, "reason": "all candidates used", "tags": tags})
            return None
        used.add((c["table"], row_pk(c)))
        f = fixture(fid, "matrix", c, reason, tags, edge, observed_fn(c), extra)
        f["matrix"] = matrix
        fixtures.append(f)
        return f

    # --- nomina (6) ---
    def nom_obs(c):
        r = c["row"]
        return {
            "id_empresa": r["id_empresa"], "id_cargo": r["id_cargo"], "id_departamento": r["id_departamento"],
            "sueldo_base": r["sueldo_base"], "sueldomensual": r["sueldomensual"],
            "paqueteanual": r["paqueteanual"], "factor": r["factor"],
            "annualisation_delta": c["annualisation_delta"],
            "id_tipodivisa": r["id_tipodivisa"], "montodivisa": r["montodivisa"],
            "periodo": r["periodo"], "status": r["status"], "cargo_categoria": c["cargo_categoria"],
        }

    add("M-NOM-01", "nomina", m["nomina"],
        lambda c: (c["tenant"] not in (0, 83) and c["annualisation_delta"] == 0
                   and c["row"]["factor"] == 14
                   and abs(c["row"]["sueldomensual"] - c["row"]["sueldo_base"] - 100) < 0.01),
        [lambda c: c["tenant"] == 74, lambda c: c["tenant"] == 72],
        "Normal payroll row: monthly = base + 100, annual package = monthly × factor 14.",
        ["recomputable_annualisation", "normal_tenant", "percentile_input"],
        ["paqueteanual = sueldomensual × factor must hold exactly.",
         "sueldo_base and sueldomensual are distinct inputs; the +100 rule is not documented."], nom_obs)

    add("M-NOM-02", "nomina", m["nomina"],
        lambda c: c["row"]["id"] == 46,
        [],
        "Factor 14 but the stored annual package is off by one currency unit (36252572 vs 36252573).",
        ["rounding"],
        ["Float rounding: legacy rounds/truncates; the new app must reproduce the same result."],
        lambda c: {**nom_obs(c), "expected_without_rounding": round(c["row"]["sueldomensual"] * 14, 4)})


    add("M-NOM-03", "nomina", m["nomina"],
        lambda c: c["row"]["factor"] == 0,
        [lambda c: c["row"]["id"] == 280],
        "Factor zero with a positive salary: annual package smaller than one month.",
        ["zero_factor", "division_by_zero_risk"],
        ["Must not divide by factor=0; package is stored, not derived."], nom_obs)

    add("M-NOM-04", "nomina", m["nomina"],
        lambda c: c["tenant"] == 0,
        [lambda c: c["row"]["id_tipodivisa"] == 233 and (c["row"]["montodivisa"] or 0) > 0],
        "Unassigned tenant 0 with a legacy period serial (24248) and a foreign-currency amount.",
        ["tenant_zero", "period_serial", "foreign_currency"], 
        ["Tenant 0 semantics.", "periodo is stored as a serial-like integer, not a period id."],
        lambda c: {**nom_obs(c),
                   "period_in_periodos_table": any(p["id"] == c["row"]["periodo"] for p in data["tables"]["periodos"]),
                   "periodos_ids": sorted(p["id"] for p in data["tables"]["periodos"])})

    add("M-NOM-05", "nomina", m["nomina"],
        lambda c: c["row"]["id"] == 501,
        [],
        "Workshop (category 2) payroll row in foreign currency 68 with a non-zero converted amount.",
        ["foreign_currency", "category_workshop", "percentile_input"],
        ["Workshop percentile buckets must use the same annual package rule.",
         "Currency conversion must not be applied twice (montodivisa is stored alongside sueldomensual)."], nom_obs)

    add("M-NOM-06", "nomina", m["nomina"],
        lambda c: c["row"]["id"] == 251,
        [],
        "Extreme low monthly salary (2.0) in foreign currency 68.",
        ["foreign_currency", "extreme_low_value"],
        ["Low-value rounding: sub-unit salaries must survive export/import."], nom_obs)

    doc_counts = collections.Counter(r["documento"] for r in data["tables"]["matriz_nomina"])
    # Placeholder documents ("3" x20, "123123" x15) are test junk, not employee duplicates.
    # Prefer a duplicate that occurs twice inside one real tenant (cross-tenant reuse is a
    # different finding, tracked in gaps).
    small = [(d, n) for d, n in doc_counts.items() if 2 <= n <= 3]
    small.sort(key=lambda dn: (-dn[1], str(dn[0])))
    group = []
    for doc, _ in small:
        rows = [c for c in m["nomina"] if c["row"]["documento"] == doc]
        tenants = {c["tenant"] for c in rows}
        if len(tenants) == 1 and tenants != {0}:
            group = rows
            break
    if group:
        for c in group:
            used.add((c["table"], row_pk(c)))
        fixtures.append({
            "fixture_id": "M-NOM-07", "kind": "matrix", "matrix": "nomina", "provisional": True,
            "reverify_after": REVERIFY,
            "source_rows": [{"table": "matriz_nomina", "pk": c["row"]["id"]} for c in group],
            "tenant_id": group[0]["tenant"], "category": group[0]["cargo_categoria"],
            "selection_reason": "The same document value appears on two payroll rows inside one tenant (placeholder-style document numbers such as '1' make this ambiguous).",
            "coverage_tags": ["duplicate_employee", "placeholder_document"],
            "expected_edge_cases": ["Are duplicates legitimate (two positions) or data-entry errors?",
                                    "Aggregations must not double-count unless intended.",
                                    "Placeholder documents ('1', '2', '3'…) cannot be used as employee identity."],
            "observed": {"row_ids": [c["row"]["id"] for c in group],
                         "duplicate_count": len(group),
                         "tenants": sorted({c["tenant"] for c in group})},
        })
    else:
        gaps.append({"fixture_id": "M-NOM-07", "reason": "no intra-tenant duplicate document group"})

    # --- jerarquizacion (4) ---
    def jer_obs(c):
        r = c["row"]
        return {k: r[k] for k in ("sueldomin", "porcentaje_grados", "porcentaje_pasos",
                                  "sueldomin_anual", "asignacion", "por_defecto")}
    add("M-JER-01", "jerarquizacion", m["jerarquizacion"],
        lambda c: c["row"]["id"] == 1,
        [], "Configured band for tenant 57 (non-default assignment, sueldomin 100).",
        ["configured_band", "non_default", "grade_band"], ["Band minimum and step percentages must round like legacy."], jer_obs)
    add("M-JER-02", "jerarquizacion", m["jerarquizacion"],
        lambda c: c["row"]["id"] == 24,
        [], "Configured band for the shared catalog tenant 83.",
        ["configured_band", "shared_tenant_83", "grade_band"], ["Shared tenant band visibility."], jer_obs)
    add("M-JER-03", "jerarquizacion", m["jerarquizacion"],
        lambda c: c["row"]["id"] == 138,
        [], "High configured band (sueldomin 8500) for tenant 93.",
        ["configured_band", "high_value", "grade_band"], ["Large numbers and percentage rounding."], jer_obs)
    add("M-JER-04", "jerarquizacion", m["jerarquizacion"],
        lambda c: c["row"]["id"] == 59,
        [], "Unconfigured band (sueldomin 0, por_defecto default).",
        ["unconfigured_band", "grade_band"], ["No band configured: results pages must show an empty state, not zeros that look real."], jer_obs)

    # --- resultados (4) ---
    def res_obs(c):
        r = c["row"]
        return {k: r[k] for k in ("presupuesto_mensual", "presupuesto_anual",
                                  "ventas_mensual", "ventas_anual")}

    add("M-RES-01", "resultados", m["resultados"],
        lambda c: c["row"]["id_matriz_resultado"] == 24,
        [], 'Localized decimal strings ("588.000,00") parsed as numbers: thousand and decimal separators inverted vs en-US.',
        ["localized_numbers"], ["Parsing must use es-VE semantics, not floatval()."], res_obs)
    add("M-RES-02", "resultados", m["resultados"],
        lambda c: c["row"]["id_matriz_resultado"] == 136,
        [], "Localized numbers with category 1 (administrative) for tenant 93.",
        ["localized_numbers", "category_admin"], ["Category split in the indicators."], res_obs)
    add("M-RES-03", "resultados", m["resultados"],
        lambda c: c["row"]["id_empresa"] == 59,
        [], "All indicator inputs are the string '0' — the empty-indicator state.",
        ["empty_state"], ["Zero vs not-configured distinction."], res_obs)

    # --- desempeno (2) ---
    def des_obs(c):
        r = c["row"]
        return {k: r[k] for k in ("aumento_propuesto", "aumento_aprobado", "nuevo_sueldo_base_sugerido",
                                  "efectivo_a_partir", "bonos", "moneda_bono")}
    add("M-DES-01", "desempeno", m["desempeno"],
        lambda c: c["row"]["id"] == 2,
        [], "Approved increase with a bond in VEF and a concrete effective date.",
        ["approved_increase", "bond_vef"], ["Approved vs proposed fields must not be mixed."], des_obs)
    add("M-DES-02", "desempeno", m["desempeno"],
        lambda c: c["row"]["efectivo_a_partir"] == "0000-00-00",
        [], "Zero-date effective date ('0000-00-00') — invalid in PostgreSQL.",
        ["zero_date"], ["Must become NULL, not 0001-01-01 or 1970-01-01."], des_obs)

    # --- beneficios (2) ---
    def benefit_fixture(fid, tenant, reason, tags, edge):
        ben_rows = [r for r in data["tables"]["beneficios"] if r["id_empresa"] == tenant]
        if not ben_rows:
            gaps.append({"fixture_id": fid, "reason": f"no beneficios rows for tenant {tenant}"})
            return
        fijo = next((r for r in ben_rows if r["tipo_pago"] == "Fijo"), None)
        ocasional = next((r for r in ben_rows if r["tipo_pago"] == "Ocasional"), None)
        chosen = [r for r in (fijo, ocasional) if r]
        calc = [c for c in data["tables"]["calculos_beneficios"]
                if c["id_beneficio"] in {r["id"] for r in chosen}]
        for c in calc:
            used.add(("calculos_beneficios", c["id"]))
        fixtures.append({
            "fixture_id": fid, "kind": "matrix", "matrix": "beneficios", "provisional": True,
            "reverify_after": REVERIFY,
            "source_rows": [{"table": "beneficios", "pk": r["id"]} for r in chosen],
            "tenant_id": tenant, "category": None,
            "selection_reason": reason,
            "coverage_tags": tags,
            "expected_edge_cases": edge,
            "observed": {
                "benefit_ids": [r["id"] for r in chosen],
                "tipo_pago": {r["id"]: r["tipo_pago"] for r in chosen},
                "calculation_row_ids": [c["id"] for c in calc],
                "calculation_rows": [{"id": c["id"], "id_periodo": c["id_periodo"],
                                      "monto": c["monto"], "cantidad_trabajadores": c["cantidad_trabajadores"],
                                      "frecuencia": c["frecuencia"], "presupuesto": c["presupuesto"],
                                      "total": c["total"], "diferencia": c["diferencia"]} for c in calc],
                "stored_total_all_zero": all(num(c["total"]) == 0 for c in calc) if calc else None,
                "period_ids": sorted({c["id_periodo"] for c in calc}),
            },
        })

    benefit_fixture("M-BEN-01", 83,
                    "Largest benefits set (tenant 83) with both Fijo and Ocasional rows and two periods (5, 6).",
                    ["benefits_mixed_types", "shared_tenant_83", "benefits_cost", "period"],
                    ["Fijo vs Ocasional cost treatment must match legacy totals.",
                     "calculos_beneficios.total and .diferencia are stored as 0; the totals are computed in the page, so the expected output must be captured from the rendered table (B0-27)."])
    benefit_fixture("M-BEN-02", 93,
                    "Tenant 93 benefits set (8 rows, all Fijo) linked to the configured band M-JER-03 and one period (12).",
                    ["benefits_single_type", "benefits_cost", "period"],
                    ["Combination with a configured band.", "Single frequency/period only."])

    # --- cross-matrix (2) ---
    for idx, tenant in enumerate((93, 57), start=1):
        nomina_rows = [c for c in m["nomina"] if c["tenant"] == tenant]
        jer_rows = [c for c in m["jerarquizacion"] if c["tenant"] == tenant]
        res_rows = [c for c in m["resultados"] if c["tenant"] == tenant]
        if not (nomina_rows and jer_rows and res_rows):
            gaps.append({"fixture_id": f"M-CROSS-0{idx}", "reason": f"tenant {tenant} lacks one of nomina/jerarquizacion/resultados"})
            continue
        src = ([{"table": "matriz_nomina", "pk": c["row"]["id"]} for c in nomina_rows[:2]]
               + [{"table": "matriz_jerarquizacion", "pk": c["row"]["id"]} for c in jer_rows]
               + [{"table": "matriz_resultados", "pk": c["row"]["id_matriz_resultado"]} for c in res_rows])
        fixtures.append({
            "fixture_id": f"M-CROSS-0{idx}", "kind": "matrix", "matrix": "cross_matrix",
            "provisional": True, "reverify_after": REVERIFY,
            "source_rows": src, "tenant_id": tenant,
            "category": jer_rows[0]["categoria"],
            "selection_reason": f"Tenant {tenant} has rows in payroll, hierarchy and results; exercises the join chain.",
            "coverage_tags": ["cross_matrix", "tenant_join_chain", "percentile_input"],
            "expected_edge_cases": ["Band lookup by grade for real salaries.",
                                    "Percentile buckets must use the same annual package as the payroll matrix."],
            "observed": {"nomina_rows": len(nomina_rows), "jerarquizacion_rows": len(jer_rows),
                         "resultados_rows": len(res_rows),
                         "jerarquizacion_categoria": jer_rows[0]["categoria"]},
        })

    gaps.append({
        "tag": "null_inputs",
        "reason": "No NULLs exist in matriz_nomina inputs (sueldo_base/sueldomensual/paqueteanual/factor) or in matriz_jerarquizacion/matriz_resultados numeric text columns.",
        "action": "Synthetic NULL fixtures required for B0-27."})
    gaps.append({
        "tag": "negative_values",
        "reason": "No negative salary, factor or budget values exist in the snapshot.",
        "action": "Add synthetic negative-value fixtures; the legacy UI never produced them."})
    return fixtures, gaps


# ------------------------------------------------------------------------- emit

CAPTURE_CONTRACT = {
    "valuation": [
        "capture_url (see fixture.capture)",
        "rendered HTML of the valuation form with its persisted values",
        "the posted form field values that produced the stored row",
        "server-rendered puntaje and grado",
        "the persisted valoracion row after save",
    ],
    "matrix": [
        "capture_url(s) for the matrix page(s) at the fixture tenant",
        "rendered HTML of every table",
        "the JSON payloads fetched by the page (datos_grafica.php, datos_indicadores.php)",
        "chart configuration and axis labels",
        "exported Excel/PDF when the page offers it",
    ],
}

ASSUMPTIONS = [
    "All fixture rows come from the 2024-04-26 dump, not from live production; row ids and values must be re-checked after B0-07/B0-11.",
    "`grado` mixes numeric and Roman-numeral vocabularies (8/323 ADM and 3/84 TAL rows are Roman); the live schema may have normalised this.",
    "`acreditacion` is '0' in 100% of rows, so special-code behaviour cannot be tested from this dataset.",
    "There are no NULLs in the valuation factor columns or the payroll numeric inputs; NULL handling needs synthetic fixtures.",
    "`periodo` in matriz_nomina is a serial-like integer (e.g. 24248) and does not exist in `periodos`; the mapping to periodos.id is unknown.",
    "Tenant 0 is not a company in `empresas`; 152/315 payroll rows and 129/323 administrative valuations belong to it.",
    "Tenant 83 is the shared catalog, not a customer (ADR 0002).",
    "`puntaje` does not equal the sum of factor columns in 189/323 ADM and 39/84 TAL rows (detail not persisted); parity must use the stored puntaje.",
    "`matriz_resultados` numeric columns are localized strings ('588.000,00'), not numbers.",
    "`calculos_beneficios.total` and `.diferencia` are stored as 0; totals are computed in the page.",
    "There are no negative amounts, no zero dates outside matriz_desempeno, and no foreign keys.",
]

MATRIX_ROUTES = {
    "nomina": "/matriz-nomina/?ca={category}",
    "jerarquizacion": "/matriz-jerarquizacion/",
    "resultados": "/matriz-resultados/?ca={category}&as=1",
    "desempeno": "/matriz-desempeno/?ca={category}",
    "beneficios": "/matriz-beneficios/",
    "cross_matrix": "/matriz-nomina/?ca={category} + /matriz-jerarquizacion/ + /matriz-resultados/?ca={category}&as=1",
}


def attach_capture(kind, fixtures):
    for f in fixtures:
        obs = f.get("observed") or {}
        if kind == "valuation":
            if f.get("category") and obs.get("cargo_id"):
                adm = str(f["category"]) == "1"
                page = "valoracion-adm" if adm else "valoracion-taller"
                ca = "1" if adm else "2"
                f["capture"] = {
                    "page": f"/cargos/{page}?idc={obs['cargo_id']}&ca={ca}",
                    "json": [],
                    "note": "idc is the cargo id, not the valoracion primary key",
                }
            else:
                f["capture"] = {"page": None, "json": [],
                                "note": "orphan cargo or unknown category: the legacy page cannot be opened by idc"}
        else:
            cat = f.get("category") or "1"
            template = MATRIX_ROUTES.get(f.get("matrix", ""), "")
            f["capture"] = {
                "page": template.replace("{category}", str(cat)),
                "json": ["/matriz-nomina/datos_grafica.php",
                         "/matriz-jerarquizacion/datos_grafica.php",
                         "/matriz-resultados/datos_grafica.php",
                         "/matriz-resultados/datos_indicadores.php"],
            }
    return fixtures


def coverage_block(kind, fixtures):
    by_tag = {}
    for f in fixtures:
        for t in f["coverage_tags"]:
            by_tag.setdefault(t, []).append(f["fixture_id"])
    dims = {}
    rules = {
        "valuation": {
            "normal": ["normal_range"], "boundary": ["boundary_threshold", "boundary_max"],
            "invalid_reference": ["invalid_reference"], "duplicate": ["duplicate_row"],
            "inactive": ["inactive"], "zero_score": ["zero_score"], "ungraded": ["ungraded"],
            "missing_factor_detail": ["detail_lost"], "inconsistent_sum": ["inconsistent"],
            "shared_catalog_tenant": ["shared_tenant_83"], "unassigned_tenant": ["tenant_zero"],
            "grade_vocabulary": ["mixed_grade_vocabulary"], "grade_mismatch": ["grade_mismatch"],
            "workshop_factor_set": ["workshop_factor_set"],
        },
        "matrix": {
            "percentile_inputs": ["percentile_input", "duplicate_employee"],
            "category_workshop": ["category_workshop"],
            "grade_bands": ["grade_band"],
            "periods": ["period_serial", "period"],
            "rounding": ["rounding", "recomputable_annualisation"],
            "localized_numbers": ["localized_numbers"],
            "duplicates": ["duplicate_employee", "placeholder_document"],
            "zero_dates": ["zero_date"],
            "currency": ["foreign_currency"],
            "zero_factor": ["zero_factor"],
            "empty_state": ["empty_state"],
            "benefits_cost": ["benefits_cost"],
            "shared_catalog_tenant": ["shared_tenant_83"],
            "unassigned_tenant": ["tenant_zero"],
            "cross_matrix": ["cross_matrix"],
        },
    }.get(kind, {})
    for dim, tags in rules.items():
        ids = sorted({fid for t in tags for fid in by_tag.get(t, [])})
        if ids:
            dims[dim] = ids
    if kind == "matrix":
        dims["matrices"] = sorted({f.get("matrix") for f in fixtures if f.get("matrix")})
    return {"by_tag": dict(sorted(by_tag.items())), "by_dimension": dims}


def build_catalogue(kind: str, data: dict, fixtures: list, gaps: list) -> dict:
    return {
        "catalogue": kind,
        "version": CATALOGUE_VERSION,
        "provisional": True,
        "generated_at": "2026-12-05",
        "provenance": {
            "source_file": "Legacy/u790948797_sidecoms (2).sql",
            "sha256": data["dump_sha256"],
            "dump_generated_at": "2024-04-26T15:57:00 (phpMyAdmin 5.2.1, MariaDB 10.11.7-cll-lve)",
            "parser": "tools/phase0/fixtures/dump_parser.py",
            "row_counts": {t: len(data["tables"][t]) for t in (
                "valoracioncargosadmon", "valoracioncargostaller", "matriz_nomina",
                "matriz_jerarquizacion", "matriz_resultados", "matriz_desempeno", "beneficios")},
        },
        "reverify_after": REVERIFY,
        "capture_contract": CAPTURE_CONTRACT[kind],
        "assumptions_to_reverify": ASSUMPTIONS,
        "coverage": coverage_block(kind, fixtures),
        "fixtures": fixtures,
        "coverage_gaps": gaps,
    }


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--emit", action="store_true")
    ap.add_argument("--check", action="store_true")
    args = ap.parse_args()

    data = load()
    v_fixtures, v_gaps = valuation_specs(data)
    m_fixtures, m_gaps = matrix_specs(data)

    if args.check:
        errors = []
        for name, items, want in (("valuation", v_fixtures, 20), ("matrix", m_fixtures, 20)):
            if len(items) != want:
                errors.append(f"{name}: {len(items)} fixtures, expected {want}")
            ids = [f["fixture_id"] for f in items]
            if len(ids) != len(set(ids)):
                errors.append(f"{name}: duplicate fixture ids")
            for f in items:
                for src in f["source_rows"]:
                    if not any(r.get("id", r.get("id_matriz_resultado")) == src["pk"]
                               for r in data["tables"][src["table"]]):
                        errors.append(f"{f['fixture_id']}: missing source {src['table']}#{src['pk']}")
                if not f.get("provisional"):
                    errors.append(f"{f['fixture_id']}: not marked provisional")
        print("check:", "OK" if not errors else "FAILED")
        for e in errors:
            print(" -", e)
        return 0 if not errors else 1

    if not args.emit:
        ap.print_help()
        return 2

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ART_DIR.mkdir(parents=True, exist_ok=True)
    for name, fixtures, gaps in (("valuation", v_fixtures, v_gaps), ("matrix", m_fixtures, m_gaps)):
        attach_capture(name, fixtures)
        payload = build_catalogue(name, data, fixtures, gaps)
        (OUT_DIR / f"{name}-fixtures.json").write_text(
            json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        covered = collections.Counter(t for f in fixtures for t in f["coverage_tags"])
        report = {"kind": name, "fixtures": len(fixtures), "tags": dict(sorted(covered.items())),
                  "gaps": gaps}
        (ART_DIR / f"{name}-selection-report.json").write_text(
            json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"{name}: {len(fixtures)} fixtures, {len(covered)} tags, {len(gaps)} gaps")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
