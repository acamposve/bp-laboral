#!/usr/bin/env python3
"""Fail when `dotnet list package --vulnerable --format json` reports a package.

Usage:
    dotnet list BPlaboral.slnx package --vulnerable --include-transitive --format json > vulnerabilities.json
    python3 scripts/check_vulnerabilities.py vulnerabilities.json

Exit codes:
    0  audit parsed and no vulnerable package was reported
    1  at least one vulnerable package was reported
    2  the audit JSON could not be read or had no project list
"""
from __future__ import annotations

import json
import sys
from pathlib import Path


def find_vulnerabilities(node: object, path: str = "$") -> list[str]:
    findings: list[str] = []
    if isinstance(node, dict):
        for key, value in node.items():
            child = f"{path}.{key}"
            if key == "vulnerabilities" and value:
                findings.append(child)
            else:
                findings.extend(find_vulnerabilities(value, child))
    elif isinstance(node, list):
        for index, value in enumerate(node):
            findings.extend(find_vulnerabilities(value, f"{path}[{index}]"))
    return findings


def main() -> int:
    if len(sys.argv) != 2:
        print("usage: check_vulnerabilities.py <audit.json>", file=sys.stderr)
        return 2

    path = Path(sys.argv[1])
    try:
        audit = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        print(f"vulnerability-audit: cannot read {path}: {error}", file=sys.stderr)
        return 2

    if not isinstance(audit, dict) or not isinstance(audit.get("projects"), list):
        print("vulnerability-audit: audit has no projects list", file=sys.stderr)
        return 2

    findings = find_vulnerabilities(audit)
    if findings:
        print(f"vulnerability-audit: FAIL ({len(findings)} vulnerable package(s))", file=sys.stderr)
        for finding in findings:
            print(f"vulnerability-audit: {finding}", file=sys.stderr)
        return 1

    print(f"vulnerability-audit: PASS ({len(audit['projects'])} project(s), no vulnerable packages)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
