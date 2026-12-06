#!/usr/bin/env python3
"""Fail if committed data/document files contain real-looking PII.

T0-09 PII gate. It scans data and documentation files, not C# source, so
synthetic redaction vectors and test code are not mistaken for data. Reserved
domains (`.invalid`, `.example`, `.test`) are accepted; all other email domains
are findings. Values are never printed.

Usage:
    python3 scripts/scan_pii.py
    python3 scripts/scan_pii.py --root .

Exit codes:
    0  no findings
    1  one or more findings
    2  the repository could not be enumerated
"""
from __future__ import annotations

import argparse
import re
import subprocess
import sys
from pathlib import Path

DATA_EXTENSIONS = {".json", ".csv", ".md", ".txt", ".sql", ".yml", ".yaml", ".xml", ".cshtml", ".html"}
SKIP_DIRS = {".git", "Legacy", "bin", "obj", "TestResults", "node_modules", ".playwright"}
ALLOWED_EMAIL_DOMAINS = (".invalid", ".example", ".test")
ALLOWED_MARKERS = ("SYNTH", "REDACTED", "not-a-real", "must-not-be-reported", "placeholder")

EMAIL = re.compile(r"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")
DOCUMENT = re.compile(r"(?i)\b(?:documento|cedula|cédula|dni|national[_-]?id|passport)\b\s*[:=]\s*[\"']?(?P<value>[0-9]{6,12})")
SALARY = re.compile(r"(?i)\b(?:salary|salario|sueldo|compensation)\b\s*[:=]\s*[\"']?(?P<value>[0-9][0-9.,]{2,})")
PHONE = re.compile(r"(?i)\b(?:telefono|teléfono|phone|mobile)\b\s*[:=]\s*[\"']?(?P<value>\+?[0-9][0-9 .\-]{7,})")


def allowed(value: str) -> bool:
    lowered = value.lower()
    return any(marker.lower() in lowered for marker in ALLOWED_MARKERS)


def scan_text(path: str, text: str) -> list[tuple[str, int, str]]:
    findings: list[tuple[str, int, str]] = []
    for line_number, line in enumerate(text.splitlines(), start=1):
        for match in EMAIL.finditer(line):
            domain = match.group(0).rsplit("@", 1)[-1].lower()
            if not domain.endswith(ALLOWED_EMAIL_DOMAINS):
                findings.append(("email", line_number, path))
        for rule, pattern in (("document", DOCUMENT), ("salary", SALARY), ("phone", PHONE)):
            for match in pattern.finditer(line):
                if not allowed(match.group("value")):
                    findings.append((rule, line_number, path))
    return findings


def iter_files(root: Path) -> list[Path]:
    try:
        completed = subprocess.run(
            ["git", "-C", str(root), "ls-files", "-z", "--cached", "--others", "--exclude-standard"],
            check=True,
            capture_output=True,
        )
        return [root / item for item in completed.stdout.decode("utf-8", errors="replace").split("\0") if item]
    except (OSError, subprocess.CalledProcessError):
        return [
            path
            for path in root.rglob("*")
            if path.is_file() and not any(part in SKIP_DIRS for part in path.parts)
        ]


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", default=".", help="repository root")
    args = parser.parse_args()
    root = Path(args.root).resolve()

    try:
        files = iter_files(root)
    except OSError as error:
        print(f"pii-scan: cannot enumerate repository: {error}", file=sys.stderr)
        return 2

    findings: list[tuple[str, int, str]] = []
    for path in files:
        if any(part in SKIP_DIRS for part in path.parts):
            continue
        if path.suffix.lower() not in DATA_EXTENSIONS or not path.is_file():
            continue
        try:
            text = path.read_text(encoding="utf-8", errors="replace")
        except OSError as error:
            print(f"pii-scan: cannot read {path}: {error}", file=sys.stderr)
            return 2
        findings.extend(scan_text(str(path.relative_to(root)), text))

    for rule, line, path in findings:
        print(f"pii-scan: {path}:{line}: {rule}")
    if findings:
        print(f"pii-scan: FAIL ({len(findings)} finding(s))", file=sys.stderr)
        return 1

    print(f"pii-scan: PASS ({len(files)} path(s) inspected)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
