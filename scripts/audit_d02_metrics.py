#!/usr/bin/env python3
"""Recompute the D-02 valuation metrics from the legacy dump (read-only).

This is an audit helper, not ETL and not business logic. It parses the dump
with the same dependency-free parser used by ``reconcile_legacy_evidence.py``
and prints aggregate counts only: no names, salaries, documents, credentials,
or row values.

Definitions
-----------
Grade copies:
    Inner join ``valoracioncargosadmon`` / ``valoracioncargostaller`` to
    ``cargos`` on ``id_cargo = cargos.id``. Compare the raw, trimmed
    ``cargos.grado`` and ``valoracion*.grado`` strings. Disagreement includes
    empty-vs-non-empty and ``0``-vs-token pairs.

Score:
    For every valuation row, compare the stored ``puntaje`` with the
    unweighted sum of the 14 administrative or 12 workshop factor columns.
    "All-zero" means every factor column is zero; the stored score may still
    be non-zero, which is the client-authoritative-save defect.

Usage:
    python3 scripts/audit_d02_metrics.py
    python3 scripts/audit_d02_metrics.py --dump 'Legacy/BPlaboral_database_dump.sql'
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path
from typing import Dict, List, Optional, Sequence

import reconcile_legacy_evidence as evidence

ADMIN_FACTORS = [
    "educacion", "experiencia", "problemas", "supervision", "financiera",
    "maquinarias", "contactos", "decisiones", "informacion", "esfuerzo",
    "mental", "sensorial", "ambiental", "riesgo",
]
WORKSHOP_FACTORS = [
    "educacion", "experiencia", "problemas", "maquinarias", "contactos",
    "decisiones", "informacion", "esfuerzo", "mental", "sensorial",
    "ambiental", "riesgo",
]


def _integer(value: Optional[str]) -> Optional[int]:
    if value is None:
        return None
    try:
        return int(str(value).strip())
    except ValueError:
        return None


def _grade(value: Optional[str]) -> str:
    return (value or "").strip()


def analyse(name: str, rows: Sequence[Dict[str, Optional[str]]],
            factors: List[str], cargos_by_id: Dict[str, Dict[str, Optional[str]]]) -> Dict[str, int]:
    joined = [row for row in rows if row.get("id_cargo") in cargos_by_id]
    score_match = score_mismatch = 0
    all_zero = all_zero_stored_zero = all_zero_stored_nonzero = 0
    nonzero_mismatch = 0
    grade_equal = grade_disagree = 0
    for row in rows:
        factor_sum = sum(
            value or 0 for value in (_integer(row.get(factor)) for factor in factors)
        )
        stored = _integer(row.get("puntaje"))
        zero_factors = all((_integer(row.get(factor)) or 0) == 0 for factor in factors)
        if stored == factor_sum:
            score_match += 1
        else:
            score_mismatch += 1
            if not zero_factors:
                nonzero_mismatch += 1
        if zero_factors:
            all_zero += 1
            if stored == 0:
                all_zero_stored_zero += 1
            else:
                all_zero_stored_nonzero += 1
    for row in joined:
        cargo = cargos_by_id[row["id_cargo"]]
        if _grade(cargo.get("grado")) == _grade(row.get("grado")):
            grade_equal += 1
        else:
            grade_disagree += 1
    return {
        "rows": len(rows),
        "joined": len(joined),
        "orphans": len(rows) - len(joined),
        "grade_equal": grade_equal,
        "grade_disagree": grade_disagree,
        "score_match": score_match,
        "score_mismatch": score_mismatch,
        "all_zero": all_zero,
        "all_zero_stored_zero": all_zero_stored_zero,
        "all_zero_stored_nonzero": all_zero_stored_nonzero,
        "nonzero_mismatch": nonzero_mismatch,
    }


def main(argv: Optional[Sequence[str]] = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dump", type=Path, default=None)
    args = parser.parse_args(argv)
    dump = evidence.resolve_dump_path(args.dump)
    if not dump.is_file():
        print(f"ERROR: dump not found: {dump}", file=sys.stderr)
        return 2
    sql = evidence._read_text(dump)
    columns = evidence.parse_table_columns(sql)
    rows = evidence.parse_insert_rows(sql, columns)
    cargos = rows.get("cargos", [])
    cargos_by_id = {cargo["id"]: cargo for cargo in cargos if cargo.get("id") is not None}

    admin = analyse(
        "Administrative", rows.get("valoracioncargosadmon", []), ADMIN_FACTORS, cargos_by_id
    )
    workshop = analyse(
        "Workshop", rows.get("valoracioncargostaller", []), WORKSHOP_FACTORS, cargos_by_id
    )

    print(f"Dump: {dump}")
    print(f"cargos={len(cargos)} admin_valorations={admin['rows']} "
          f"workshop_valorations={workshop['rows']}")
    print()
    print("| Metric | Administrative | Workshop | Definition |")
    print("|---|---:|---:|---|")
    print(f"| Valuation rows | {admin['rows']} | {workshop['rows']} | all rows in the valuation table |")
    print(f"| Rows joined to a cargo | {admin['joined']} | {workshop['joined']} | `id_cargo` matches `cargos.id` |")
    print(f"| Orphan valuations | {admin['orphans']} | {workshop['orphans']} | `id_cargo` absent from `cargos` |")
    print(f"| Grade copies equal | {admin['grade_equal']} | {workshop['grade_equal']} | `cargos.grado` == `valoracion*.grado` (trimmed) |")
    print(f"| Grade copies disagree | {admin['grade_disagree']} | {workshop['grade_disagree']} | joined rows where the two grade copies differ |")
    print(f"| Score match | {admin['score_match']} | {workshop['score_match']} | stored `puntaje` == unweighted factor sum |")
    print(f"| Score mismatch | {admin['score_mismatch']} | {workshop['score_mismatch']} | stored `puntaje` != factor sum |")
    print(f"| All factors zero | {admin['all_zero']} | {workshop['all_zero']} | every factor column is 0 |")
    print(f"| All-zero, stored score 0 | {admin['all_zero_stored_zero']} | {workshop['all_zero_stored_zero']} | consistent zero rows |")
    print(f"| All-zero, stored score non-zero | {admin['all_zero_stored_nonzero']} | {workshop['all_zero_stored_nonzero']} | client score without factor detail |")
    print(f"| Non-zero factors, score mismatch | {admin['nonzero_mismatch']} | {workshop['nonzero_mismatch']} | mismatch not explained by all-zero rows |")
    print()
    print("No row values were printed; counts are aggregate only.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
