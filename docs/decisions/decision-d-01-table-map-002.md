Decisión: D-01-TABLE-MAP-002
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Alcance: T0-03 — mapa de las 74 tablas y disposiciones firmadas
Snapshot: aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a
Conteo final: 36 keep / 11 owner-confirmation / 27 dead/archive
Documento firmado: docs/migration/table_reconciliation.owner.csv
Baseline generado: docs/migration/table_reconciliation.template.csv (74/74 UNRESOLVED, sin cambios)

Disposiciones:
- 36 tablas `keep`, aprobadas.
- 27 tablas `dead/archive`, aprobadas con archive_location, retention_owner y recoverability completos.
- 11 tablas `owner-confirmation`, aprobadas como clasificación, pero pendientes de decisión final de negocio/migración:
  auditoria, beneficios_calculos, beneficios_niveles, calculos_beneficios, leyes,
  matriz_beneficios_empresa, matriz_beneficios_empresa_calculos,
  matriz_beneficios_empresa_detalle, menu_sub_level_3, periodo, roles.

Efecto:
- T0-03 queda aprobado y cerrado: mapa, conteos y campos de archivo/retención firmados.
- D-01 queda aprobado en su baseline de mapa de tablas; su cierre definitivo sigue abierto mientras las 11 tablas `owner-confirmation` no tengan decisión final y mientras T0-04 determine si se requiere un snapshot fresco de producción.
- El template generado permanece 74/74 `UNRESOLVED`; no se modifica ni se usa como decisión firmada.
- No se elimina, fusiona ni archiva ninguna tabla fuera de las 27 declaradas; el archivo conserva recuperabilidad desde el snapshot indicado.

Firma: Alex Campos Velazquez
