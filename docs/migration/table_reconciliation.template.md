# Table Evidence Reconciliation Template

| Field | Value |
|---|---|
| Status | **Template only - all tables UNRESOLVED** |
| Generator | `scripts/reconcile_legacy_evidence.py` |
| Dump | `Legacy/BPlaboral_database_dump.sql` |
| Dump SHA-256 | `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a` |
| Tables | 74 |
| Parsed rows | 19078 |
| Unresolved tables | 74 / 74 |
| Signed dispositions | 0 |

> **No disposition is assigned by this template.** Every table starts as
> `UNRESOLVED`. The constitution’s aggregate 36 keep / 11 owner-confirmation /
> 27 dead-or-archive counts must be reconciled by the owner and signed here.
> Do not drop, merge, or omit any table from this template. The dump is dated
> 2024-04-26 and remains provisional pending a fresh production dump (D-01).

> **Zero PII/secrets.** This file contains schema names, counts, and structural
> signals only. No row values, names, documents, salaries, credentials, or
> connection strings are printed or stored.

> **Candidate checks are not dispositions.** The reference counts are name-based
> screening aids; they do not prove referential integrity, and `0` is treated as
> an exceptional 'unassigned/no reference' value, not an automatic orphan.

## How to use

1. Review each table and its structural signals.
2. `context_hint`, `php_reference_evidence`, `no_php_name_occurrence`,
   `plan_33_no_active_php_reference`, and `menu_evidence` are observed/name-derived
   evidence only; they are not dispositions. The plan-33 marker is copied from
   the plan's evidence list, not an active-writer verification.
3. Copy the template to an owner-controlled working record before signing
   (for example `table_reconciliation.signed.csv`). Keep the generated
   template all `UNRESOLVED`.
4. In the working record, set `disposition` to exactly one of `keep`,
   `owner-confirmation`, `dead/archive`, `new-only` (or leave `UNRESOLVED`).
5. Record owner name/date, archive location, retention owner, and recoverability
   for dead/archive decisions.
6. Reconcile the totals to 36/11/27 or record a superseding owner decision.
7. Do not edit `row_count` by hand; regenerate with the script after a fresh dump.

Regenerate:

```bash
python3 scripts/reconcile_legacy_evidence.py
python3 scripts/reconcile_legacy_evidence.py --check
```

## Table template

