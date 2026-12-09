#!/usr/bin/env python3
"""Reconcile legacy table evidence without assigning dispositions.

T0-03 preparation helper. It parses the legacy SQL dump and emits:

* docs/migration/table_reconciliation.template.csv
* docs/migration/table_reconciliation.template.md

Every table is written with disposition ``UNRESOLVED``. The script never
writes a keep/owner-confirmation/dead-archive decision and never prints or
stores row values. Output contains only schema names, counts, and boolean
structural signals.

Usage:
    python3 scripts/reconcile_legacy_evidence.py
    python3 scripts/reconcile_legacy_evidence.py --check
    python3 scripts/reconcile_legacy_evidence.py \
        --dump 'Legacy/BPlaboral_database_dump.sql' \
        --out-dir docs/migration

Dump resolution order: an explicit ``--dump`` path wins, then the
``BPLABORAL_LEGACY_DUMP`` environment variable, then the canonical evidence
name, then the documented phpMyAdmin export alias that some workstations still
have on disk. Only those names are accepted by default; any other file must be
selected explicitly. The generated template always records the canonical
evidence name and the content SHA-256, so the checked-in template stays stable
whichever alias supplied the bytes.

``--check`` regenerates in memory and exits 1 if either checked-in template
differs. It does not write files.

The parser is intentionally dependency-free (Python standard library only)
and respects quoted strings/escaped quotes so row counts remain stable. It
does not load the dump into a database and it does not validate business
rules.
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import io
import os
import re
import sys
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

SCRIPT_VERSION = "1.1.0"
DEFAULT_DUMP = Path("Legacy/BPlaboral_database_dump.sql")
# The dump was exported by phpMyAdmin with this name and some workstations still
# hold it under the export name. Contents are identical (same SHA-256).
LEGACY_DUMP_ALIASES = (Path("Legacy/u790948797_sidecoms (2).sql"),)
DUMP_ENV_VAR = "BPLABORAL_LEGACY_DUMP"
DEFAULT_OUT_DIR = Path("docs/migration")
DEFAULT_PHP_ROOT = Path("Legacy/app")

CSV_NAME = "table_reconciliation.template.csv"
MD_NAME = "table_reconciliation.template.md"

# Only unambiguous column -> target table/column references are counted.
# Ambiguous or string-keyed references are listed for manual review instead.
REFERENCE_MAP: Dict[str, Tuple[str, str]] = {
    "id_empresa": ("empresas", "id"),
    "id_usuario": ("usuarios", "id"),
    "id_parent": ("usuarios", "id"),
    "id_cargo": ("cargos", "id"),
    "idcargo": ("cargos", "id"),
    "id_departamento": ("departamentos", "id"),
    "iddepartamento": ("departamentos", "id"),
    "id_periodo": ("periodos", "id"),
    "id_beneficio": ("beneficios", "id"),
    "idbeneficio": ("beneficios", "id"),
    "id_beneficios": ("beneficios", "id"),
    "id_nivel_organizativo": ("nivel_organizativo", "id"),
    "idnivel": ("nivel_organizativo", "id"),
    "id_competencia": ("competencias", "id"),
    "id_evaluacion_desempeno": ("evaluacion_desempeno", "id"),
    "id_objetivo": ("objetivo", "id"),
    "id_matriz_nomina": ("matriz_nomina", "id"),
    "idcodigomatriz": ("matriz_beneficios_empresa", "id"),
    "id_matriz_resultado": ("matriz_resultados", "id_matriz_resultado"),
    "id_relaciones_externas": ("relaciones_externas", "id"),
    "id_pais": ("paises", "id"),
    "id_tipoempresa": ("tipo_empresa", "id"),
    "id_frecuenciasalarial": ("tipo_frecuencia_salarial", "id"),
    "id_realizado_por": ("usuarios", "id"),
    "idrealizado_por": ("usuarios", "id"),
    "id_menu": ("menu", "id_menu"),
    "id_sub_menu": ("menu_sub", "id_sub_menu"),
    "id_sub_menu_level_2": ("menu_sub_level_2", "id_sub_menu_level_2"),
    "id_sub_menu_level_3": ("menu_sub_level_3", "id_sub_menu_level_3"),
}

PLAN_NO_ACTIVE_PHP_REFERENCE_TABLES = {
    "archivos_subidos", "auditoria", "beneficios_calculos", "beneficios_niveles",
    "cargos_10082023", "departamentos_descripcion", "descripcioncargosadmon",
    "descripcioncargostaller", "leyes", "matriz_beneficios_empresa",
    "matriz_beneficios_empresa_calculos", "matriz_beneficios_empresa_detalle",
    "matriz_inicial_beneficios", "matriz_inicial_beneficios_calculos",
    "matriz_inicial_beneficios_niveles", "matriz_inicial_glosario",
    "matriz_inicial_links_interes", "matriz_nomina_respaldo_fran", "matrizcalculo",
    "matrizcalculodetalle", "matrizdatos", "matrizresultados", "matrizresultadosdetalle",
    "menu25072023", "menu_sub25072023", "menu_sub_level_2_25072023",
    "menu_sub_level_3_25072023", "periodo", "relaciones_externas_descripcion",
    "revision", "roles", "temp_importar_matrizdatos", "usuarios_marketing",
}

UNRESOLVED = "UNRESOLVED"
ALLOWED_DISPOSITIONS = (
    UNRESOLVED,
    "keep",
    "owner-confirmation",
    "dead/archive",
    "new-only",
)

CSV_COLUMNS = [
    "table_name",
    "context_hint",
    "row_count",
    "column_count",
    "primary_key",
    "has_id_empresa",
    "has_codempresa",
    "has_categoria",
    "has_ca",
    "php_reference_count",
    "php_reference_evidence",
    "no_php_name_occurrence",
    "plan_33_no_active_php_reference",
    "menu_evidence",
    "candidate_reference_checks",
    "unmapped_reference_columns",
    "disposition",
    "owner_decision",
    "owner_date",
    "archive_location",
    "retention_owner",
    "recoverability",
    "notes",
]


@dataclass
class TableEvidence:
    name: str
    columns: List[str]
    rows: List[Dict[str, Optional[str]]] = field(default_factory=list)

    @property
    def row_count(self) -> int:
        return len(self.rows)

    @property
    def column_count(self) -> int:
        return len(self.columns)

    @property
    def has_id_empresa(self) -> bool:
        return "id_empresa" in self.columns

    @property
    def has_codempresa(self) -> bool:
        return "codempresa" in self.columns

    @property
    def has_categoria(self) -> bool:
        return "categoria" in self.columns

    @property
    def has_ca(self) -> bool:
        return "ca" in self.columns

    def id_like_columns(self) -> List[str]:
        """Conservative ID-like detection.

        Avoids false positives such as ``idiomas`` and ``identificador``.
        ``id``/``id_permiso`` are primary-key-like and are skipped by the
        reference checker, not reported as unmapped references.
        """
        pattern = re.compile(
            r"^(?:id(?:_|$)|"
            r"id(?:cargo|departamento|empleado|grado|escala|nivel|beneficio|beneficios|codigomatriz|tipodivisa|realizado_por|trabajador)$|"
            r".*_id$)",
            re.I,
        )
        return [column for column in self.columns if pattern.match(column)]


def _read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8", errors="replace")


def _find_statement_end(sql: str, start: int) -> int:
    """Return index of the terminating top-level semicolon."""
    depth = 0
    in_quote = False
    escaped = False
    i = start
    while i < len(sql):
        ch = sql[i]
        if in_quote:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == "'":
                if i + 1 < len(sql) and sql[i + 1] == "'":
                    i += 1
                else:
                    in_quote = False
        else:
            if ch == "'":
                in_quote = True
            elif ch == "(":
                depth += 1
            elif ch == ")":
                depth -= 1
            elif ch == ";" and depth == 0:
                return i
        i += 1
    return len(sql)


def _split_top_level(text: str, delimiter: str = ",") -> List[str]:
    parts: List[str] = []
    start = 0
    depth = 0
    in_quote = False
    escaped = False
    i = 0
    while i < len(text):
        ch = text[i]
        if in_quote:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == "'":
                if i + 1 < len(text) and text[i + 1] == "'":
                    i += 1
                else:
                    in_quote = False
        else:
            if ch == "'":
                in_quote = True
            elif ch == "(":
                depth += 1
            elif ch == ")":
                depth -= 1
            elif ch == delimiter and depth == 0:
                parts.append(text[start:i])
                start = i + 1
        i += 1
    parts.append(text[start:])
    return parts


def _unquote(value: str) -> Optional[str]:
    value = value.strip()
    if value.upper() == "NULL":
        return None
    if len(value) >= 2 and value[0] == "'" and value[-1] == "'":
        body = value[1:-1]
        out: List[str] = []
        i = 0
        while i < len(body):
            ch = body[i]
            if ch == "\\" and i + 1 < len(body):
                nxt = body[i + 1]
                mapping = {
                    "0": "\0",
                    "b": "\b",
                    "n": "\n",
                    "r": "\r",
                    "t": "\t",
                    "Z": "\x1a",
                    "'": "'",
                    '"': '"',
                    "\\": "\\",
                    "%": "%",
                    "_": "_",
                }
                out.append(mapping.get(nxt, nxt))
                i += 2
            elif ch == "'" and i + 1 < len(body) and body[i + 1] == "'":
                out.append("'")
                i += 2
            else:
                out.append(ch)
                i += 1
        return "".join(out)
    return value


def parse_table_columns(sql: str) -> Dict[str, List[str]]:
    tables: Dict[str, List[str]] = {}
    pattern = re.compile(r"CREATE TABLE `([^`]+)` \((.*?)\n\) ENGINE", re.S)
    for match in pattern.finditer(sql):
        name = match.group(1)
        body = match.group(2)
        columns: List[str] = []
        for line in body.splitlines():
            column = re.match(r"\s+`([^`]+)`\s+", line)
            if column:
                columns.append(column.group(1))
        tables[name] = columns
    return tables


def parse_insert_rows(
    sql: str,
    table_columns: Dict[str, List[str]],
) -> Dict[str, List[Dict[str, Optional[str]]]]:
    rows_by_table: Dict[str, List[Dict[str, Optional[str]]]] = {
        name: [] for name in table_columns
    }
    insert_pattern = re.compile(
        r"INSERT INTO `([^`]+)`\s*(?:\(([^)]*)\))?\s*VALUES\s*", re.I
    )
    for match in insert_pattern.finditer(sql):
        table = match.group(1)
        declared_columns = match.group(2)
        columns = (
            [c.strip().strip("`") for c in declared_columns.split(",")]
            if declared_columns
            else list(table_columns.get(table, []))
        )
        start = match.end()
        end = _find_statement_end(sql, start)
        body = sql[start:end]
        tuple_texts: List[str] = []
        depth = 0
        in_quote = False
        escaped = False
        tuple_start: Optional[int] = None
        i = 0
        while i < len(body):
            ch = body[i]
            if in_quote:
                if escaped:
                    escaped = False
                elif ch == "\\":
                    escaped = True
                elif ch == "'":
                    if i + 1 < len(body) and body[i + 1] == "'":
                        i += 1
                    else:
                        in_quote = False
            else:
                if ch == "'":
                    in_quote = True
                elif ch == "(":
                    depth += 1
                    if depth == 1:
                        tuple_start = i + 1
                elif ch == ")":
                    depth -= 1
                    if depth == 0 and tuple_start is not None:
                        tuple_texts.append(body[tuple_start:i])
                        tuple_start = None
            i += 1

        for tuple_text in tuple_texts:
            fields = [_unquote(part) for part in _split_top_level(tuple_text)]
            if len(fields) != len(columns):
                # Keep the count stable; do not print row content.
                continue
            rows_by_table.setdefault(table, []).append(dict(zip(columns, fields)))
    return rows_by_table


def _values_for(rows: Sequence[Dict[str, Optional[str]]], column: str) -> List[str]:
    values: List[str] = []
    for row in rows:
        raw = row.get(column)
        if raw is None:
            continue
        value = str(raw).strip()
        if value == "":
            continue
        values.append(value)
    return values


def _reference_checks(
    tables: Dict[str, TableEvidence],
) -> Tuple[Dict[str, List[str]], Dict[str, List[str]]]:
    """Return per-table candidate reference checks and unmapped columns.

    Only unambiguous numeric references are counted. ``0`` and empty strings
    are reported separately because tenant ``0`` and "no reference" are known
    exceptional values, not automatic orphans. No row values are emitted.
    """
    checks_by_table: Dict[str, List[str]] = {name: [] for name in tables}
    unmapped_by_table: Dict[str, List[str]] = {name: [] for name in tables}
    skip = {"id", "id_permiso"}
    for table_name in sorted(tables):
        table = tables[table_name]
        for column in table.id_like_columns():
            lower = column.lower()
            if lower in skip:
                continue
            target = REFERENCE_MAP.get(lower)
            if not target:
                unmapped_by_table[table_name].append(column)
                continue
            target_table, target_column = target
            target_evidence = tables.get(target_table)
            if target_evidence is None or target_column not in target_evidence.columns:
                unmapped_by_table[table_name].append(column)
                continue
            target_values = set(_values_for(target_evidence.rows, target_column))
            source_values = _values_for(table.rows, column)
            zero_or_empty = sum(1 for value in source_values if value == "0")
            unmatched = sum(
                1
                for value in source_values
                if value != "0" and value not in target_values
            )
            checks_by_table[table_name].append(
                f"{table_name}.{column}->{target_table}.{target_column}: "
                f"unmatched_nonzero={unmatched}, zero={zero_or_empty}"
            )
    return checks_by_table, unmapped_by_table

def _php_reference_counts(php_root: Path, table_names: Iterable[str]) -> Dict[str, int]:
    counts = {name: 0 for name in table_names}
    if not php_root.is_dir():
        return counts
    text_parts: List[str] = []
    for path in sorted(php_root.rglob("*.php")):
        if ".git" in path.parts:
            continue
        text_parts.append(_read_text(path))
    source = "\n".join(text_parts)
    for name in table_names:
        pattern = re.compile(
            r"(?<![A-Za-z0-9_])(?:" + re.escape(name) + r")(?![A-Za-z0-9_])",
            re.I,
        )
        counts[name] = len(pattern.findall(source))
    return counts


def _context_hint(table_name: str) -> str:
    """A deterministic name-family hint, never a disposition."""
    name = table_name.lower()
    if name.startswith("menu") or name.startswith("menu_sub"):
        return "menu/navigation evidence"
    if name.startswith(("empresa", "pais", "tipo_", "frecuencia", "moneda", "sector")):
        return "company/reference catalog"
    if name.startswith(("usuario", "permiso", "rol", "token", "auditoria", "revision")):
        return "auth/security/audit evidence"
    if name.startswith(("cargo", "departamento", "escala", "valoracion", "descripcion")):
        return "job architecture evidence"
    if name.startswith(("matriz_nomina", "periodo", "nomina")):
        return "payroll evidence"
    if name.startswith(("beneficio", "nivel_organizativo")):
        return "benefits evidence"
    if name.startswith(("competencia", "evaluacion", "matriz_desempeno", "objetivo", "tarea")):
        return "performance evidence"
    if name.startswith(("documento", "leyes", "archivo", "upload")):
        return "documents/files evidence"
    if name.startswith(("matriz_resultado", "matriz_jerarquizacion", "indicador", "percentil")):
        return "compensation analysis evidence"
    return "unclassified name family"


def _menu_evidence(table: TableEvidence) -> str:
    name = table.name.lower()
    columns = {column.lower() for column in table.columns}
    if name.startswith("menu") or "id_menu" in columns or "id_sub_menu" in columns:
        return "menu_table_or_reference"
    return "none"


def _notes(table: TableEvidence) -> str:
    notes: List[str] = []
    if not table.columns:
        notes.append("no parsed columns")
    if table.has_codempresa:
        notes.append("hash-like tenant key; manual mapping")
    if table.has_id_empresa:
        notes.append("numeric tenant key; 0 is exceptional")
    if table.has_categoria:
        notes.append("category column present")
    if table.has_ca:
        notes.append("literal ca column present")
    notes.append("dump declares no PK/FK metadata")
    return "; ".join(notes)


def build_rows(
    dump_path: Path,
    php_root: Path,
) -> Tuple[List[Dict[str, str]], str, int]:
    sql = _read_text(dump_path)
    digest = hashlib.sha256(sql.encode("utf-8")).hexdigest()
    columns = parse_table_columns(sql)
    if not columns:
        raise SystemExit(f"ERROR: no CREATE TABLE statements found in {dump_path}")
    inserted = parse_insert_rows(sql, columns)
    tables = {
        name: TableEvidence(name=name, columns=cols, rows=inserted.get(name, []))
        for name, cols in columns.items()
    }
    php_counts = _php_reference_counts(php_root, tables.keys())
    total_rows = sum(table.row_count for table in tables.values())
    checks_by_table, unmapped_by_table = _reference_checks(tables)

    records: List[Dict[str, str]] = []
    for name in sorted(tables):
        table = tables[name]
        records.append(
            {
                "table_name": name,
                "context_hint": _context_hint(name),
                "row_count": str(table.row_count),
                "column_count": str(table.column_count),
                "primary_key": "NONE_DECLARED",
                "has_id_empresa": "yes" if table.has_id_empresa else "no",
                "has_codempresa": "yes" if table.has_codempresa else "no",
                "has_categoria": "yes" if table.has_categoria else "no",
                "has_ca": "yes" if table.has_ca else "no",
                "php_reference_count": str(php_counts.get(name, 0)),
                "php_reference_evidence": "name_occurrences_gt_0" if php_counts.get(name, 0) > 0 else "no_name_occurrence",
                "no_php_name_occurrence": "yes" if php_counts.get(name, 0) == 0 else "no",
                "plan_33_no_active_php_reference": "yes" if name in PLAN_NO_ACTIVE_PHP_REFERENCE_TABLES else "no",
                "menu_evidence": _menu_evidence(table),
                "candidate_reference_checks": (
                    "; ".join(checks_by_table[name])
                    if checks_by_table[name]
                    else "none"
                ),
                "unmapped_reference_columns": ", ".join(unmapped_by_table[name]),
                "disposition": UNRESOLVED,
                "owner_decision": "",
                "owner_date": "",
                "archive_location": "",
                "retention_owner": "",
                "recoverability": "",
                "notes": _notes(table),
            }
        )
    return records, digest, total_rows


def render_csv(records: Sequence[Dict[str, str]]) -> str:
    buffer = io.StringIO()
    writer = csv.DictWriter(buffer, fieldnames=CSV_COLUMNS, lineterminator="\n")
    writer.writeheader()
    for record in records:
        writer.writerow(record)
    return buffer.getvalue()


def render_markdown(
    records: Sequence[Dict[str, str]],
    dump_path: Path,
    digest: str,
    total_rows: int,
) -> str:
    unresolved = sum(1 for record in records if record["disposition"] == UNRESOLVED)
    lines: List[str] = []
    lines.append("# Table Evidence Reconciliation Template")
    lines.append("")
    lines.append("| Field | Value |")
    lines.append("|---|---|")
    lines.append("| Status | **Template only - all tables UNRESOLVED** |")
    lines.append("| Generator | `scripts/reconcile_legacy_evidence.py` |")
    lines.append(f"| Dump | `{dump_path.as_posix()}` |")
    lines.append(f"| Dump SHA-256 | `{digest}` |")
    lines.append(f"| Tables | {len(records)} |")
    lines.append(f"| Parsed rows | {total_rows} |")
    lines.append(f"| Unresolved tables | {unresolved} / {len(records)} |")
    lines.append("| Signed dispositions | 0 |")
    lines.append("")
    lines.append("> **No disposition is assigned by this template.** Every table starts as")
    lines.append("> `UNRESOLVED`. The constitution’s aggregate 36 keep / 11 owner-confirmation /")
    lines.append("> 27 dead-or-archive counts must be reconciled by the owner and signed here.")
    lines.append("> Do not drop, merge, or omit any table from this template. The dump is dated")
    lines.append("> 2024-04-26 and remains provisional pending a fresh production dump (D-01).")
    lines.append("")
    lines.append("> **Zero PII/secrets.** This file contains schema names, counts, and structural")
    lines.append("> signals only. No row values, names, documents, salaries, credentials, or")
    lines.append("> connection strings are printed or stored.")
    lines.append("")
    lines.append("> **Candidate checks are not dispositions.** The reference counts are name-based")
    lines.append("> screening aids; they do not prove referential integrity, and `0` is treated as")
    lines.append("> an exceptional 'unassigned/no reference' value, not an automatic orphan.")
    lines.append("")
    lines.append("## How to use")
    lines.append("")
    lines.append("1. Review each table and its structural signals.")
    lines.append("2. `context_hint`, `php_reference_evidence`, `no_php_name_occurrence`,")
    lines.append("   `plan_33_no_active_php_reference`, and `menu_evidence` are observed/name-derived")
    lines.append("   evidence only; they are not dispositions. The plan-33 marker is copied from")
    lines.append("   the plan's evidence list, not an active-writer verification.")
    lines.append("3. Copy the template to an owner-controlled working record before signing")
    lines.append("   (for example `table_reconciliation.signed.csv`). Keep the generated")
    lines.append("   template all `UNRESOLVED`.")
    lines.append("4. In the working record, set `disposition` to exactly one of `keep`,")
    lines.append("   `owner-confirmation`, `dead/archive`, `new-only` (or leave `UNRESOLVED`).")
    lines.append("5. Record owner name/date, archive location, retention owner, and recoverability")
    lines.append("   for dead/archive decisions.")
    lines.append("6. Reconcile the totals to 36/11/27 or record a superseding owner decision.")
    lines.append("7. Do not edit `row_count` by hand; regenerate with the script after a fresh dump.")
    lines.append("")
    lines.append("Regenerate:")
    lines.append("")
    lines.append("```bash")
    lines.append("python3 scripts/reconcile_legacy_evidence.py")
    lines.append("python3 scripts/reconcile_legacy_evidence.py --check")
    lines.append("```")
    lines.append("")
    lines.append("## Table template")
    lines.append("")
    lines.append(
        "| Table | Context hint | Rows | Cols | id_empresa | codempresa | categoria | ca | PHP refs | PHP evidence | No PHP name occurrence | Plan 33 no-active | Menu evidence | Candidate reference checks | Unmapped ref columns | Disposition | Owner | Date | Archive | Retention owner | Recoverability |"
    )
    lines.append(
        "|---|---|---:|---:|---|---|---|---|---:|---|---|---|---|---|---|---|---|---|---|---|---|"
    )
    for record in records:
        lines.append(
            "| `{table}` | {context} | {rows} | {cols} | {ie} | {ce} | {cat} | {ca} | {php} | {phpev} | {nophp} | {plan33} | {menu} | {refs} | {unmapped} | **{disp}** |  |  |  |  |  |".format(
                table=record["table_name"],
                context=record["context_hint"],
                rows=record["row_count"],
                cols=record["column_count"],
                ie=record["has_id_empresa"],
                ce=record["has_codempresa"],
                cat=record["has_categoria"],
                ca=record["has_ca"],
                php=record["php_reference_count"],
                phpev=record["php_reference_evidence"],
                nophp=record["no_php_name_occurrence"],
                plan33=record["plan_33_no_active_php_reference"],
                menu=record["menu_evidence"],
                refs=record["candidate_reference_checks"],
                unmapped=record["unmapped_reference_columns"],
                disp=record["disposition"],
            )
        )
    lines.append("")
    lines.append("## Sign-off rule")
    lines.append("")
    lines.append("- `keep`: retain the table and its data in the target design.")
    lines.append("- `owner-confirmation`: retained only after explicit owner confirmation.")
    lines.append("- `dead/archive`: no target table; recoverable archive and retention owner recorded.")
    lines.append("- `new-only`: no legacy table is migrated; a new model supersedes it (owner-approved).")
    lines.append("- `UNRESOLVED`: blocks D-01; no drop/merge/omission is permitted.")
    lines.append("")
    return "\n".join(lines)


def write_outputs(
    records: Sequence[Dict[str, str]],
    dump_path: Path,
    digest: str,
    total_rows: int,
    out_dir: Path,
) -> None:
    out_dir.mkdir(parents=True, exist_ok=True)
    (out_dir / CSV_NAME).write_text(render_csv(records), encoding="utf-8")
    (out_dir / MD_NAME).write_text(
        render_markdown(records, dump_path, digest, total_rows), encoding="utf-8"
    )


def check_outputs(
    records: Sequence[Dict[str, str]],
    dump_path: Path,
    digest: str,
    total_rows: int,
    out_dir: Path,
) -> bool:
    expected = {
        CSV_NAME: render_csv(records),
        MD_NAME: render_markdown(records, dump_path, digest, total_rows),
    }
    ok = True
    for name, content in expected.items():
        path = out_dir / name
        if not path.exists():
            print(f"DRIFT: missing {path}", file=sys.stderr)
            ok = False
        elif path.read_text(encoding="utf-8") != content:
            print(f"DRIFT: {path} differs from generated template", file=sys.stderr)
            ok = False
    return ok


def resolve_dump_path(explicit: Optional[Path]) -> Path:
    """Resolve the dump path: explicit wins, then env var, then known names."""
    if explicit is not None:
        return explicit
    from_env = os.environ.get(DUMP_ENV_VAR)
    if from_env:
        return Path(from_env)
    for candidate in (DEFAULT_DUMP, *LEGACY_DUMP_ALIASES):
        if candidate.is_file():
            return candidate
    return DEFAULT_DUMP


def canonical_evidence_label(path: Path) -> Path:
    """Record the canonical evidence name for documented aliases.

    The SHA-256 identifies the content; the label must not change just because a
    workstation still holds the dump under its phpMyAdmin export name.
    """
    if path == DEFAULT_DUMP or path in LEGACY_DUMP_ALIASES:
        return DEFAULT_DUMP
    return path


def main(argv: Optional[Sequence[str]] = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--dump",
        type=Path,
        default=None,
        help=(
            "MySQL dump path. Defaults to BPLABORAL_LEGACY_DUMP when set, then "
            "Legacy/BPlaboral_database_dump.sql, then the documented export alias."
        ),
    )
    parser.add_argument("--out-dir", type=Path, default=DEFAULT_OUT_DIR)
    parser.add_argument("--php-root", type=Path, default=DEFAULT_PHP_ROOT)
    parser.add_argument(
        "--check",
        action="store_true",
        help="verify checked-in templates match generation; do not write",
    )
    args = parser.parse_args(argv)

    dump_path = resolve_dump_path(args.dump)
    if not dump_path.is_file():
        tried = ", ".join(str(path) for path in (DEFAULT_DUMP, *LEGACY_DUMP_ALIASES))
        print(
            f"ERROR: dump not found: {dump_path} "
            f"(tried {tried}; set {DUMP_ENV_VAR} or pass --dump)",
            file=sys.stderr,
        )
        return 2
    records, digest, total_rows = build_rows(dump_path, args.php_root)
    if len(records) != 74:
        print(
            f"WARNING: expected 74 parseable tables, found {len(records)}",
            file=sys.stderr,
        )
    if any(record["disposition"] != UNRESOLVED for record in records):
        print("ERROR: generator attempted a non-UNRESOLVED disposition", file=sys.stderr)
        return 2

    evidence_label = canonical_evidence_label(dump_path)
    if args.check:
        ok = check_outputs(records, evidence_label, digest, total_rows, args.out_dir)
        if ok:
            print(
                f"OK: templates match generation ({len(records)} tables, "
                f"{total_rows} rows, all UNRESOLVED; dump resolved from {dump_path})"
            )
        return 0 if ok else 1

    write_outputs(records, evidence_label, digest, total_rows, args.out_dir)
    print(
        f"Wrote {args.out_dir / CSV_NAME} and {args.out_dir / MD_NAME} "
        f"({len(records)} tables, {total_rows} rows, all UNRESOLVED; "
        f"dump resolved from {dump_path})"
    )
    print(f"Dump SHA-256: {digest}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
