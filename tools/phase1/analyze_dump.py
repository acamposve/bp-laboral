#!/usr/bin/env python3
"""B1-01..B1-04 provisional analysis of the 2024 MariaDB dump.

Reads only `Legacy/u790948797_sidecoms (2).sql` and `docs/db/table-map.md`.
Writes small machine-readable summaries under `artifacts/phase1/` (git-ignored).
No production credentials, live database, or dumps are required.
"""
from __future__ import annotations

import hashlib
import json
import re
import sys
from collections import Counter, defaultdict
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP = ROOT / "Legacy" / "u790948797_sidecoms (2).sql"
TABLE_MAP = ROOT / "docs" / "db" / "table-map.md"
OUT = ROOT / "artifacts" / "phase1"

sys.path.insert(0, str(ROOT / "tools" / "phase0" / "fixtures"))
import dump_parser as dp  # noqa: E402

TEXT_TYPES = {"char", "varchar", "text", "tinytext", "mediumtext", "longtext", "enum", "set"}
MARKER_RE = re.compile(r"(Ã|Â|â€|ï¿½|\ufffd|\?\?)")
CREATE_RE = re.compile(r"CREATE TABLE `([^`]+)` \((.*?)\n\) ENGINE=([^\n;]+);", re.S)


def parse_table_map() -> dict[str, list[str]]:
    text = TABLE_MAP.read_text()
    def section(start: str, end: str) -> list[str]:
        body = text.split(start, 1)[1].split(end, 1)[0]
        return re.findall(r"\| `([^`]+)` \|", body)
    return {
        "keep": section("## Keep — 36 tables", "## Needs owner confirmation"),
        "needs_owner": section("## Needs owner confirmation — 11 tables", "## Dead / archive"),
        "dead": section("## Dead / archive — 27 tables", "## Open questions"),
    }


def parse_schema(sql: str) -> dict[str, dict]:
    tables = {}
    for match in CREATE_RE.finditer(sql):
        table, body, trailer = match.groups()
        columns = []
        for line in body.splitlines():
            col = re.match(r"\s*`([^`]+)`\s+([a-zA-Z]+)(?:\(([^)]*)\))?(.*)$", line)
            if not col:
                continue
            name, base, args, rest = col.groups()
            base = base.lower()
            default = re.search(r"\bDEFAULT\s+('(?:[^']|'')*'|[^\s]+)", rest, re.I)
            charset = re.search(r"CHARACTER SET\s+(\w+)", rest, re.I)
            collate = re.search(r"COLLATE\s+(\w+)", rest, re.I)
            columns.append({
                "name": name,
                "mysql_type": base,
                "args": args,
                "nullable": "NOT NULL" not in rest,
                "default": default.group(1) if default else None,
                "auto_increment": "auto_increment" in rest.lower(),
                "on_update": "on update" in rest.lower(),
                "charset": charset.group(1) if charset else None,
                "collation": collate.group(1) if collate else None,
            })
        pk = re.search(r"PRIMARY KEY \(([^)]+)\)", body)
        engine = re.match(r"(\w+)", trailer)
        charset = re.search(r"DEFAULT CHARSET=(\w+)", trailer)
        collate = re.search(r"COLLATE=(\w+)", trailer)
        tables[table] = {
            "table": table,
            "columns": columns,
            "primary_key": [c.strip().strip("`") for c in pk.group(1).split(",")] if pk else [],
            "engine": engine.group(1) if engine else None,
            "charset": charset.group(1) if charset else None,
            "collation": collate.group(1) if collate else None,
        }
    # phpMyAdmin emits indexes and AUTO_INCREMENT as ALTER TABLE statements.
    for match in re.finditer(r"ALTER TABLE `([^`]+)`\s+ADD PRIMARY KEY \(([^)]+)\)", sql):
        table, columns = match.groups()
        if table in tables:
            tables[table]["primary_key"] = [c.strip().strip("`") for c in columns.split(",")]

    for match in re.finditer(r"ALTER TABLE `([^`]+)`\s+MODIFY `([^`]+)`[^;]*?AUTO_INCREMENT", sql):
        table, column = match.groups()
        if table in tables:
            for col in tables[table]["columns"]:
                if col["name"] == column:
                    col["auto_increment"] = True

    return tables


