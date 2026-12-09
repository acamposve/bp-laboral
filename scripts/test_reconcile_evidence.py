#!/usr/bin/env python3
"""Unit tests for legacy dump path resolution in reconcile_legacy_evidence.py.

Run with:
    python3 scripts/test_reconcile_evidence.py
"""
from __future__ import annotations

import os
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import reconcile_legacy_evidence as reconcile


class DumpResolutionTests(unittest.TestCase):
    def test_explicit_path_wins_over_environment_variable(self) -> None:
        explicit = Path("/explicit/dump.sql")
        with mock.patch.dict(os.environ, {reconcile.DUMP_ENV_VAR: "/env/dump.sql"}):
            self.assertEqual(explicit, reconcile.resolve_dump_path(explicit))

    def test_environment_variable_used_when_no_explicit_path(self) -> None:
        with mock.patch.dict(os.environ, {reconcile.DUMP_ENV_VAR: "/env/dump.sql"}):
            self.assertEqual(Path("/env/dump.sql"), reconcile.resolve_dump_path(None))

    def test_canonical_name_preferred_over_documented_alias(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            canonical = root / "canonical.sql"
            alias = root / "alias.sql"
            canonical.write_text("-- canonical", encoding="utf-8")
            alias.write_text("-- alias", encoding="utf-8")
            with mock.patch.object(reconcile, "DEFAULT_DUMP", canonical), mock.patch.object(
                reconcile, "LEGACY_DUMP_ALIASES", (alias,)
            ), mock.patch.dict(os.environ, {}, clear=True):
                self.assertEqual(canonical, reconcile.resolve_dump_path(None))

    def test_documented_alias_used_when_canonical_is_missing(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            canonical = root / "canonical.sql"
            alias = root / "alias.sql"
            alias.write_text("-- alias", encoding="utf-8")
            with mock.patch.object(reconcile, "DEFAULT_DUMP", canonical), mock.patch.object(
                reconcile, "LEGACY_DUMP_ALIASES", (alias,)
            ), mock.patch.dict(os.environ, {}, clear=True):
                self.assertEqual(alias, reconcile.resolve_dump_path(None))

    def test_missing_dumps_fall_back_to_canonical_name(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            canonical = root / "canonical.sql"
            alias = root / "alias.sql"
            with mock.patch.object(reconcile, "DEFAULT_DUMP", canonical), mock.patch.object(
                reconcile, "LEGACY_DUMP_ALIASES", (alias,)
            ), mock.patch.dict(os.environ, {}, clear=True):
                self.assertEqual(canonical, reconcile.resolve_dump_path(None))

    def test_documented_alias_keeps_canonical_evidence_label(self) -> None:
        canonical = Path("Legacy/canonical.sql")
        alias = Path("Legacy/alias.sql")
        with mock.patch.object(reconcile, "DEFAULT_DUMP", canonical), mock.patch.object(
            reconcile, "LEGACY_DUMP_ALIASES", (alias,)
        ):
            self.assertEqual(canonical, reconcile.canonical_evidence_label(alias))

    def test_explicit_non_alias_path_keeps_its_label(self) -> None:
        explicit = Path("/elsewhere/dump.sql")
        with mock.patch.object(reconcile, "DEFAULT_DUMP", Path("Legacy/canonical.sql")), mock.patch.object(
            reconcile, "LEGACY_DUMP_ALIASES", (Path("Legacy/alias.sql"),)
        ):
            self.assertEqual(explicit, reconcile.canonical_evidence_label(explicit))


if __name__ == "__main__":
    unittest.main(verbosity=2)
