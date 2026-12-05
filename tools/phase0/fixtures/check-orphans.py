#!/usr/bin/env python3
"""Verify that page-null valuation fixtures are genuine missing-cargo orphans.

A `capture.page = null` fixture is only valid if its `source_rows` still exist and the
referenced cargo no longer exists. If the cargo exists, the null page is a schema/parser
mismatch rather than an orphan, and the runner must not silently skip it.

Usage:
    python3 tools/phase0/fixtures/check-orphans.py
    python3 tools/phase0/fixtures/check-orphans.py --json
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import dump_parser as dp  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
DUMP = ROOT / "Legacy" / "u790948797_sidecoms (2).sql"
CATALOGUES = ("valuation", "matrix")


def find_row(rows: list[dict], pk) -> dict | None:
    for row in rows:
        if str(row.get("id")) == str(pk):
            return row
    return None


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--json", action="store_true", help="emit machine-readable JSON")
    args = parser.parse_args()

    sql = dp.load_dump(DUMP)
    cargos = dp.load_table(sql, "cargos")
    cargo_ids = {int(cargo["id"]) for cargo in cargos}
    max_cargo_id = max(cargo_ids) if cargo_ids else None
    table_cache: dict[str, list[dict]] = {}

    page_null: list[dict] = []
    page_present = 0
    errors: list[str] = []

    for name in CATALOGUES:
        catalogue = json.loads((ROOT / "docs/fixtures" / f"{name}-fixtures.json").read_text())
        for fixture in catalogue["fixtures"]:
            if fixture.get("kind") != "valuation":
                continue
            page = (fixture.get("capture") or {}).get("page")
            resolved = []
            fixture_errors = []

            for source in fixture["source_rows"]:
                table = source["table"]
                if table not in table_cache:
                    table_cache[table] = dp.load_table(sql, table)
                row = find_row(table_cache[table], source["pk"])
                if row is None:
                    fixture_errors.append(
                        f"{fixture['fixture_id']}: source row {table}.id={source['pk']} not found"
                    )
                    continue
                cargo_id = int(row["id_cargo"])
                resolved.append(
                    {
                        "table": table,
                        "pk": source["pk"],
                        "cargo_id": cargo_id,
                        "cargo_present": cargo_id in cargo_ids,
                    }
                )

            if fixture_errors:
                errors.extend(fixture_errors)
                continue

            if page is None:
                present = [item for item in resolved if item["cargo_present"]]
                if present:
                    errors.append(
                        f"{fixture['fixture_id']}: capture.page is null but cargo "
                        f"{present[0]['cargo_id']} exists; this is a schema/parser mismatch, not an orphan"
                    )
                    continue
                beyond_range = [
                    item for item in resolved
                    if max_cargo_id is not None and item["cargo_id"] > max_cargo_id
                ]
                if beyond_range:
                    errors.append(
                        f"{fixture['fixture_id']}: missing cargo {beyond_range[0]['cargo_id']} is beyond "
                        f"the parsed cargo range (max {max_cargo_id}); suspect a truncated parse"
                    )
                    continue
                page_null.append(
                    {
                        "fixture_id": fixture["fixture_id"],
                        "source_rows": resolved,
                        "reason": "cargo is absent from the parsed cargos table",
                    }
                )
            else:
                missing = [item for item in resolved if not item["cargo_present"]]
                if missing:
                    errors.append(
                        f"{fixture['fixture_id']}: capture.page is set but cargo "
                        f"{missing[0]['cargo_id']} is missing"
                    )
                    continue
                page_present += 1

    result = {
        "ok": not errors,
        "dump": str(DUMP.relative_to(ROOT)),
        "cargos_rows": len(cargos),
        "cargos_max_id": max_cargo_id,
        "page_null": page_null,
        "page_present_valuation_fixtures": page_present,
        "errors": errors,
    }

    if args.json:
        print(json.dumps(result, indent=2))
    else:
        print(f"orphan check: {'OK' if result['ok'] else 'FAIL'}")
        print(f"cargos table: {len(cargos)} rows, max id {max_cargo_id}")
        print(f"page-null fixtures: {len(page_null)}")
        for item in page_null:
            refs = ", ".join(
                f"{row['table']}.id={row['pk']} -> cargo {row['cargo_id']}"
                for row in item["source_rows"]
            )
            print(f"  {item['fixture_id']}: {refs} (cargo absent)")
        print(f"page-present valuation fixtures: {page_present}")
        print(f"errors: {len(errors)}")
        for error in errors:
            print(f"  ERROR {error}")

    return 0 if result["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