def proposed_pg_type(column: dict) -> str:
    base, args = column["mysql_type"], column["args"]
    if base in {"tinyint", "smallint", "mediumint", "int", "integer"}:
        return "integer" if base in {"int", "integer", "mediumint"} else "smallint"
    if base == "bigint":
        return "bigint"
    if base in {"decimal", "numeric"}:
        return f"numeric({args})" if args else "numeric"
    if base == "float":
        return "numeric(p,s) when declared; real when unscaled"
    if base == "double":
        return "double precision"
    if base == "varchar":
        return "varchar(n) — preserve source length"
    if base == "char":
        return "char(n) — char(1) flags reviewed by B1-30"
    if base in {"text", "tinytext", "mediumtext", "longtext"}:
        return "text"
    if base in {"blob", "tinyblob", "mediumblob", "longblob"}:
        return "bytea"
    if base == "date":
        return "date"
    if base == "datetime":
        return "timestamp(0) without time zone"
    if base == "timestamp":
        return "timestamptz"
    if base == "time":
        return "time"
    if base == "year":
        return "smallint"
    if base == "enum":
        return "text + CHECK/lookup"
    if base == "set":
        return "text + CHECK/lookup"
    if base == "json":
        return "jsonb"
    return "text"


def type_analysis(schema: dict[str, dict], map_: dict[str, list[str]]) -> dict:
    counts = Counter()
    examples = defaultdict(list)
    enums = defaultdict(list)
    blobs = []
    chars = []
    auto = []
    on_update = []
    no_pk = []
    engines = Counter()
    charsets = Counter()
    columns_total = 0
    arg_variants = defaultdict(Counter)

    for table, meta in schema.items():
        engines[meta["engine"]] += 1
        charsets[meta["charset"]] += 1
        if not meta["primary_key"]:
            no_pk.append(table)
        for col in meta["columns"]:
            columns_total += 1
            base = col["mysql_type"]
            counts[base] += 1
            if col["args"]:
                arg_variants[base][col["args"]] += 1
            if len(examples[base]) < 5:
                examples[base].append(f"{table}.{col['name']}")
            if base == "enum":
                enums[table].append(col["name"])
            if base in {"blob", "tinyblob", "mediumblob", "longblob"}:
                blobs.append({"table": table, "column": col["name"], "type": base})
            if base == "char" and col["args"] == "1":
                chars.append({"table": table, "column": col["name"], "nullable": col["nullable"]})
            if col["auto_increment"]:
                auto.append(f"{table}.{col['name']}")
            if col["on_update"]:
                on_update.append(f"{table}.{col['name']}")

    matrix = []
    for base, count in counts.most_common():
        sample = next((c for t in schema.values() for c in t["columns"] if c["mysql_type"] == base), None)
        matrix.append({
            "mysql_type": base,
            "columns": count,
            "proposed_pg_type": proposed_pg_type(sample) if sample else "text",
            "examples": examples[base],
            "note": {
                "int": "MySQL display width is metadata only; use integer/bigint by semantic range.",
                "float": "float(p,s) is approximate in MySQL; provisional numeric(p,s) for money-like fields; B1-29 owns final precision.",
                "double": "Provisional double precision; B1-29 owns money/rounding decisions.",
                "timestamp": "Provisional timestamptz; B1-32 owns timezone/update semantics.",
                "datetime": "Provisional timestamp without time zone; B1-32 owns timezone semantics.",
                "char": "char(1) flags/status values retained as char(1); B1-30 owns boolean conversion.",
                "enum": "Preserve values as text with CHECK or lookup table; no silent enum loss.",
                "blob": "Default bytea; known text-like blobs need column review.",
                "tinyint": "tinyint(4) is numeric here; no tinyint(1) booleans found.",
            }.get(base, "Review column-level semantics before migration."),
        })

    return {
        "table_count": len(schema),
        "column_count": columns_total,
        "engines": dict(engines),
        "charsets": dict(charsets),
        "type_counts": dict(counts),
        "arg_variants": {k: dict(v.most_common(12)) for k, v in arg_variants.items()},
        "type_matrix": matrix,
        "enum_columns_by_table": dict(enums),
        "blob_columns": blobs,
        "char1_columns": chars,
        "auto_increment_columns": auto,
        "on_update_columns": on_update,
        "tables_without_primary_key": no_pk,
        "dispositions": {k: len(v) for k, v in map_.items()},
    }


