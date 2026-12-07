Decisión: D-03-GRADE-DERIVATION-001
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Alcance: derivación de grado desde score canónico o directo; política de re-grado

Política aprobada: Opción A — derivación obligatoria.
- El grado canónico se deriva del score canónico entero (`0..1000`) y la escala
  vigente de la empresa para la categoría del cargo.
- `categoria=1` usa la escala administrativa; `categoria=2` usa la escala de
  taller/planta. No hay fallback entre categorías.
- No se acepta un grado manual no auditado como verdad primaria.
- El grado legacy se conserva solo como referencia histórica/auditoría.

Valoraciones direct:
- Opción D-1: el grado se deriva del score directo validado (`0..1000`).
- Procedencia explícita: `DerivedFromDirectScore`.
- No se inventa desglose de factores ni se presenta el grado como derivado de factores.

Incomplete / missing-detail:
- No se calcula grado canónico ni se asigna `0`/default.
- Estado `NotCalculable`/cuarentena.
- El dato legacy se conserva solo como referencia.

Lookup y estados:
- Límites `minimo` y `maximo` inclusivos.
- `NoGrade`: score nulo/ausente/fuera de rango.
- `ScaleGap`: score dentro del rango global de la escala pero sin banda; ejemplos
  confirmados: 679 en escala 12 administrativa y 524–526 en escala 3 taller.
- `AmbiguousGrade`: más de una banda coincide; ejemplo escala 15 administrativa.
- `ScaleMissing`: no hay escala disponible.
- `InvalidCategory`: categoría inválida o escala de otra categoría.
- Prohibido desempatar por orden de fila, ID o grado, y prohibido reparar
  silenciosamente en código. Los gaps/solapamientos se corrigen en la escala y
  los registros legacy inconsistentes se reportan/cuarentenan.

Re-grado por cambio de escala:
- Recálculo transaccional y auditado para los cargos afectados.
- Las copias en `valoracioncargos*` se actualizan o se marcan `stale`/pendientes
  de reconciliación según D-02; nunca quedan como verdad silenciosa discrepante.

Fuera de alcance:
- Cierre completo de D-02, D-06, D-07 o T0-04.
- Persistencia de grado, ETL, UI y consumidores S3.

Firma: Alex Campos Velazquez
