Decisión: D-01-TABLE-MAP-001 (Preparación T0-03)
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Fuente / SHA: Dump de trabajo / snapshot `aaf49d36...` (completar SHA exacto del repo/documento si aplica)
Alcance: 74/74 tablas catalogadas; sin tablas omitidas, fusionadas ni resueltas por inferencia
Conteos base propuestos: 36 keep / 11 owner-confirmation / 27 dead-or-archive (sujetos a validación fila por fila en `docs/migration/table_reconciliation.template.csv`)
Snapshot vs T0-04: Autorizo usar el dump `aaf49d36...` como base de trabajo para regenerar y validar el CSV de las 74 filas en T0-03; el cierre definitivo de D-01 queda sujeto a confirmar si se requiere snapshot fresco de producción vía T0-04.
Excepciones / Pendientes:
- Las 11 tablas en `owner-confirmation` requieren confirmación explícita fila por fila antes de darse por cerradas.
- Para cada fila `dead/archive`, completar en el CSV `archive_location`, responsable de retención y condición de recuperabilidad (no dejar vacíos).
- No modificar tablas ni dar por cerrado D-01 si falta validación de T0-04.
Firma: Alex Campos Velazquez