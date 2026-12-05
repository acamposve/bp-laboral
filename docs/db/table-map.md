# Table map — legacy MySQL schema

Phase 0 / B0-14 · generated from `Legacy/u790948797_sidecoms (2).sql` (2024-04-26) cross-referenced with static usage in `Legacy/app`

**Status:** snapshot classification complete. B0-10/B0-11 (live inventory and diff) still pending production dump access.

## How this classification was produced

1. Parsed every `CREATE TABLE` block from the dump (74 tables) for engine, charset, column count, PK, indexes.
2. Counted data rows per table from the `INSERT` payloads.
3. Extracted every `FROM` / `JOIN` / `INTO` / `UPDATE` target from all PHP files, and mapped tables to the module folders that use them.
4. Applied explicit overrides where a table is referenced only by dead code (the `menu*` family is read only by `layouts/class.menu.php`, which no page includes).

Machine-readable outputs: [`table-inventory.json`](../../artifacts/phase0/table-inventory.json), [`table-dispositions.tsv`](../../artifacts/phase0/table-dispositions.tsv).

## Summary

| Disposition | Tables | Rows |
|---|---:|---:|
| **keep** | 36 | 3,568 |
| **needs-owner confirmation** | 11 | 2,578 |
| **dead / archive** | 27 | 12,932 |
| **total** | **74** | **19,078** |

Findings that matter for Phase 1:

- **The database is small.** ~3.6k rows for the entire working schema; `COPY` will load it in seconds. The risk is schema shape, not volume.
- **Encoding is mixed:** 23 tables `latin1`, 44 `utf8mb3`, 7 `utf8mb4`. Every text column must be normalised to UTF-8 and audited (D3).
- **Four `MyISAM` tables are in active use:** `competencias`, `documento`, `productos_servicios` (plus the dead `periodo`). No transactions, no FK support — convert explicitly.
- **`auditoria` holds 2,171 rows that no code path writes.** Either an older application version or an external job writes it. This is the one concrete signal that production may differ from this snapshot — confirm before discarding.
- **The three largest tables are unreferenced** (`matriz_beneficios_empresa_detalle` 10,185 rows, `matriz_beneficios_empresa_calculos` 1,227, `cargos_10082023` 346). They may be irreplaceable business history, so they are not dropped silently.
- **No table has a foreign key.** Every relationship is implicit in the code (e.g. `cargos.id_departamento → departamentos.id`), so FK inference in Phase 1 must be reviewed row by row.

