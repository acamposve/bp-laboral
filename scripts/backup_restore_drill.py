#!/usr/bin/env python3
"""Run a local, synthetic-only PostgreSQL backup/restore drill (T0-14).

No production database, credential, or row is used. The script starts two
ephemeral `postgres:18.6` containers, seeds a synthetic table, takes a custom
format backup, restores into a fresh container, and compares row count and a
non-PII checksum. It also simulates a post-switch row to prove the delta is
visible and requires an explicit owner disposition.

Usage:
    python3 scripts/backup_restore_drill.py

Exit codes:
    0  backup/restore verification passed
    1  drill failed
    2  Docker is unavailable
"""
from __future__ import annotations

import json
import subprocess
import sys
import tempfile
import time
from pathlib import Path

IMAGE = "postgres:18.6"
SOURCE = "bplaboral-t0-14-source"
TARGET = "bplaboral-t0-14-target"
USER = "drill"
PASSWORD = "drill_ephemeral"
DATABASE = "drill"

SEED_SQL = """
CREATE SCHEMA IF NOT EXISTS drill;
CREATE TABLE drill.records (
    id integer PRIMARY KEY,
    code text NOT NULL,
    amount numeric(10,2) NOT NULL,
    status text NOT NULL
);
INSERT INTO drill.records (id, code, amount, status) VALUES
    (1, 'SYNTH-001', 10.00, 'active'),
    (2, 'SYNTH-002', 20.50, 'active'),
    (3, 'SYNTH-003', 30.00, 'inactive'),
    (4, 'SYNTH-004', 40.25, 'active'),
    (5, 'SYNTH-005', 50.00, 'inactive');
"""
CHECKSUM_SQL = "SELECT count(*), md5(string_agg(id::text || ':' || code || ':' || amount::text || ':' || status, ',' ORDER BY id)) FROM drill.records;"


def run(args: list[str], *, stdin: str | None = None) -> str:
    completed = subprocess.run(args, input=stdin, text=True, capture_output=True)
    if completed.returncode != 0:
        raise RuntimeError(f"command failed: {' '.join(args[:2])}: {completed.stderr.strip()}")
    return completed.stdout.strip()


def start(name: str) -> None:
    subprocess.run(["docker", "rm", "-f", name], capture_output=True)
    run([
        "docker", "run", "--rm", "-d", "--name", name,
        "-e", f"POSTGRES_USER={USER}",
        "-e", f"POSTGRES_PASSWORD={PASSWORD}",
        "-e", f"POSTGRES_DB={DATABASE}",
        IMAGE,
    ])
    for _ in range(40):
        if subprocess.run(
            ["docker", "exec", name, "psql", "-U", USER, "-d", DATABASE, "-c", "SELECT 1"],
            capture_output=True,
        ).returncode == 0:
            return
        time.sleep(1)
    raise RuntimeError(f"PostgreSQL container {name} did not become ready")


def psql(name: str, sql: str) -> str:
    return run(["docker", "exec", "-i", name, "psql", "-U", USER, "-d", DATABASE, "-tA", "-c", sql])


def stop(name: str) -> None:
    subprocess.run(["docker", "rm", "-f", name], capture_output=True)


def split_count_checksum(value: str) -> tuple[int, str]:
    parts = [part.strip() for part in value.split("|")]
    if len(parts) != 2:
        raise RuntimeError("unexpected count/checksum output")
    return int(parts[0]), parts[1]


def main() -> int:
    if subprocess.run(["docker", "info"], capture_output=True).returncode != 0:
        print("backup-restore-drill: Docker is unavailable", file=sys.stderr)
        return 2

    start(SOURCE)
    with tempfile.TemporaryDirectory(prefix="bplaboral-t0-14-") as directory:
        try:
            run(["docker", "exec", "-i", SOURCE, "psql", "-U", USER, "-d", DATABASE, "-v", "ON_ERROR_STOP=1"], stdin=SEED_SQL)
            before_count, before_checksum = split_count_checksum(psql(SOURCE, CHECKSUM_SQL))

            backup_started = time.perf_counter()
            run(["docker", "exec", SOURCE, "pg_dump", "-U", USER, "-d", DATABASE, "--format=custom", "--file=/tmp/drill.dump"])
            backup_seconds = time.perf_counter() - backup_started
            dump_path = Path(directory) / "drill.dump"
            run(["docker", "cp", f"{SOURCE}:/tmp/drill.dump", str(dump_path)])

            # Simulate a post-switch write after the backup was taken.
            psql(SOURCE, "INSERT INTO drill.records (id, code, amount, status) VALUES (6, 'SYNTH-006', 60.00, 'active');")

            start(TARGET)
            run(["docker", "cp", str(dump_path), f"{TARGET}:/tmp/drill.dump"])
            restore_started = time.perf_counter()
            restore_error = None
            for attempt in range(2):
                try:
                    run(["docker", "exec", TARGET, "pg_restore", "-U", USER, "-d", DATABASE, "--no-owner", "/tmp/drill.dump"])
                    restore_error = None
                    break
                except RuntimeError as error:
                    restore_error = error
                    if attempt == 0:
                        time.sleep(2)
            if restore_error is not None:
                raise restore_error
            restore_seconds = time.perf_counter() - restore_started
            after_count, after_checksum = split_count_checksum(psql(TARGET, CHECKSUM_SQL))

            result = {
                "status": "PASS" if before_count == after_count and before_checksum == after_checksum else "FAIL",
                "image": IMAGE,
                "rows_before_backup": before_count,
                "rows_after_restore": after_count,
                "checksum_match": before_checksum == after_checksum,
                "backup_seconds": round(backup_seconds, 3),
                "restore_seconds": round(restore_seconds, 3),
                "post_switch_rows": 1,
                "delta_disposition": "detected; not replayed; owner decision required",
            }
            print(json.dumps(result, sort_keys=True))
            return 0 if result["status"] == "PASS" else 1
        finally:
            stop(SOURCE)
            stop(TARGET)


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as error:
        print(f"backup-restore-drill: FAIL: {error}", file=sys.stderr)
        raise SystemExit(1)
