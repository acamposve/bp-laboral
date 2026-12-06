#!/usr/bin/env python3
"""Fail if a tracked text file contains a likely real secret.

T0-09 secret gate. The scanner is intentionally conservative: it reports the
file, line and rule, never the matched value. Known synthetic markers and the
ephemeral CI PostgreSQL credential are allow-listed. It does not scan ignored
legacy data, build output, or the Git object database.

Usage:
    python3 scripts/scan_secrets.py
    python3 scripts/scan_secrets.py --root .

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

TEXT_EXTENSIONS = {
    ".cs", ".csproj", ".props", ".targets", ".json", ".yml", ".yaml",
    ".md", ".txt", ".sql", ".sh", ".ps1", ".py", ".config", ".xml",
    ".cshtml", ".html", ".css", ".js", ".toml", ".ini",
}

SKIP_DIRS = {".git", "Legacy", "bin", "obj", "TestResults", "node_modules", ".playwright"}
ALLOWED_MARKERS = (
    "SYNTH", "REDACTED", "not-a-real", "must-not-be-reported", "placeholder",
    "example.invalid", "example.com", "localhost", "127.0.0.1",
    "bplaboral_ci", "bplaboral_ci_ephemeral", "abc.def.ghi", "***",
)

PATTERNS = (
    ("private-key", re.compile(r"-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----", re.IGNORECASE)),
    ("aws-access-key", re.compile(r"\bAKIA[0-9A-Z]{16}\b")),
    ("github-token", re.compile(r"\bgh[pousr]_[A-Za-z0-9]{30,}\b")),
    ("connection-password", re.compile(r"(?i)\b(?:password|pwd)\s*=\s*(?P<value>[^;\s\"']+)")),
    ("bearer-token", re.compile(r"(?i)\bBearer\s+[A-Za-z0-9._~+/=-]{8,}")),
    ("assigned-secret", re.compile(
        r"(?i)\b(?:api[_-]?key|secret[_-]?key|client[_-]?secret|signing[_-]?key|"
        r"private[_-]?key|access[_-]?token|refresh[_-]?token|auth[_-]?token)\b"
        r"\s*[:=]\s*[\"']?(?P<value>[A-Za-z0-9_./+=\-]{8,})"
    )),
    ("yaml-password", re.compile(
        r"(?im)^\s*(?:password|postgres_password|db_password)\s*:\s*(?P<value>\S+)"
    )),
)


def is_allowed(value: str) -> bool:
    stripped = value.strip()
    if stripped.startswith("<") or stripped.startswith("${{"):
        return True
    lowered = value.lower()
    return any(marker.lower() in lowered for marker in ALLOWED_MARKERS)


def scan_text(path: str, text: str) -> list[tuple[str, int, str]]:
    findings: list[tuple[str, int, str]] = []
    for line_number, line in enumerate(text.splitlines(), start=1):
        for rule, pattern in PATTERNS:
            for match in pattern.finditer(line):
                value = match.groupdict().get("value") or match.group(0)
                if is_allowed(value):
                    continue
                findings.append((rule, line_number, path))
    return findings


def iter_files(root: Path) -> list[Path]:
    try:
        completed = subprocess.run(
            ["git", "-C", str(root), "ls-files", "-z", "--cached", "--others", "--exclude-standard"],
            check=True,
            capture_output=True,
        )
        relative = completed.stdout.decode("utf-8", errors="replace").split("\0")
        return [root / item for item in relative if item]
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
        print(f"secret-scan: cannot enumerate repository: {error}", file=sys.stderr)
        return 2

    findings: list[tuple[str, int, str]] = []
    for path in files:
        if any(part in SKIP_DIRS for part in path.parts):
            continue
        if path.suffix.lower() not in TEXT_EXTENSIONS or not path.is_file():
            continue
        try:
            text = path.read_text(encoding="utf-8", errors="replace")
        except OSError as error:
            print(f"secret-scan: cannot read {path}: {error}", file=sys.stderr)
            return 2

        findings.extend(scan_text(str(path.relative_to(root)), text))

    for rule, line, path in findings:
        print(f"secret-scan: {path}:{line}: {rule}")
    if findings:
        print(f"secret-scan: FAIL ({len(findings)} finding(s))", file=sys.stderr)
        return 1

    print(f"secret-scan: PASS ({len(files)} path(s) inspected)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
