Decisión: T2-08-SCORE-PURE-001
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Factores y categorías:
- Administrativo (14 factores): educacion, experiencia, problemas, supervision, financiera, maquinarias, contactos, decisiones, informacion, esfuerzo, mental, sensorial, ambiental, riesgo.
- Taller (12 factores): los mismos 12, excluyendo `supervision` y `financiera`.
Regla aritmética base:
- Suma no ponderada de los factores aplicables a la categoría.
- `acreditacion` no participa en el cálculo.
- El servidor siempre recalcula el score; nunca se confía ni se acepta un total impuesto por el cliente.
Política de valores y bordes (servicio puro):
- `null` por factor: tratar como dato faltante / inválido para cálculo completo (no asumir silenciosamente `0` salvo regla explícita contraria; rechazar o devolver error de validación cuando falte un factor requerido).
- `0`: valor válido en un factor si el dominio/escala lo permite.
- Negativos: rechazar con error de validación (no normalizar silenciosamente a `0`).
- Máximo por factor / máximo total / tope: [confirmar si hay límite por factor o tope global distinto de 1000; si no está fijado aún, rechazar/marcar pendiente de regla].
- Tipo numérico y redondeo: [confirmar entero vs decimal y política de redondeo, p. ej. entero o half-up/banker's si hay decimales].
- Valoración "directa" o con detalle incompleto: no inventar desglose de factores; marcar como incompleta/no calculable por detalle faltante hasta regla D-02.
- Overflow / errores: devolver error de dominio/validación explícito ante overflow o entradas inválidas (nunca truncar silenciosamente).
- Casos límite requeridos en tests: `0`, `1`, máximo configurado, `1000`, valores negativos y `null`.
Persistencia PostgreSQL y gates D-02 / D-03 / D-04:
- Quedan abiertos/diferidos para cierre completo de persistencia: fuente canónica final en BD vs recálculo (`D-02`), tratamiento persistido de direct/missing-detail (`D-02`), derivación de grado (`D-03`) y pesos/fórmulas/redondeo especiales (`D-04`).
- Autorizado implementar primero el servicio puro de dominio y su suite de tests unitarios con estas reglas.
Firma: Alex Campos Velazquez

> **Nota posterior (2026-12-10):** `D-02` (2026-12-08) y `D-03` (2026-12-06) quedaron aprobados después de esta decisión; ver `constitution.md` §10. Las fórmulas `D-04` restantes están propuestas en `constitution.md` §12. El texto firmado de arriba se conserva sin cambios como historial.
