# B1-04 — Provisional table/model map

**Status:** PROVISIONAL / partial. Owner: engineering. Waiver: **W-B1-04**.
**Source:** `docs/db/table-map.md` + dump schema. Coverage: **36/36 keep tables mapped; 11 needs-owner tables unresolved; 27 dead tables excluded**.

> B0-14 is not signed off and the live table inventory is not available. This map is a proposal for the 36 `keep` tables only; the 11 `needs-owner` tables are deliberately unmapped, and the 27 `dead` tables are excluded.

## Proposed mapping — 36 keep tables

Model namespace proposal: `App\Infrastructure\Persistence\Models` (ADR 0001). Existing `App\Models\User` is not the legacy `usuarios` model; `usuarios` maps to `Usuario` and auth replacement remains B1-06.

| Table | Rows | Proposed model | PK | Tenant key | Created / updated source | Soft delete |
|---|---:|---|---|---|---|---|
| `beneficios` | 36 | `Beneficio` | `id` | id_empresa | creacion / modificado | none |
| `beneficios_nivel_organizativo` | 103 | `BeneficioNivelOrganizativo` | `id` *(proposed surrogate)* | via id_beneficios -> beneficios.id -> beneficios.id_empresa | — / — | none |
| `calculos_beneficios` | 42 | `CalculoBeneficio` | `id` | via id_beneficio -> beneficios.id -> beneficios.id_empresa | — / — | none |
| `cargos` | 409 | `Cargo` | `id` | id_empresa | creacion / modificado | none |
| `competencias` | 72 | `Competencia` | `id` | id_empresa | creacion / modificado | none |
| `departamentos` | 242 | `Departamento` | `id` | id_empresa | creacion / modificado | none |
| `descripcion_cargos_admin` | 260 | `DescripcionCargoAdmin` | `id` | via cargos.id_cargo -> cargos.id_empresa | creacion / modificado | none |
| `descripcion_cargos_taller` | 77 | `DescripcionCargoTaller` | `id` | via cargos.id_cargo -> cargos.id_empresa | creacion / modificado | none |
| `documento` | 17 | `Documento` | `id` | id_empresa | creacion / modificado | none |
| `empresas` | 91 | `Empresa` | `id` | id (tenant root) | creado / modificado | none |
| `evaluacion_competencias` | 4 | `EvaluacionCompetencia` | `id` | via id_evaluacion_desempeno -> evaluacion_desempeno.id_matriz_nomina -> matriz_nomina.id_empresa | — / — | none |
| `evaluacion_desempeno` | 1 | `EvaluacionDesempeno` | `id` | via id_matriz_nomina -> matriz_nomina.id_empresa | — / — | none |
| `glosario` | 57 | `Glosario` | `id` | id_empresa | creacion / modificado | none |
| `links_interes` | 314 | `LinkInteres` | `id` | id_empresa | creacion / modificado | none |
| `matriz_desempeno` | 43 | `MatrizDesempeno` | `id` | via id_matriz_nomina -> matriz_nomina.id_empresa | — / — | none |
| `matriz_jerarquizacion` | 91 | `MatrizJerarquizacion` | `id` | id_empresa | creacion / modificado | none |
| `matriz_nomina` | 315 | `MatrizNomina` | `id` | id_empresa | creacion / modificado | none |
| `matriz_resultados` | 91 | `MatrizResultado` | `id_matriz_resultado` | id_empresa | created_at / updated_at | none |
| `nivel_organizativo` | 16 | `NivelOrganizativo` | `id` | id_empresa | creacion / — | none |
| `objetivo` | 45 | `Objetivo` | `id` | via id_evaluacion_desempeno -> evaluacion_desempeno.id_matriz_nomina -> matriz_nomina.id_empresa | — / — | none |
| `paises` | 244 | `Pais` | `id` | none/global | creacion / — | none |
| `periodos` | 10 | `Periodo` | `id` | id_empresa | creacion / — | none |
| `permisos` | 100 | `Permiso` | `id_permiso` | id_usuario -> usuarios.id_empresa | created_at / updated_at | none |
| `productos_servicios` | 20 | `ProductoServicio` | `id` | id_empresa | creacion / — | none |
| `relaciones_externas` | 10 | `RelacionExterna` | `id` | id_empresa | creacion / modificado | none |
| `tarea` | 91 | `Tarea` | `id` | via id_objetivo -> objetivo.id_evaluacion_desempeno -> ... -> matriz_nomina.id_empresa | — / — | none |
| `tipo_categoria` | 2 | `TipoCategoria` | `id` | none/global | creacion / modificado | none |
| `tipo_empresa` | 3 | `TipoEmpresa` | `id` | none/global | creacion / modificado | none |
| `tipo_escala_empresarial` | 148 | `TipoEscalaEmpresarial` | `id` | none/global | creacion / modificado | none |
| `tipo_escala_trabajadores` | 4 | `TipoEscalaTrabajador` | `ID` | none/global | creacion / modificado | none |
| `tipo_frecuencia_salarial` | 6 | `TipoFrecuenciaSalarial` | `id` | none/global | creacion / modificado | none |
| `tipo_sector` | 5 | `TipoSector` | `id` | none/global | creacion / modificado | none |
| `tipo_sector_empresa` | 101 | `TipoSectorEmpresa` | `id` | id_empresa | creacion / modificado | none |
| `usuarios` | 91 | `Usuario` | `id` | id_empresa | creacion / modificado | none |
| `valoracioncargosadmon` | 323 | `ValoracionCargoAdmin` | `id` | via cargos.id_cargo -> cargos.id_empresa | creacion / modificado | none |
| `valoracioncargostaller` | 84 | `ValoracionCargoTaller` | `id` | via cargos.id_cargo -> cargos.id_empresa | creacion / modificado | none |