def encoding_analysis(sql: str, schema: dict[str, dict]) -> dict:
    total_cells = 0
    exceptions = []
    marker_totals = Counter()
    latin1_violations = []
    utf8mb3_four_byte = []

    for table, meta in schema.items():
        text_cols = [c["name"] for c in meta["columns"] if c["mysql_type"] in TEXT_TYPES]
        rows = dp.load_table(sql, table)
        table_charset = meta["charset"]
        for col in text_cols:
            col_meta = next(c for c in meta["columns"] if c["name"] == col)
            markers = Counter()
            marker_cells = 0
            for row in rows:
                value = row.get(col)
                if not isinstance(value, str):
                    continue
                total_cells += 1
                found = MARKER_RE.findall(value)
                if found:
                    marker_cells += 1
                    markers.update(found)
                if table_charset == "latin1" and any(ord(ch) > 255 for ch in value):
                    latin1_violations.append({"table": table, "column": col})
                if table_charset == "utf8mb3" and any(ord(ch) > 0xFFFF for ch in value):
                    utf8mb3_four_byte.append({"table": table, "column": col})
            if markers:
                exceptions.append({
                    "table": table,
                    "column": col,
                    "charset": table_charset,
                    "column_charset": col_meta["charset"],
                    "cells": marker_cells,
                    "occurrences": sum(markers.values()),
                    "markers": dict(markers),
                })
                marker_totals.update(markers)

    return {
        "dump_decodes_as_utf8": True,
        "set_names": "utf8mb4",
        "text_cells_scanned": total_cells,
        "table_charsets": dict(Counter(t["charset"] for t in schema.values())),
        "marker_totals": dict(marker_totals),
        "exceptions": exceptions,
        "latin1_non_latin1_cells": latin1_violations,
        "utf8mb3_four_byte_cells": utf8mb3_four_byte,
        "note": "Question-mark pairs are likely lost characters, not recoverable mojibake; quarantine rather than auto-replace.",
    }


def zero_date_analysis(sql: str, schema: dict[str, dict], map_: dict[str, list[str]]) -> dict:
    disposition = {t: "keep" for t in map_["keep"]}
    disposition.update({t: "needs-owner" for t in map_["needs_owner"]})
    disposition.update({t: "dead" for t in map_["dead"]})
    fields = []
    for table, meta in schema.items():
        rows = dp.load_table(sql, table)
        for col in meta["columns"]:
            hits = sum(1 for r in rows if isinstance(r.get(col["name"]), str) and r[col["name"]].startswith("0000-00-00"))
            if hits:
                fields.append({
                    "table": table,
                    "column": col["name"],
                    "mysql_type": col["mysql_type"],
                    "nullable": col["nullable"],
                    "default": col["default"],
                    "rows": len(rows),
                    "zero_cells": hits,
                    "disposition": disposition.get(table, "unknown"),
                    "proposed": "NULL" if col["nullable"] else "NULL + make column nullable (review) or documented sentinel",
                })
    return {
        "fields": fields,
        "field_count": len(fields),
        "zero_cells": sum(f["zero_cells"] for f in fields),
        "mapping": "zero date -> NULL; NOT NULL fields require an owner-approved nullability change",
        "substitution_log_format": {
            "run_id": "string",
            "source_table": "string",
            "source_pk": "string",
            "column": "string",
            "old_value": "0000-00-00[ 00:00:00]",
            "new_value": "NULL",
            "reason": "legacy zero date",
            "captured_at": "ISO-8601",
        },
    }