## Keep — 36 tables
| Table | Rows | Engine | Charset | Used by | Note |
|---|---:|---|---|---|---|
| `beneficios` | 36 | InnoDB | latin1 | beneficios, matriz-beneficios | — |
| `beneficios_nivel_organizativo` | 103 | InnoDB | latin1 | matriz-beneficios | — |
| `calculos_beneficios` | 42 | InnoDB | latin1 | matriz-beneficios | — |
| `cargos` | 409 | InnoDB | utf8mb3 | cargos, escalas, evaluacion_desempeno, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados, usuarios | — |
| `competencias` | 72 | MyISAM | utf8mb3 | cargos, competencias, evaluacion_desempeno | MyISAM — convert to InnoDB semantics. |
| `departamentos` | 242 | InnoDB | utf8mb3 | cargos, departamentos, evaluacion_desempeno, matriz-beneficios, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados, usuarios | — |
| `descripcion_cargos_admin` | 260 | InnoDB | utf8mb3 | cargos | — |
| `descripcion_cargos_taller` | 77 | InnoDB | utf8mb3 | cargos | — |
| `documento` | 17 | MyISAM | latin1 | leyesdocumentos, leyesdocumentos2 | MyISAM — convert to InnoDB semantics. |
| `empresas` | 91 | InnoDB | utf8mb3 | cargos, departamentos, empresa, escalas, evaluacion_desempeno, insert-empresa, login, matriz-beneficios, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados, perfil-usuario, usuarios | — |
| `evaluacion_competencias` | 4 | InnoDB | utf8mb4 | evaluacion_desempeno | — |
| `evaluacion_desempeno` | 1 | InnoDB | utf8mb4 | evaluacion_desempeno | — |
| `glosario` | 57 | InnoDB | utf8mb3 | glosario, view-glosario | — |
| `links_interes` | 314 | InnoDB | utf8mb3 | links, view-links | — |
| `matriz_desempeno` | 43 | InnoDB | utf8mb4 | evaluacion_desempeno, matriz-desempeno | — |
| `matriz_jerarquizacion` | 91 | InnoDB | utf8mb3 | insert-empresa, matriz-jerarquizacion, matriz-resultados | — |
| `matriz_nomina` | 315 | InnoDB | utf8mb3 | cargos, evaluacion_desempeno, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados | — |
| `matriz_resultados` | 91 | InnoDB | utf8mb3 | insert-empresa, matriz-resultados | — |
| `nivel_organizativo` | 16 | InnoDB | latin1 | matriz-beneficios, nivel-empresarial | — |
| `objetivo` | 45 | InnoDB | utf8mb4 | evaluacion_desempeno | — |
| `paises` | 244 | InnoDB | utf8mb3 | cargos, empresa, escalas, evaluacion_desempeno, insert-empresa, login, matriz-beneficios, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados | — |
| `periodos` | 10 | InnoDB | latin1 | matriz-beneficios | — |
| `permisos` | 100 | InnoDB | latin1 | departamentos, login, matriz-desempeno, matriz-nomina, perfil-usuario, registration, usuarios | — |
| `productos_servicios` | 20 | MyISAM | latin1 | empresa, escalas, insert-empresa, productos-servicios | MyISAM — convert to InnoDB semantics. |
| `relaciones_externas` | 10 | InnoDB | latin1 | cargos, relacion-externa | — |
| `tarea` | 91 | InnoDB | utf8mb4 | evaluacion_desempeno | — |
| `tipo_categoria` | 2 | InnoDB | utf8mb3 | actividades, beneficios, departamentos, evaluacion_desempeno, glosario, leyesdocumentos, leyesdocumentos2, links, matriz-beneficios, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados, nivel-empresarial, productos-servicios, relacion-externa, sectores, view-glosario, view-links | — |
| `tipo_empresa` | 3 | InnoDB | utf8mb3 | empresa, escalas, insert-empresa | — |
| `tipo_escala_empresarial` | 148 | InnoDB | utf8mb3 | cargos, empresa, escalas, evaluacion_desempeno, insert-empresa, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados | — |
| `tipo_escala_trabajadores` | 4 | InnoDB | utf8mb3 | cargos, evaluacion_desempeno, insert-empresa, matriz-desempeno, matriz-jerarquizacion, matriz-nomina, matriz-resultados | — |
| `tipo_frecuencia_salarial` | 6 | InnoDB | utf8mb3 | empresa, escalas, frecuencias, insert-empresa | — |
| `tipo_sector` | 5 | InnoDB | utf8mb3 | empresa, escalas, insert-empresa, sectores | — |
| `tipo_sector_empresa` | 101 | InnoDB | utf8mb3 | actividades, empresa, escalas, insert-empresa | — |
| `usuarios` | 91 | InnoDB | latin1 | departamentos, insert-empresa, login, perfil-usuario, registration, usuarios | — |
| `valoracioncargosadmon` | 323 | InnoDB | utf8mb3 | cargos | — |
| `valoracioncargostaller` | 84 | InnoDB | utf8mb3 | cargos | — |


## Needs owner confirmation — 11 tables
| Table | Rows | Engine | Charset | Used by | Note |
|---|---:|---|---|---|---|
| `archivos_subidos` | 6 | InnoDB | utf8mb3 | — | 6 rows; upload feature moved to filesystem names (`uploads/<id_empresa>/`), so this table may be orphaned. |
| `auditoria` | 2,171 | InnoDB | latin1 | — | 2,171 rows but no code path inserts into it — likely written by an earlier app version or external script. Owner must confirm before dropping. |
| `beneficios_calculos` | 162 | InnoDB | utf8mb3 | — | — |
| `beneficios_niveles` | 205 | InnoDB | utf8mb3 | — | — |
| `departamentos_descripcion` | 0 | InnoDB | latin1 | — | 0 rows — superseded by `descripcion_cargos_admin`. |
| `leyes` | 3 | InnoDB | utf8mb3 | — | 3 rows; `leyesdocumentos` uses `documento` instead. Likely a superseded design. |
| `relaciones_externas_descripcion` | 0 | InnoDB | latin1 | — | 0 rows — superseded by `relaciones_externas`. |
| `revision` | 0 | InnoDB | utf8mb4 | — | 0 rows, utf8mb4 — leftover. |
| `roles` | 3 | InnoDB | latin1 | — | 3 rows; permissions live in `permisos` flags, not roles. Likely unused. |
| `tipo_escala_trabajadores_copy` | 4 | InnoDB | utf8mb3 | empresa, escalas | 4 rows and referenced by `empresa`/`escalas`: a `_copy` table in active use is a red flag — confirm it is not a manual patch table before replacing. |
| `usuarios_marketing` | 24 | InnoDB | utf8mb4 | — | 24 rows, utf8mb4, not referenced by the app. Possibly a separate marketing campaign. |


