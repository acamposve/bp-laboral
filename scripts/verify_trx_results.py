#!/usr/bin/env python3
"""Verify that a test run produced results and that none of them was skipped.

CI uses this after `dotnet test` to enforce the T0-07a acceptance criterion: the
pipeline must never report green while tests were skipped. It replaces a shell
`grep` pipeline, whose exit status is ambiguous when nothing matches.

Usage:
    python3 scripts/verify_trx_results.py TestResults

Exit codes:
    0  at least one TRX file was inspected, it contained results, and none had
       outcome "NotExecuted"
    1  one or more results had outcome "NotExecuted" (skipped tests)
    2  no TRX file was found in the given directory
    3  a TRX file could not be parsed, or contained no test results at all

The script only uses the Python standard library. It never opens a network
connection, never reads application data, and prints test names only.
"""

from __future__ import annotations

import argparse
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path
from typing import Iterable, List, Sequence

TRX_GLOB = "*.trx"
SKIPPED_OUTCOME = "NotExecuted"
MAX_REPORTED_SKIPS = 50


def local_name(tag: str) -> str:
    """Return the element name without its XML namespace."""
    return tag.rsplit("}", 1)[-1]


def iter_results(tree: ElementTree.ElementTree) -> Iterable[ElementTree.Element]:
    """Yield every <UnitTestResult> element, ignoring the TRX namespace."""
    for element in tree.iter():
        if local_name(element.tag) == "UnitTestResult":
            yield element


def collect(
    trx_files: Sequence[Path],
) -> tuple[int, dict[str, int], List[str]]:
    """Return (result count, outcome counts, skipped test names)."""
    outcomes: dict[str, int] = {}
    skipped: List[str] = []
    total = 0

    for path in trx_files:
        tree = ElementTree.parse(path)
        for result in iter_results(tree):
            total += 1
            outcome = result.get("outcome") or "Unknown"
            outcomes[outcome] = outcomes.get(outcome, 0) + 1

            if outcome == SKIPPED_OUTCOME:
                name = result.get("testName") or "<unnamed>"
                skipped.append(f"{name}  [{path.name}]")

    return total, outcomes, skipped


def main(argv: Sequence[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "directory",
        nargs="?",
        default="TestResults",
        type=Path,
        help="directory to search recursively for .trx files (default: TestResults)",
    )
    args = parser.parse_args(argv)

    directory: Path = args.directory
    if not directory.is_dir():
        print(f"ERROR: '{directory}' does not exist; no test results to inspect.", file=sys.stderr)
        return 2

    trx_files = sorted(directory.rglob(TRX_GLOB))
    if not trx_files:
        print(
            f"ERROR: no {TRX_GLOB} file found under '{directory}'; "
            "refusing to report success without test results.",
            file=sys.stderr,
        )
        return 2

    try:
        total, outcomes, skipped = collect(trx_files)
    except ElementTree.ParseError as error:
        print(f"ERROR: could not parse a TRX file: {error}", file=sys.stderr)
        return 3

    if total == 0:
        print(
            f"ERROR: {len(trx_files)} TRX file(s) under '{directory}' contain no test "
            "results; refusing to report success.",
            file=sys.stderr,
        )
        return 3

    summary = ", ".join(f"{name}={count}" for name, count in sorted(outcomes.items()))
    print(f"Inspected {len(trx_files)} TRX file(s), {total} result(s): {summary}.")

    if skipped:
        print(
            f"ERROR: {len(skipped)} test(s) were skipped; CI must not skip tests.",
            file=sys.stderr,
        )
        for name in skipped[:MAX_REPORTED_SKIPS]:
            print(f"  skipped: {name}", file=sys.stderr)
        if len(skipped) > MAX_REPORTED_SKIPS:
            print(
                f"  ... and {len(skipped) - MAX_REPORTED_SKIPS} more.",
                file=sys.stderr,
            )
        return 1

    print("No tests were skipped.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
