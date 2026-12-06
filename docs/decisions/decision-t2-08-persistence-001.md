Decisión: T2-08-PERSISTENCE-001 (D-02 / D-04 parcial para T2-08)
Fecha: 2026-12-06
Aprobador: Alex Campos Velazquez
Alcance: T2-08 — persistencia canónica y reglas numéricas

Reglas aprobadas:
- Tipo numérico y redondeo: enteros (`int`), sin decimales ni redondeo; cualquier entrada decimal se rechaza como inválida.
- Máximo por factor y máximo total: `0 <= factor <= 1000`; total máximo `1000`; valores superiores se rechazan con error de validación, sin truncar.
- Persistencia canónica (`D-02`): el servidor recalcula el score desde los factores validados (14 administrativo / 12 taller, suma no ponderada, sin `acreditacion`). Persiste score canónico, factores validados, procedencia y score legacy original sin sobrescribirlo.
- `direct`: procedencia `direct`; conserva el score directo como referencia; sin desglose de factores.
- `missing-detail`: procedencia/estado `incomplete`; cuarentena de revisión; no asigna `0` a factores faltantes.
- Derivación de grado (`D-03`) y fórmulas/pesos alternativos (`D-04`): fuera de alcance.

Implementación:
- `src/Bplaboral.Domain/Valuation/ValuationScoreService.cs`
- `src/Bplaboral.Infrastructure/Persistence/ValuationScoreSnapshot.cs`
- `src/Bplaboral.Infrastructure/Persistence/ValuationScoreSnapshotStore.cs`
- Migración `AddValuationScoreSnapshots` (`valuation_score_snapshots`)

Firma: Alex Campos Velazquez