## Dead / archive — 27 tables
| Table | Rows | Engine | Charset | Used by | Note |
|---|---:|---|---|---|---|
| `cargos_10082023` | 346 | InnoDB | utf8mb3 | — | 346 rows — manual backup taken 2023-08-10. Archive, do not migrate. |
| `descripcioncargosadmon` | 127 | InnoDB | utf8mb3 | — | — |
| `descripcioncargostaller` | 36 | InnoDB | utf8mb3 | — | — |
| `matriz_beneficios_empresa` | 52 | InnoDB | utf8mb3 | — | — |
| `matriz_beneficios_empresa_calculos` | 1,227 | InnoDB | utf8mb3 | — | — |
| `matriz_beneficios_empresa_detalle` | 10,185 | InnoDB | utf8mb3 | — | 10,185 rows — the largest table; unreferenced by current code. Confirm with owner before archiving (could be irreplaceable benefits history). |
| `matriz_inicial_beneficios` | 38 | InnoDB | utf8mb3 | — | — |
| `matriz_inicial_beneficios_calculos` | 6 | InnoDB | utf8mb3 | — | — |
| `matriz_inicial_beneficios_niveles` | 8 | InnoDB | utf8mb3 | — | — |
| `matriz_inicial_glosario` | 38 | InnoDB | utf8mb3 | — | — |
| `matriz_inicial_links_interes` | 9 | InnoDB | utf8mb3 | — | — |
| `matriz_nomina_respaldo_fran` | 198 | InnoDB | utf8mb3 | — | 198 rows — personal manual backup. Archive, do not migrate. |
| `matrizcalculo` | 210 | InnoDB | utf8mb3 | — | — |
| `matrizcalculodetalle` | 13 | InnoDB | utf8mb3 | — | — |
| `matrizdatos` | 152 | InnoDB | utf8mb3 | — | — |
| `matrizresultados` | 144 | InnoDB | utf8mb3 | — | — |
| `matrizresultadosdetalle` | 11 | InnoDB | utf8mb3 | — | — |
| `menu` | 13 | InnoDB | latin1 | layouts | 13 rows, referenced only by `layouts/class.menu.php`, which is never included. |
| `menu25072023` | 12 | InnoDB | latin1 | — | — |
| `menu_sub` | 26 | InnoDB | latin1 | layouts | — |
| `menu_sub25072023` | 28 | InnoDB | latin1 | — | — |
| `menu_sub_level_2` | 8 | InnoDB | latin1 | layouts | — |
| `menu_sub_level_2_25072023` | 10 | InnoDB | latin1 | — | — |
| `menu_sub_level_3` | 0 | InnoDB | latin1 | layouts | — |
| `menu_sub_level_3_25072023` | 4 | InnoDB | latin1 | — | — |
| `periodo` | 31 | MyISAM | latin1 | — | 31 rows, MyISAM, superseded by `periodos` (10 rows, used). |
| `temp_importar_matrizdatos` | 0 | InnoDB | utf8mb3 | — | — |


## Open questions (block B0-14 sign-off)

1. Who owns `auditoria` (2,171 rows) and can we confirm nothing still writes to it?
2. Is `matriz_beneficios_empresa_detalle` (10,185 rows) irreplaceable benefits history, or an abandoned experiment? Same for `matriz_inicial_*`.
3. Why is `tipo_escala_trabajadores_copy` in active use? Is it a manual patch table that must be merged into `tipo_escala_trabajadores`?
4. Can `usuarios_marketing` and `archivos_subidos` be dropped?
5. Do the `menu*` tables back a feature that still runs from another application? Current app builds its menu in `layouts/menu.php` in code, not from these tables.

## Next steps (Phase 1)

- Convert the 36 **keep** tables to PostgreSQL DDL (with the type rules in `docs/modernization-plan.md` §6.2).
- Add FKs inferred from code; quarantine orphans.
- Move the 27 dead + 11 unresolved tables to a cold-storage dump before they are excluded from the new schema.