MODEL_NAMES = {
    "beneficios": "Beneficio",
    "beneficios_nivel_organizativo": "BeneficioNivelOrganizativo",
    "calculos_beneficios": "CalculoBeneficio",
    "cargos": "Cargo",
    "competencias": "Competencia",
    "departamentos": "Departamento",
    "descripcion_cargos_admin": "DescripcionCargoAdmin",
    "descripcion_cargos_taller": "DescripcionCargoTaller",
    "documento": "Documento",
    "empresas": "Empresa",
    "evaluacion_competencias": "EvaluacionCompetencia",
    "evaluacion_desempeno": "EvaluacionDesempeno",
    "glosario": "Glosario",
    "links_interes": "LinkInteres",
    "matriz_desempeno": "MatrizDesempeno",
    "matriz_jerarquizacion": "MatrizJerarquizacion",
    "matriz_nomina": "MatrizNomina",
    "matriz_resultados": "MatrizResultado",
    "nivel_organizativo": "NivelOrganizativo",
    "objetivo": "Objetivo",
    "paises": "Pais",
    "periodos": "Periodo",
    "permisos": "Permiso",
    "productos_servicios": "ProductoServicio",
    "relaciones_externas": "RelacionExterna",
    "tarea": "Tarea",
    "tipo_categoria": "TipoCategoria",
    "tipo_empresa": "TipoEmpresa",
    "tipo_escala_empresarial": "TipoEscalaEmpresarial",
    "tipo_escala_trabajadores": "TipoEscalaTrabajador",
    "tipo_frecuencia_salarial": "TipoFrecuenciaSalarial",
    "tipo_sector": "TipoSector",
    "tipo_sector_empresa": "TipoSectorEmpresa",
    "usuarios": "Usuario",
    "valoracioncargosadmon": "ValoracionCargoAdmin",
    "valoracioncargostaller": "ValoracionCargoTaller",
}

TENANT_DERIVATIONS = {
    "descripcion_cargos_admin": "via cargos.id_cargo -> cargos.id_empresa",
    "descripcion_cargos_taller": "via cargos.id_cargo -> cargos.id_empresa",
    "valoracioncargosadmon": "via cargos.id_cargo -> cargos.id_empresa",
    "valoracioncargostaller": "via cargos.id_cargo -> cargos.id_empresa",
    "beneficios_nivel_organizativo": "via id_beneficios -> beneficios.id -> beneficios.id_empresa",
    "calculos_beneficios": "via id_beneficio -> beneficios.id -> beneficios.id_empresa",
    "evaluacion_desempeno": "via id_matriz_nomina -> matriz_nomina.id_empresa",
    "evaluacion_competencias": "via id_evaluacion_desempeno -> evaluacion_desempeno.id_matriz_nomina -> matriz_nomina.id_empresa",
    "objetivo": "via id_evaluacion_desempeno -> evaluacion_desempeno.id_matriz_nomina -> matriz_nomina.id_empresa",
    "tarea": "via id_objetivo -> objetivo.id_evaluacion_desempeno -> ... -> matriz_nomina.id_empresa",
    "matriz_desempeno": "via id_matriz_nomina -> matriz_nomina.id_empresa",
}


