# Table Evidence Reconciliation Template

| Field | Value |
|---|---|
| Status | **Template only - all tables UNRESOLVED** |
| Generator | `scripts/reconcile_legacy_evidence.py` |
| Dump | `Legacy/u790948797_sidecoms (2).sql` |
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
2. Copy the template to an owner-controlled working record before signing
   (for example `table_reconciliation.signed.csv`). Keep the generated
   template all `UNRESOLVED`.
3. In the working record, set `disposition` to exactly one of `keep`,
   `owner-confirmation`, `dead/archive`, `new-only` (or leave `UNRESOLVED`).
4. Record owner name/date and archive location for dead/archive decisions.
5. Reconcile the totals to 36/11/27 or record a superseding owner decision.
6. Do not edit `row_count` by hand; regenerate with the script after a fresh dump.

Regenerate:

```bash
python3 scripts/reconcile_legacy_evidence.py
python3 scripts/reconcile_legacy_evidence.py --check
```

## Table template

| Table | Rows | Cols | id_empresa | codempresa | categoria | ca | PHP refs | Candidate reference checks | Unmapped ref columns | Disposition | Owner | Date | Archive |
|---|---:|---:|---|---|---|---|---:|---|---|---|---|---|---|
| `archivos_subidos` | 6 | 10 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `auditoria` | 2171 | 7 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `beneficios` | 36 | 7 | yes | no | no | no | 82 | beneficios.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `beneficios_calculos` | 162 | 9 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `beneficios_nivel_organizativo` | 103 | 3 | no | no | no | no | 5 | beneficios_nivel_organizativo.id_beneficios->beneficios.id: unmatched_nonzero=24, zero=0; beneficios_nivel_organizativo.id_nivel_organizativo->nivel_organizativo.id: unmatched_nonzero=14, zero=0; beneficios_nivel_organizativo.id_periodo->periodos.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |
| `beneficios_niveles` | 205 | 8 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `calculos_beneficios` | 42 | 9 | no | no | no | no | 5 | calculos_beneficios.id_periodo->periodos.id: unmatched_nonzero=1, zero=3; calculos_beneficios.id_beneficio->beneficios.id: unmatched_nonzero=10, zero=0 |  | **UNRESOLVED** |  |  |  |
| `cargos` | 409 | 12 | yes | no | yes | no | 444 | cargos.id_empresa->empresas.id: unmatched_nonzero=0, zero=202; cargos.id_departamento->departamentos.id: unmatched_nonzero=15, zero=11 |  | **UNRESOLVED** |  |  |  |
| `cargos_10082023` | 346 | 12 | yes | no | yes | no | 0 | cargos_10082023.id_empresa->empresas.id: unmatched_nonzero=0, zero=202; cargos_10082023.id_departamento->departamentos.id: unmatched_nonzero=0, zero=11 |  | **UNRESOLVED** |  |  |  |
| `competencias` | 72 | 7 | yes | no | no | no | 91 | competencias.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `departamentos` | 242 | 8 | yes | no | yes | no | 477 | departamentos.id_empresa->empresas.id: unmatched_nonzero=0, zero=110 | idescala | **UNRESOLVED** |  |  |  |
| `departamentos_descripcion` | 0 | 3 | no | no | no | no | 0 | none | id_descripcion | **UNRESOLVED** |  |  |  |
| `descripcion_cargos_admin` | 260 | 109 | no | no | no | no | 8 | descripcion_cargos_admin.id_cargo->cargos.id: unmatched_nonzero=23, zero=0; descripcion_cargos_admin.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=231 |  | **UNRESOLVED** |  |  |  |
| `descripcion_cargos_taller` | 77 | 111 | no | no | yes | no | 8 | descripcion_cargos_taller.id_cargo->cargos.id: unmatched_nonzero=12, zero=0; descripcion_cargos_taller.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=70 |  | **UNRESOLVED** |  |  |  |
| `descripcioncargosadmon` | 127 | 45 | no | yes | yes | no | 0 | descripcioncargosadmon.idcargo->cargos.id: unmatched_nonzero=0, zero=0; descripcioncargosadmon.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0; descripcioncargosadmon.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=98 | idescala, idgrado | **UNRESOLVED** |  |  |  |
| `descripcioncargostaller` | 36 | 59 | no | yes | yes | no | 0 | descripcioncargostaller.idcargo->cargos.id: unmatched_nonzero=2, zero=0; descripcioncargostaller.iddepartamento->departamentos.id: unmatched_nonzero=2, zero=0; descripcioncargostaller.idrealizado_por->usuarios.id: unmatched_nonzero=0, zero=29 | idescala, idgrado | **UNRESOLVED** |  |  |  |
| `documento` | 17 | 6 | yes | no | no | no | 116 | documento.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `empresas` | 91 | 33 | no | no | no | no | 97 | empresas.id_pais->paises.id: unmatched_nonzero=0, zero=0; empresas.id_tipoempresa->tipo_empresa.id: unmatched_nonzero=0, zero=0; empresas.id_frecuenciasalarial->tipo_frecuencia_salarial.id: unmatched_nonzero=0, zero=0 | id_sector, id_escala_administrativo, id_escala_planta | **UNRESOLVED** |  |  |  |
| `evaluacion_competencias` | 4 | 6 | no | no | no | no | 2 | evaluacion_competencias.id_evaluacion_desempeno->evaluacion_desempeno.id: unmatched_nonzero=4, zero=0; evaluacion_competencias.id_competencia->competencias.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |
| `evaluacion_desempeno` | 1 | 4 | no | no | no | no | 6 | evaluacion_desempeno.id_matriz_nomina->matriz_nomina.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `glosario` | 57 | 8 | yes | no | no | no | 57 | glosario.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `leyes` | 3 | 7 | no | yes | no | no | 12 | none |  | **UNRESOLVED** |  |  |  |
| `links_interes` | 314 | 7 | yes | no | no | no | 8 | links_interes.id_empresa->empresas.id: unmatched_nonzero=0, zero=258 |  | **UNRESOLVED** |  |  |  |
| `matriz_beneficios_empresa` | 52 | 9 | no | yes | no | no | 0 | none | idescala | **UNRESOLVED** |  |  |  |
| `matriz_beneficios_empresa_calculos` | 1227 | 20 | no | yes | no | no | 0 | matriz_beneficios_empresa_calculos.idcodigomatriz->matriz_beneficios_empresa.id: unmatched_nonzero=0, zero=0; matriz_beneficios_empresa_calculos.idbeneficio->beneficios.id: unmatched_nonzero=1227, zero=0 | idescala | **UNRESOLVED** |  |  |  |
| `matriz_beneficios_empresa_detalle` | 10185 | 15 | no | yes | no | no | 0 | matriz_beneficios_empresa_detalle.idcodigomatriz->matriz_beneficios_empresa.id: unmatched_nonzero=0, zero=0; matriz_beneficios_empresa_detalle.idbeneficio->beneficios.id: unmatched_nonzero=10185, zero=0; matriz_beneficios_empresa_detalle.idnivel->nivel_organizativo.id: unmatched_nonzero=10185, zero=0 | idescala | **UNRESOLVED** |  |  |  |
| `matriz_desempeno` | 43 | 16 | no | no | no | no | 6 | matriz_desempeno.id_matriz_nomina->matriz_nomina.id: unmatched_nonzero=1, zero=0 |  | **UNRESOLVED** |  |  |  |
| `matriz_inicial_beneficios` | 38 | 9 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `matriz_inicial_beneficios_calculos` | 6 | 9 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `matriz_inicial_beneficios_niveles` | 8 | 8 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `matriz_inicial_glosario` | 38 | 7 | no | no | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `matriz_inicial_links_interes` | 9 | 7 | no | yes | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `matriz_jerarquizacion` | 91 | 20 | yes | no | yes | no | 15 | matriz_jerarquizacion.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `matriz_nomina` | 315 | 23 | yes | no | no | no | 258 | matriz_nomina.id_empresa->empresas.id: unmatched_nonzero=3, zero=152; matriz_nomina.id_cargo->cargos.id: unmatched_nonzero=2, zero=0; matriz_nomina.id_departamento->departamentos.id: unmatched_nonzero=16, zero=0 | id_tipodivisa | **UNRESOLVED** |  |  |  |
| `matriz_nomina_respaldo_fran` | 198 | 23 | yes | no | no | no | 0 | matriz_nomina_respaldo_fran.id_empresa->empresas.id: unmatched_nonzero=3, zero=152; matriz_nomina_respaldo_fran.id_cargo->cargos.id: unmatched_nonzero=0, zero=0; matriz_nomina_respaldo_fran.id_departamento->departamentos.id: unmatched_nonzero=0, zero=0 | id_tipodivisa | **UNRESOLVED** |  |  |  |
| `matriz_resultados` | 91 | 13 | yes | no | yes | no | 7 | matriz_resultados.id_matriz_resultado->matriz_resultados.id_matriz_resultado: unmatched_nonzero=0, zero=0; matriz_resultados.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `matrizcalculo` | 210 | 23 | no | yes | yes | no | 0 | none | idescala, idgrado | **UNRESOLVED** |  |  |  |
| `matrizcalculodetalle` | 13 | 11 | no | yes | yes | no | 0 | none | idescala | **UNRESOLVED** |  |  |  |
| `matrizdatos` | 152 | 26 | no | yes | yes | no | 0 | matrizdatos.idcargo->cargos.id: unmatched_nonzero=0, zero=0; matrizdatos.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idtipodivisa | **UNRESOLVED** |  |  |  |
| `matrizresultados` | 144 | 21 | no | yes | yes | no | 0 | matrizresultados.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idempleado | **UNRESOLVED** |  |  |  |
| `matrizresultadosdetalle` | 11 | 9 | no | yes | yes | no | 0 | none | idescala | **UNRESOLVED** |  |  |  |
| `menu` | 13 | 10 | no | no | no | no | 65 | menu.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu25072023` | 12 | 10 | no | no | no | no | 0 | menu25072023.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub` | 26 | 12 | no | no | no | no | 1 | menu_sub.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0; menu_sub.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub25072023` | 28 | 12 | no | no | no | no | 0 | menu_sub25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=2, zero=0; menu_sub25072023.id_menu->menu.id_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub_level_2` | 8 | 10 | no | no | no | no | 10 | menu_sub_level_2.id_sub_menu_level_2->menu_sub_level_2.id_sub_menu_level_2: unmatched_nonzero=0, zero=0; menu_sub_level_2.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub_level_2_25072023` | 10 | 10 | no | no | no | no | 0 | menu_sub_level_2_25072023.id_sub_menu_level_2->menu_sub_level_2.id_sub_menu_level_2: unmatched_nonzero=2, zero=0; menu_sub_level_2_25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub_level_3` | 0 | 10 | no | no | no | no | 5 | menu_sub_level_3.id_sub_menu_level_3->menu_sub_level_3.id_sub_menu_level_3: unmatched_nonzero=0, zero=0; menu_sub_level_3.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `menu_sub_level_3_25072023` | 4 | 10 | no | no | no | no | 0 | menu_sub_level_3_25072023.id_sub_menu_level_3->menu_sub_level_3.id_sub_menu_level_3: unmatched_nonzero=4, zero=0; menu_sub_level_3_25072023.id_sub_menu->menu_sub.id_sub_menu: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `nivel_organizativo` | 16 | 7 | yes | no | no | no | 9 | nivel_organizativo.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `objetivo` | 45 | 6 | no | no | yes | no | 104 | objetivo.id_evaluacion_desempeno->evaluacion_desempeno.id: unmatched_nonzero=36, zero=5 |  | **UNRESOLVED** |  |  |  |
| `paises` | 244 | 15 | no | no | no | no | 22 | none |  | **UNRESOLVED** |  |  |  |
| `periodo` | 31 | 4 | no | no | no | no | 10 | none | id_meses | **UNRESOLVED** |  |  |  |
| `periodos` | 10 | 6 | yes | no | no | no | 11 | periodos.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `permisos` | 100 | 34 | no | no | no | no | 304 | permisos.id_usuario->usuarios.id: unmatched_nonzero=10, zero=1 |  | **UNRESOLVED** |  |  |  |
| `productos_servicios` | 20 | 5 | yes | no | no | no | 50 | productos_servicios.id_empresa->empresas.id: unmatched_nonzero=0, zero=5 |  | **UNRESOLVED** |  |  |  |
| `relaciones_externas` | 10 | 7 | yes | no | no | no | 7 | relaciones_externas.id_empresa->empresas.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `relaciones_externas_descripcion` | 0 | 3 | no | no | no | no | 0 | relaciones_externas_descripcion.id_relaciones_externas->relaciones_externas.id: unmatched_nonzero=0, zero=0 | id_descripcion | **UNRESOLVED** |  |  |  |
| `revision` | 0 | 10 | no | no | no | no | 0 | revision.id_objetivo->objetivo.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `roles` | 3 | 5 | no | no | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `tarea` | 91 | 17 | no | no | no | no | 141 | tarea.id_objetivo->objetivo.id: unmatched_nonzero=0, zero=0 |  | **UNRESOLVED** |  |  |  |
| `temp_importar_matrizdatos` | 0 | 24 | no | yes | yes | no | 0 | temp_importar_matrizdatos.iddepartamento->departamentos.id: unmatched_nonzero=0, zero=0; temp_importar_matrizdatos.idcargo->cargos.id: unmatched_nonzero=0, zero=0 | idescala, idgrado, idtrabajador, idtipodivisa | **UNRESOLVED** |  |  |  |
| `tipo_categoria` | 2 | 4 | no | no | yes | no | 21 | none |  | **UNRESOLVED** |  |  |  |
| `tipo_empresa` | 3 | 5 | no | no | no | no | 52 | none |  | **UNRESOLVED** |  |  |  |
| `tipo_escala_empresarial` | 148 | 9 | no | no | yes | no | 32 | none |  | **UNRESOLVED** |  |  |  |
| `tipo_escala_trabajadores` | 4 | 10 | no | no | no | no | 7 | none | id_escala | **UNRESOLVED** |  |  |  |
| `tipo_escala_trabajadores_copy` | 4 | 10 | no | no | no | no | 2 | none | id_escala | **UNRESOLVED** |  |  |  |
| `tipo_frecuencia_salarial` | 6 | 5 | no | no | no | no | 13 | none |  | **UNRESOLVED** |  |  |  |
| `tipo_sector` | 5 | 6 | no | no | no | no | 16 | none |  | **UNRESOLVED** |  |  |  |
| `tipo_sector_empresa` | 101 | 6 | yes | no | no | no | 25 | tipo_sector_empresa.id_empresa->empresas.id: unmatched_nonzero=0, zero=1 |  | **UNRESOLVED** |  |  |  |
| `usuarios` | 91 | 19 | yes | no | no | no | 69 | usuarios.idcargo->cargos.id: unmatched_nonzero=0, zero=81; usuarios.id_empresa->empresas.id: unmatched_nonzero=0, zero=56; usuarios.id_parent->usuarios.id: unmatched_nonzero=8, zero=0 |  | **UNRESOLVED** |  |  |  |
| `usuarios_marketing` | 24 | 5 | no | no | no | no | 0 | none |  | **UNRESOLVED** |  |  |  |
| `valoracioncargosadmon` | 323 | 24 | no | no | no | no | 5 | valoracioncargosadmon.id_cargo->cargos.id: unmatched_nonzero=25, zero=0; valoracioncargosadmon.id_departamento->departamentos.id: unmatched_nonzero=26, zero=8; valoracioncargosadmon.id_realizado_por->usuarios.id: unmatched_nonzero=0, zero=277 |  | **UNRESOLVED** |  |  |  |
| `valoracioncargostaller` | 84 | 22 | no | no | no | no | 5 | valoracioncargostaller.id_cargo->cargos.id: unmatched_nonzero=12, zero=0; valoracioncargostaller.id_departamento->departamentos.id: unmatched_nonzero=7, zero=4; valoracioncargostaller.id_realizado_por->usuarios.id: unmatched_nonzero=0, zero=73 |  | **UNRESOLVED** |  |  |  |

## Sign-off rule

- `keep`: retain the table and its data in the target design.
- `owner-confirmation`: retained only after explicit owner confirmation.
- `dead/archive`: no target table; recoverable archive and retention owner recorded.
- `new-only`: no legacy table is migrated; a new model supersedes it (owner-approved).
- `UNRESOLVED`: blocks D-01; no drop/merge/omission is permitted.
