#!/usr/bin/env python3
"""Validate the signed 74-table disposition worklist (T0-03)."""
from __future__ import annotations

import csv
import sys
from collections import Counter
from pathlib import Path

TEMPLATE = Path("docs/migration/table_reconciliation.template.csv")
OWNER = Path("docs/migration/table_reconciliation.owner.csv")
EXPECTED_COUNTS = {"keep": 36, "owner-confirmation": 11, "dead/archive": 27}
SNAPSHOT = "aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a"


def main() -> int:
    try:
        template = list(csv.DictReader(TEMPLATE.open(encoding="utf-8")))
        owner = list(csv.DictReader(OWNER.open(encoding="utf-8")))
    except OSError as error:
        print(f"disposition-check: cannot read files: {error}", file=sys.stderr)
        return 2

    names = [row["table_name"] for row in template]
    owner_names = [row["table_name"] for row in owner]
    errors: list[str] = []
    if len(names) != 74 or len(set(names)) != 74:
        errors.append("template must contain 74 unique tables")
    if owner_names != names:
        errors.append("owner worklist must match template names exactly")
    if any(row["disposition"] != "UNRESOLVED" for row in template):
        errors.append("template must remain all UNRESOLVED")
    if any(row["owner_decision"] != "approved" or row["owner_date"] != "2026-12-06" for row in owner):
        errors.append("every owner row must be approved on 2026-12-06")

    counts = Counter(row["disposition"] for row in owner)
    if dict(counts) != EXPECTED_COUNTS:
        errors.append(f"disposition counts are {dict(counts)}, expected {EXPECTED_COUNTS}")

    for row in owner:
        if row["disposition"] != "dead/archive":
            continue
        table = row["table_name"]
        if row["archive_location"] != f"archive/legacy-mysql/aaf49d36/{table}.sql.gz":
            errors.append(f"{table}: archive_location mismatch")
        if row["retention_owner"] != "Alex Campos Velazquez":
            errors.append(f"{table}: retention_owner missing")
        if not row["recoverability"].endswith(SNAPSHOT):
            errors.append(f"{table}: recoverability missing snapshot")

    if errors:
        for error in errors:
            print(f"disposition-check: FAIL: {error}", file=sys.stderr)
        return 1

    print(
        "disposition-check: PASS "
        f"({len(owner)} tables; keep=36, owner-confirmation=11, dead/archive=27; "
        "template unchanged)"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
