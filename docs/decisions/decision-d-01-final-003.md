Decisión: D-01-FINAL-003
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Alcance: cierre definitivo de D-01 / T0-03
Snapshot: aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a
Documento firmado: docs/migration/table_reconciliation.owner.csv
Conteo final: 41 keep / 0 owner-confirmation / 33 dead/archive

Disposiciones finales de las 11 tablas antes owner-confirmation:
- keep: auditoria, leyes, menu_sub_level_3, roles, periodo
- dead/archive: beneficios_calculos, beneficios_niveles, calculos_beneficios,
  matriz_beneficios_empresa, matriz_beneficios_empresa_calculos,
  matriz_beneficios_empresa_detalle

Las 33 filas dead/archive tienen archive_location, retention_owner y recoverability
completos, con recuperabilidad desde el snapshot indicado. El template generado
permanece 74/74 UNRESOLVED y no se usa como decisión firmada.

D-01 queda aprobado y cerrado sobre este snapshot para diseño y migración.
T0-04 queda únicamente como refresco operativo opcional si se requiere un dump
fresco de producción; no bloquea el diseño ni el cierre de D-01.

Firma: Alex Campos Velazquez