def model_map(sql: str, schema: dict[str, dict], map_: dict[str, list[str]]) -> dict:
    mapped = []
    for table in map_["keep"]:
        meta = schema[table]
        cols = {c["name"]: c for c in meta["columns"]}
        tenant = None
        if table == "empresas":
            tenant = "id (tenant root)"
        elif "id_empresa" in cols:
            tenant = "id_empresa"
        elif "id_usuario" in cols:
            tenant = "id_usuario -> usuarios.id_empresa"
        elif table in TENANT_DERIVATIONS:
            tenant = TENANT_DERIVATIONS[table]
        created = next((c for c in ("creado", "creacion", "created_at") if c in cols), None)
        updated = next((c for c in ("modificado", "updated_at") if c in cols), None)
        primary_key = meta["primary_key"]
        pk_note = ""
        if not primary_key and table == "beneficios_nivel_organizativo":
            primary_key = ["id"]
            pk_note = "no declared PK; proposed surrogate id; id_periodo is nullable, so a composite PK is not valid without a nullability change"
        mapped.append({
            "table": table,
            "rows": len(dp.load_table(sql, table)),
            "disposition": "keep",
            "proposed_model": f"App\\Infrastructure\\Persistence\\Models\\{MODEL_NAMES.get(table, 'LegacyTable')}",
            "primary_key": primary_key,
            "primary_key_note": pk_note,
            "tenant_key": tenant or "none/global",
            "created_at_source": created,
            "updated_at_source": updated,
            "soft_delete": "deleted_at" if "deleted_at" in cols else "none",
            "note": "status is a domain flag, not a soft-delete marker" if "status" in cols else "",
        })

    pending = []
    for table in map_["needs_owner"]:
        meta = schema[table]
        pending.append({
            "table": table,
            "rows": len(dp.load_table(sql, table)),
            "primary_key": meta["primary_key"],
            "action": "await owner confirmation; do not generate a migration/model yet",
        })

    dead = []
    for table in map_["dead"]:
        dead.append({"table": table, "rows": len(dp.load_table(sql, table)), "action": "archive/exclude; do not migrate"})

    return {
        "keep_mapped": len(mapped),
        "needs_owner_pending": len(pending),
        "dead_excluded": len(dead),
        "keep": mapped,
        "pending": pending,
        "dead": dead,
        "coverage": f"{len(mapped)}/36 keep tables mapped; {len(pending)} needs-owner tables unresolved; {len(dead)} dead tables excluded",
    }


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    sql = dp.load_dump(DUMP)
    schema = parse_schema(sql)
    map_ = parse_table_map()
    if {k: len(v) for k, v in map_.items()} != {"keep": 36, "needs_owner": 11, "dead": 27}:
        raise SystemExit(f"unexpected table-map counts: { {k: len(v) for k,v in map_.items()} }")

    generated = datetime.now(timezone.utc).isoformat()
    provenance = {
        "generated_at": generated,
        "source": str(DUMP.relative_to(ROOT)),
        "sha256": hashlib.sha256(DUMP.read_bytes()).hexdigest(),
        "table_map": str(TABLE_MAP.relative_to(ROOT)),
        "provisional": True,
        "waivers": ["B0-10", "B0-11", "B0-14", "B0-07"],
    }
    types = {"provenance": provenance, **type_analysis(schema, map_)}
    encoding = {"provenance": provenance, **encoding_analysis(sql, schema)}
    zero = {"provenance": provenance, **zero_date_analysis(sql, schema, map_)}
    models = {"provenance": provenance, **model_map(sql, schema, map_)}

    for name, data in (
        ("b1-01-type-matrix.json", types),
        ("b1-02-encoding-audit.json", encoding),
        ("b1-03-zero-dates.json", zero),
        ("b1-04-table-model-map.json", models),
    ):
        (OUT / name).write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")

    print(f"tables={len(schema)} columns={types['column_count']} type_families={len(types['type_counts'])}")
    print(f"encoding_exceptions={len(encoding['exceptions'])} zero_fields={zero['field_count']} zero_cells={zero['zero_cells']}")
    print(models["coverage"])
    print(f"wrote {OUT.relative_to(ROOT)}/b1-0*.json")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