| Table | Context hint | Rows | Cols | id_empresa | codempresa | categoria | ca | PHP refs | PHP evidence | No PHP name occurrence | Plan 33 no-active | Menu evidence | Candidate reference checks | Unmapped ref columns | Disposition | Owner | Date | Archive | Retention owner | Recoverability |
|---|---|---:|---:|---|---|---|---|---:|---|---|---|---|---|---|---|---|---|---|---|---|
| `archivos_subidos` | documents/files evidence | 6 | 10 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `auditoria` | auth/security/audit evidence | 2171 | 7 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `beneficios` | benefits evidence | 36 | 7 | yes | no | no | no | 82 | name_occurrences_gt_0 | no | no | none | beneficios.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `beneficios_calculos` | benefits evidence | 162 | 9 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `beneficios_nivel_organizativo` | benefits evidence | 103 | 3 | no | no | no | no | 5 | name_occurrences_gt_0 | no | no | none | beneficios_nivel_organizativo.id_beneficios->beneficios.id: unmatched_nonzero=24, zero=0; beneficios_nivel_organizativo.id_nivel_organizativo->nivel_organizativo.id: unmatched_nonzero=14, zero=0; beneficios_nivel_organizativo.id_periodo->periodos.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `beneficios_niveles` | benefits evidence | 205 | 8 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `calculos_beneficios` | unclassified name family | 42 | 9 | no | no | no | no | 5 | name_occurrences_gt_0 | no | no | none | calculos_beneficios.id_periodo->periodos.id: unmatched_nonzero=1, zero=3; calculos_beneficios.id_beneficio->beneficios.id: unmatched_nonzero=10, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `cargos` | job architecture evidence | 409 | 12 | yes | no | yes | no | 444 | name_occurrences_gt_0 | no | no | none | cargos.id_empresa->empresas.id: unmatched_nonzero=0, zero=202; cargos.id_departamento->departamentos.id: unmatched_nonzero=15, zero=11 |  | **UNRESOLVED** |  |  |  |  |  |
| `cargos_10082023` | job architecture evidence | 346 | 12 | yes | no | yes | no | 0 | no_name_occurrence | yes | yes | none | cargos_10082023.id_empresa->empresas.id: unmatched_nonzero=0, zero=202; cargos_10082023.id_departamento->departamentos.id: unmatched_nonzero=0, zero=11 |  | **UNRESOLVED** |  |  |  |  |  |
| `competencias` | performance evidence | 72 | 7 | yes | no | no | no | 91 | name_occurrences_gt_0 | no | no | none | competencias.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `departamentos` | job architecture evidence | 242 | 8 | yes | no | yes | no | 477 | name_occurrences_gt_0 | no | no | none | departamentos.id_empresa->empresas.id: unmatched_nonzero=0, zero=110 | idescala | **UNRESOLVED** |  |  |  |  |  |
| `departamentos_descripcion` | job architecture evidence | 0 | 3 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | none | id_descripcion | **UNRESOLVED** |  |  |  |  |  |
| `descripcion_cargos_admin` | job architecture evidence | 260 | 109 | no | no | no | no | 8 | name_occurrences_gt_0 | no | no | none | descripcion_cargos_admin.id_cargo->cargos.id: unmatched_nonzero=23, zero=0; descripcion_cargos_admin.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=231 |  | **UNRESOLVED** |  |  |  |  |  |
| `descripcion_cargos_taller` | job architecture evidence | 77 | 111 | no | no | yes | no | 8 | name_occurrences_gt_0 | no | no | none | descripcion_cargos_taller.id_cargo->cargos.id: unmatched_nonzero=12, zero=0; descripcion_cargos_taller.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=70 |  | **UNRESOLVED** |  |  |  |  |  |
| `descripcioncargosadmon` | job architecture evidence | 127 | 45 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | descripcioncargosadmon.idcargo->cargos.id: unmatched_nonzero=0, zero=0; descripcioncargosadmon.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0; descripcioncargosadmon.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=98 | idescala, idgrado | **UNRESOLVED** |  |  |  |  |  |
| `descripcioncargostaller` | job architecture evidence | 36 | 59 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | descripcioncargostaller.idcargo->cargos.id: unmatched_nonzero=2, zero=0; descripcioncargostaller.iddepartamento->departamentos.id: unmatched_nonzero=2, zero=0; descripcioncargostaller.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=29 | idescala, idgrado | **UNRESOLVED** |  |  |  |  |  |
| `documento` | documents/files evidence | 17 | 6 | yes | no | no | no | 116 | name_occurrences_gt_0 | no | no | none | documento.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `empresas` | company/reference catalog | 91 | 33 | no | no | no | no | 97 | name_occurrences_gt_0 | no | no | none | empresas.id_pais->paises.id: unmatched_nonzero=0, zero=0; empresas.id_tipoempresa->tipo_empresa.id: unmatched_nonzero=0, zero=0; empresas.id_frecuenciasalarial->tipo_frecuencia_salarial.id: unmatched_nonzero=0, zero=0 | id_sector, id_escala_administrativo, id_escala_planta | **UNRESOLVED** |  |  |  |  |  |
| `evaluacion_competencias` | performance evidence | 4 | 6 | no | no | no | no | 2 | name_occurrences_gt_0 | no | no | none | evaluacion_competencias.id_evaluacion_desempeno->evaluacion_desempeno.id: unmatched_nonzero=4, zero=0; evaluacion_competencias.id_competencia->competencias.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `evaluacion_desempeno` | performance evidence | 1 | 4 | no | no | no | no | 6 | name_occurrences_gt_0 | no | no | none | evaluacion_desempeno.id_matriz_nomina->matriz_nomina.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `glosario` | unclassified name family | 57 | 8 | yes | no | no | no | 57 | name_occurrences_gt_0 | no | no | none | glosario.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `leyes` | documents/files evidence | 3 | 7 | no | yes | no | no | 12 | name_occurrences_gt_0 | no | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `links_interes` | unclassified name family | 314 | 7 | yes | no | no | no | 8 | name_occurrences_gt_0 | no | no | none | links_interes.id_empresa->empresas.id: unmatched_nonzero=0, zero=258 |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_beneficios_empresa` | unclassified name family | 52 | 9 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none | idescala | **UNRESOLVED** |  |  |  |  |  |
| `matriz_beneficios_empresa_calculos` | unclassified name family | 1227 | 20 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | matriz_beneficios_empresa_calculos.idcodigomatriz->matriz_beneficios_empresa.id: unmatched_nonzero=0, zero=0; matriz_beneficios_empresa_calculos.idbeneficio->beneficios.id: unmatched_nonzero=1227, zero=0 | idescala | **UNRESOLVED** |  |  |  |  |  |
| `matriz_beneficios_empresa_detalle` | unclassified name family | 10185 | 15 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | matriz_beneficios_empresa_detalle.idcodigomatriz->matriz_beneficios_empresa.id: unmatched_nonzero=0, zero=0; matriz_beneficios_empresa_detalle.idbeneficio->beneficios.id: unmatched_nonzero=10185, zero=0; matriz_beneficios_empresa_detalle.idnivel->nivel_organizativo.id: unmatched_nonzero=10185, zero=0 | idescala | **UNRESOLVED** |  |  |  |  |  |
| `matriz_desempeno` | performance evidence | 43 | 16 | no | no | no | no | 6 | name_occurrences_gt_0 | no | no | none | matriz_desempeno.id_matriz_nomina->matriz_nomina.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_inicial_beneficios` | unclassified name family | 38 | 9 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_inicial_beneficios_calculos` | unclassified name family | 6 | 9 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_inicial_beneficios_niveles` | unclassified name family | 8 | 8 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_inicial_glosario` | unclassified name family | 38 | 7 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_inicial_links_interes` | unclassified name family | 9 | 7 | no | yes | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_jerarquizacion` | compensation analysis evidence | 91 | 20 | yes | no | yes | no | 15 | name_occurrences_gt_0 | no | no | none | matriz_jerarquizacion.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `matriz_nomina` | payroll evidence | 315 | 23 | yes | no | no | no | 258 | name_occurrences_gt_0 | no | no | none | matriz_nomina.id_empresa->empresas.id: unmatched_nonzero=3, zero=152; matriz_nomina.id_cargo->cargos.id: unmatched_nonzero=2, zero=0; matriz_nomina.id_departamento->departamentos.id: unmatched_nonzero=16, zero=0 | id_tipodivisa | **UNRESOLVED** |  |  |  |  |  |
| `matriz_nomina_respaldo_fran` | payroll evidence | 198 | 23 | yes | no | no | no | 0 | no_name_occurrence | yes | yes | none | matriz_nomina_respaldo_fran.id_empresa->empresas.id: unmatched_nonzero=3, zero=152; matriz_nomina_respaldo_fran.id_cargo->cargos.id: unmatched_nonzero=0, zero=0; matriz_nomina_respaldo_fran.id_departamento->departamentos.id: unmatched_nonzero=0, zero=0 | id_tipodivisa | **UNRESOLVED** |  |  |  |  |  |
| `matriz_resultados` | compensation analysis evidence | 91 | 13 | yes | no | yes | no | 7 | name_occurrences_gt_0 | no | no | none | matriz_resultados.id_matriz_resultado->matriz_resultados.id_matriz_resultado: unmatched_nonzero=0, zero=0; matriz_resultados.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `matrizcalculo` | unclassified name family | 210 | 23 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | none | idescala, idgrado | **UNRESOLVED** |  |  |  |  |  |
| `matrizcalculodetalle` | unclassified name family | 13 | 11 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | none | idescala | **UNRESOLVED** |  |  |  |  |  |
| `matrizdatos` | unclassified name family | 152 | 26 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | matrizdatos.idcargo->cargos.id: unmatched_nonzero=0, zero=0; matrizdatos.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idtipodivisa | **UNRESOLVED** |  |  |  |  |  |
| `matrizresultados` | unclassified name family | 144 | 21 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | matrizresultados.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idempleado | **UNRESOLVED** |  |  |  |  |  |
| `matrizresultadosdetalle` | unclassified name family | 11 | 9 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | none | idescala | **UNRESOLVED** |  |  |  |  |  |
| `menu` | menu/navigation evidence | 13 | 10 | no | no | no | no | 65 | name_occurrences_gt_0 | no | no | menu_table_or_reference | menu.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu25072023` | menu/navigation evidence | 12 | 10 | no | no | no | no | 0 | no_name_occurrence | yes | yes | menu_table_or_reference | menu25072023.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub` | menu/navigation evidence | 26 | 12 | no | no | no | no | 1 | name_occurrences_gt_0 | no | no | menu_table_or_reference | menu_sub.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0; menu_sub.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub25072023` | menu/navigation evidence | 28 | 12 | no | no | no | no | 0 | no_name_occurrence | yes | yes | menu_table_or_reference | menu_sub25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=2, zero=0; menu_sub25072023.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub_level_2` | menu/navigation evidence | 8 | 10 | no | no | no | no | 10 | name_occurrences_gt_0 | no | no | menu_table_or_reference | menu_sub_level_2.id_sub_menu_level_2->menu_sub_level_2.id_sub_menu_level_2: unmatched_nonzero=0, zero=0; menu_sub_level_2.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub_level_2_25072023` | menu/navigation evidence | 10 | 10 | no | no | no | no | 0 | no_name_occurrence | yes | yes | menu_table_or_reference | menu_sub_level_2_25072023.id_sub_menu_level_2->menu_sub_level_2.id_sub_menu_level_2: unmatched_nonzero=2, zero=0; menu_sub_level_2_25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub_level_3` | menu/navigation evidence | 0 | 10 | no | no | no | no | 5 | name_occurrences_gt_0 | no | no | menu_table_or_reference | menu_sub_level_3.id_sub_menu_level_3->menu_sub_level_3.id_sub_menu_level_3: unmatched_nonzero=0, zero=0; menu_sub_level_3.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `menu_sub_level_3_25072023` | menu/navigation evidence | 4 | 10 | no | no | no | no | 0 | no_name_occurrence | yes | yes | menu_table_or_reference | menu_sub_level_3_25072023.id_sub_menu_level_3->menu_sub_level_3.id_sub_menu_level_3: unmatched_nonzero=4, zero=0; menu_sub_level_3_25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `nivel_organizativo` | benefits evidence | 16 | 7 | yes | no | no | no | 9 | name_occurrences_gt_0 | no | no | none | nivel_organizativo.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `objetivo` | performance evidence | 45 | 6 | no | no | yes | no | 104 | name_occurrences_gt_0 | no | no | none | objetivo.id_evaluacion_desempeno->evaluacion_desempeno.id: unmatched_nonzero=36, zero=5 |  | **UNRESOLVED** |  |  |  |  |  |
| `paises` | company/reference catalog | 244 | 15 | no | no | no | no | 22 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `periodo` | payroll evidence | 31 | 4 | no | no | no | no | 10 | name_occurrences_gt_0 | no | yes | none | none | id_meses | **UNRESOLVED** |  |  |  |  |  |
| `periodos` | payroll evidence | 10 | 6 | yes | no | no | no | 11 | name_occurrences_gt_0 | no | no | none | periodos.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `permisos` | auth/security/audit evidence | 100 | 34 | no | no | no | no | 304 | name_occurrences_gt_0 | no | no | none | permisos.id_usuario->usuarios.id: unmatched_nonzero=10, zero=1 |  | **UNRESOLVED** |  |  |  |  |  |
| `productos_servicios` | unclassified name family | 20 | 5 | yes | no | no | no | 50 | name_occurrences_gt_0 | no | no | none | productos_servicios.id_empresa->empresas.id: unmatched_nonzero=0, zero=5 |  | **UNRESOLVED** |  |  |  |  |  |
| `relaciones_externas` | unclassified name family | 10 | 7 | yes | no | no | no | 7 | name_occurrences_gt_0 | no | no | none | relaciones_externas.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `relaciones_externas_descripcion` | unclassified name family | 0 | 3 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | relaciones_externas_descripcion.id_relaciones_externas->relaciones_externas.id: unmatched_nonzero=0, zero=0 | id_descripcion | **UNRESOLVED** |  |  |  |  |  |
| `revision` | auth/security/audit evidence | 0 | 10 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | revision.id_objetivo->objetivo.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `roles` | auth/security/audit evidence | 3 | 5 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tarea` | performance evidence | 91 | 17 | no | no | no | no | 141 | name_occurrences_gt_0 | no | no | none | tarea.id_objetivo->objetivo.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `temp_importar_matrizdatos` | unclassified name family | 0 | 24 | no | yes | yes | no | 0 | no_name_occurrence | yes | yes | none | temp_importar_matrizdatos.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0; temp_importar_matrizdatos.idcargo->cargos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idtrabajador, idtipodivisa | **UNRESOLVED** |  |  |  |  |  |
| `tipo_categoria` | company/reference catalog | 2 | 4 | no | no | yes | no | 21 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tipo_empresa` | company/reference catalog | 3 | 5 | no | no | no | no | 52 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tipo_escala_empresarial` | company/reference catalog | 148 | 9 | no | no | yes | no | 32 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tipo_escala_trabajadores` | company/reference catalog | 4 | 10 | no | no | no | no | 7 | name_occurrences_gt_0 | no | no | none | none | id_escala | **UNRESOLVED** |  |  |  |  |  |
| `tipo_escala_trabajadores_copy` | company/reference catalog | 4 | 10 | no | no | no | no | 2 | name_occurrences_gt_0 | no | no | none | none | id_escala | **UNRESOLVED** |  |  |  |  |  |
| `tipo_frecuencia_salarial` | company/reference catalog | 6 | 5 | no | no | no | no | 13 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tipo_sector` | company/reference catalog | 5 | 6 | no | no | no | no | 16 | name_occurrences_gt_0 | no | no | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `tipo_sector_empresa` | company/reference catalog | 101 | 6 | yes | no | no | no | 25 | name_occurrences_gt_0 | no | no | none | tipo_sector_empresa.id_empresa->empresas.id: unmatched_nonzero=0, zero=1 |  | **UNRESOLVED** |  |  |  |  |  |
| `usuarios` | auth/security/audit evidence | 91 | 19 | yes | no | no | no | 69 | name_occurrences_gt_0 | no | no | none | usuarios.idcargo->cargos.id: unmatched_nonzero=0, zero=81; usuarios.id_empresa->empresas.id: unmatched_nonzero=0, zero=56; usuarios.id_parent->usuarios.id: unmatched_nonzero=8, zero=0 |  | **UNRESOLVED** |  |  |  |  |  |
| `usuarios_marketing` | auth/security/audit evidence | 24 | 5 | no | no | no | no | 0 | no_name_occurrence | yes | yes | none | none |  | **UNRESOLVED** |  |  |  |  |  |
| `valoracioncargosadmon` | job architecture evidence | 323 | 24 | no | no | no | no | 5 | name_occurrences_gt_0 | no | no | none | valoracioncargosadmon.id_cargo->cargos.id: unmatched_nonzero=25, zero=0; valoracioncargosadmon.id_departamento->departamentos.id: unmatched_nonzero=26, zero=8; valoracioncargosadmon.id_realizado_por->usuarios.id: unmatched_nonzero=0, zero=277 |  | **UNRESOLVED** |  |  |  |  |  |
| `valoracioncargostaller` | job architecture evidence | 84 | 22 | no | no | no | no | 5 | name_occurrences_gt_0 | no | no | none | valoracioncargostaller.id_cargo->cargos.id: unmatched_nonzero=12, zero=0; valoracioncargostaller.id_departamento->departamentos.id: unmatched_nonzero=7, zero=4; valoracioncargostaller.id_realizado_por->usuarios.id: unmatched_nonzero=0, zero=73 |  | **UNRESOLVED** |  |  |  |  |  |

## Sign-off rule

- `keep`: retain the table and its data in the target design.
- `owner-confirmation`: retained only after explicit owner confirmation.
- `dead/archive`: no target table; recoverable archive and retention owner recorded.
- `new-only`: no legacy table is migrated; a new model supersedes it (owner-approved).
- `UNRESOLVED`: blocks D-01; no drop/merge/omission is permitted.