Notes:

- `status` is a domain flag; no `deleted_at` column exists in the keep tables. Do **not** enable Laravel `SoftDeletes` without an explicit decision.
- `empresas.id` is the tenant root. Child tables with no direct `id_empresa` use the derivation shown.
- `beneficios_nivel_organizativo` has no declared PK in the dump; `id_periodo` is nullable, so a composite PK is not valid without a nullability change. Proposed surrogate `id`.
- `tipo_escala_trabajadores` uses an uppercase `ID` primary key; preserve legacy naming only if B1-04 review approves it.
- `evaluacion_competencias.id_evaluacion_desempeno` is `varchar` while the parent id is numeric; B1-10 must resolve this before a FK.
- `usuarios` is not Laravel's `users` table; B1-06 owns auth mapping.
- No source table declares a foreign key; B1-10 proposes constraints separately.

## Needs-owner tables — 11 unresolved

| Table | Rows | Why unresolved | Action |
|---|---:|---|---|
| `archivos_subidos` | 6 | Upload metadata likely superseded by filesystem uploads; owner must confirm or archive. | await owner confirmation; no migration/model yet |
| `auditoria` | 2171 | 2,171 rows but no code path writes it; older app/external job may still use it. | await owner confirmation; no migration/model yet |
| `beneficios_calculos` | 162 | No app reference; may be superseded benefit calculation history. | await owner confirmation; no migration/model yet |
| `beneficios_niveles` | 205 | No app reference; may be superseded benefit-level history. | await owner confirmation; no migration/model yet |
| `departamentos_descripcion` | 0 | 0 rows; superseded by descripcion_cargos_admin. | await owner confirmation; no migration/model yet |
| `leyes` | 3 | 3 rows; leyesdocumentos uses documento instead; likely superseded. | await owner confirmation; no migration/model yet |
| `relaciones_externas_descripcion` | 0 | 0 rows; superseded by relaciones_externas. | await owner confirmation; no migration/model yet |
| `revision` | 0 | 0 rows; leftover. | await owner confirmation; no migration/model yet |
| `roles` | 3 | 3 rows; permissions live in permisos flags, not roles. | await owner confirmation; no migration/model yet |
| `tipo_escala_trabajadores_copy` | 4 | `_copy` table referenced by active empresa/escalas code; red flag, owner must confirm. | await owner confirmation; no migration/model yet |
| `usuarios_marketing` | 24 | 24 rows; not referenced by app; possibly separate marketing campaign. | await owner confirmation; no migration/model yet |

These tables remain visible but are **not** in the migration/model scope. They need owner decisions, and B0-11 may reveal different live contents.

## Dead / archive — 27 excluded

`cargos_10082023`, `descripcioncargosadmon`, `descripcioncargostaller`, `matriz*` backup/temp tables, `menu*` dead family, `periodo` duplicate, and similar tables are excluded per table-map. Do not delete them; archive with the source backup.

## Acceptance discrepancy

B1-04's acceptance text says “41-table or verified live-table map”. The current authoritative table map is **74 tables = 36 keep + 11 needs-owner + 27 dead**. No defined 41-table subset exists. Provisional decision:

- map the 36 keep tables now;
- keep the 11 needs-owner tables out of scope;
- do not claim 41;
- reconcile the 41-table target only after B0-14 owner sign-off and B0-10/B0-11 live inventory.

## Unresolved questions

1. Does the owner accept the 36-table provisional migration scope, or is the intended scope the 41-table target? Which 5 tables would move from needs-owner into keep?
2. Which of the 11 needs-owner tables are archive-only versus keep?
3. Should `beneficios_nivel_organizativo` receive a surrogate `id`, or should `id_periodo` become non-null for a natural key?
4. Should model classes live under `App\Infrastructure\Persistence\Models` while the current `App\Models\User` remains until B1-06?
5. Should `tipo_escala_trabajadores.ID` be normalized to lowercase `id`?
