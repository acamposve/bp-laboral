"""Minimal, dependency-free parser for the phpMyAdmin SQL dump of the legacy app.

Only what B0-24/B0-26 need: extract INSERT rows with column names, decode MySQL
literals (NULL, quoted strings with backslash escapes, integers, floats, hex).
Read-only: the dump is never modified.
"""
from __future__ import annotations

import re
from pathlib import Path
from typing import Any, Iterator

_INSERT = re.compile(r"INSERT INTO `(?P<table>[^`]+)`\s*\((?P<cols>[^)]*)\)\s*VALUES", re.S)
_ESCAPES = {"n": "\n", "r": "\r", "t": "\t", "0": "\0", "Z": "\x1a", "b": "\b", "\\": "\\", "'": "'", '"': '"'}
_NUMBER = re.compile(r"-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?")


def _decode(token: str) -> Any:
    t = token.strip()
    if t.upper() == "NULL":
        return None
    if t.lower().startswith("0x"):
        return bytes.fromhex(t[2:])
    if _NUMBER.fullmatch(t):
        return float(t) if ("." in t or "e" in t.lower()) else int(t)
    return t


def _parse_values(sql: str, pos: int) -> tuple[list[tuple[Any, ...]], int]:
    """Parse the tuple list that follows VALUES. Returns (rows, end_index)."""
    rows: list[tuple[Any, ...]] = []
    i, n = pos, len(sql)
    while i < n:
        ch = sql[i]
        if ch in " \t\r\n,":
            i += 1
            continue
        if ch == ";":
            return rows, i
        if ch != "(":
            raise ValueError(f"unexpected {ch!r} at {i} while parsing VALUES")
        i += 1
        row: list[Any] = []
        while True:
            while i < n and sql[i] in " \t\r\n":
                i += 1
            if i >= n:
                raise ValueError("unterminated row")
            if sql[i] == "'":
                i += 1
                buf: list[str] = []
                while i < n:
                    c = sql[i]
                    if c == "\\" and i + 1 < n:
                        buf.append(_ESCAPES.get(sql[i + 1], "\\" + sql[i + 1]))
                        i += 2
                        continue
                    if c == "'":
                        if i + 1 < n and sql[i + 1] == "'":
                            buf.append("'")
                            i += 2
                            continue
                        i += 1
                        break
                    buf.append(c)
                    i += 1
                row.append("".join(buf))
            else:
                start = i
                while i < n and sql[i] not in ",)":
                    i += 1
                row.append(_decode(sql[start:i]))
            while i < n and sql[i] in " \t\r\n":
                i += 1
            if i < n and sql[i] == ",":
                i += 1
                continue
            if i < n and sql[i] == ")":
                i += 1
                break
            raise ValueError(f"expected ',' or ')' at {i}")
        rows.append(tuple(row))
    return rows, i


def iter_insert_rows(sql: str, table: str) -> Iterator[dict[str, Any]]:
    """Yield dict rows for every INSERT INTO `table` statement."""
    for m in _INSERT.finditer(sql):
        if m.group("table") != table:
            continue
        cols = [c.strip().strip("`") for c in m.group("cols").split(",")]
        rows, _ = _parse_values(sql, m.end())
        for values in rows:
            if len(values) != len(cols):
                raise ValueError(f"{table}: {len(values)} values for {len(cols)} columns")
            yield dict(zip(cols, values))


def load_dump(path: str | Path) -> str:
    return Path(path).read_text(encoding="utf-8", errors="replace")


def load_table(sql: str, table: str) -> list[dict[str, Any]]:
    return list(iter_insert_rows(sql, table))
