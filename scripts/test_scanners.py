#!/usr/bin/env python3
"""Unit tests for the T0-09 secret/PII scanners.

Run with:
    python3 scripts/test_scanners.py
"""
from __future__ import annotations

import unittest

import scan_pii
import scan_secrets


class SecretScannerTests(unittest.TestCase):
    def test_detects_connection_password(self) -> None:
        text = "pass" + "word=" + "real" + "-value-123"
        findings = scan_secrets.scan_text("sample.txt", text)
        self.assertEqual(1, len(findings))
        self.assertEqual("connection-password", findings[0][0])

    def test_ignores_synthetic_marker(self) -> None:
        text = "pass" + "word: " + "SYNTHETIC"
        self.assertEqual([], scan_secrets.scan_text("sample.txt", text))

    def test_detects_private_key_header(self) -> None:
        text = "-----BEGIN " + "PRIVATE KEY-----"
        self.assertEqual("private-key", scan_secrets.scan_text("sample.txt", text)[0][0])


class PiiScannerTests(unittest.TestCase):
    def test_detects_non_reserved_email(self) -> None:
        text = "owner@" + "company.example.org"
        findings = scan_pii.scan_text("sample.json", text)
        self.assertEqual("email", findings[0][0])

    def test_accepts_reserved_domain(self) -> None:
        text = "owner@" + "example.invalid"
        self.assertEqual([], scan_pii.scan_text("sample.json", text))

    def test_detects_labeled_document_and_salary(self) -> None:
        text = 'documento: "12345678"\nsalary: "45000"'
        rules = {finding[0] for finding in scan_pii.scan_text("sample.json", text)}
        self.assertEqual({"document", "salary"}, rules)


if __name__ == "__main__":
    unittest.main(verbosity=2)
