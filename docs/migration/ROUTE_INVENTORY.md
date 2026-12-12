# Legacy Route Inventory Contract (T0-12 Preparation)

| Field | Value |
|---|---|
| Status | **Approved baseline (T0-12-ROUTES-001) — implemented and tested** |
| Date | 2026-12-05 |
| Scope | Legacy HTTP route entrypoints observed in `Legacy/app`, `layouts/menu.php`, `layouts/menu2.php`, and the `menu*` table URLs |
| Target-route status | **Approved baseline 2026-12-06 (T0-12-ROUTES-001); 18 routes with explicit D-06/D-07 or tenant 0/83 dependencies remain policy-deferred. F10 (2026-12-12): every Razor target was repointed to its terminal `/app` route because UI-6 is complete — no redirect names a deleted screen** |
| Related | `MIGRATION_PLAN.md` §2.8 and Appendix E; `TASK_BACKLOG.md` T0-12 |
| Approval | **T0-12-ROUTES-001** — Alex Campos Velazquez, 2026-12-06; inventory SHA `8decf40ca3e4793cde6f0921c18132aad36d3575` |
| Changes authorised | None to source, schema, `.NET` projects, or production |

> **Approved baseline.** Alex Campos Velazquez approved the 100-row inventory, redirect codes, query rules, and Not Migrated policy on 2026-12-06 as **T0-12-ROUTES-001**. Routes with explicit `D-06`/`D-07` dependencies remain policy-deferred and answer 404 until those decisions close. No route was omitted, merged, or invented.

> **UI-6 remap (A-004/UI-6, approved 2026-12-11; applied with the Razor retirement).** Constitution §8 requires every retired Razor screen to redirect to its React route and the legacy PHP URLs to be remapped in the catalogue. The *proposed target* cells of the 24 rows whose target was a live Razor screen now point at the terminal React route `/app/...` (R-006, R-047…R-054, R-056, R-057, R-061, R-062, R-067, R-074…R-078, R-081, R-088…R-090, R-098). `Id`, `Kind`, `StatusCode`, query handling and approval status are unchanged, and no row was added, merged or removed. `Direct` rows are unimplemented data endpoints (501) that will become `/api/v1` endpoints, so they are not affected. The old-to-new UI mapping, its single-hop invariant and its tests live in `ReactRouteRedirects` (`src/Bplaboral.Web/Routing/ReactRouteRedirects.cs`) and `ReactRouteRedirectTests`, with one commented row per retired controller action.

> **Zero PII/secrets.** This document lists only paths, query/action names, table/module identifiers, and security notes. It contains no real user rows, names, documents, salaries, passwords, keys, or connection strings.

## Scope and method

- **Route entrypoints:** PHP files that render or accept HTTP requests: module `index.php`, `save.php`, `data.php`, `datos_grafica.php`, `datos_indicadores.php`, `importar.php`, `matriz.php`, `percentiles.php`, `indicadores.php`, description/valuation forms, auth/company/user/catalog screens, and root/session/logout scripts.
- **Menu sources:** hardcoded hrefs in `layouts/menu.php`; DB-driven URLs in `layouts/menu2.php` via `menu`, `menu_sub`, `menu_sub_level_2`, `menu_sub_level_3`. Stale menu URLs with no file are listed as `Not Migrated (TBD)`.
- **Excluded as non-routes:** `*/class.crud.php` (classes), `layouts/*` includes (`header`, `footer`, `menu`, `menu2`, `menuempty`, `session`, `class.menu`, `dbconexion_pdo`), `tools/functions.php`, and `login/assets/css/class.crud.php` (duplicate class). Static assets under `assets/` are not inventoried; `uploads/` is inventoried as a security-sensitive legacy path.
- **This is an observed catalogue, not a claim that every legacy route works.** Some menu URLs have no matching file; some save endpoints duplicate or shadow others. These are marked `Not Migrated (TBD)` or flagged for owner resolution.
- **Auth notes are legacy observations**, not target authorization design. The target must enforce server-side policies, tenant scope, antiforgery, validation, and output encoding.
- **Redirect codes** are proposals only. `301` is used only for the stale `leyes-documentos` alias; all other redirects are `302` to avoid caching a provisional decision. The owner may change any code.

## Summary

| Metric | Count |
|---|---:|
| Route entries catalogued | 100 |
| `Direct` target proposals | 24 |
| `Redirect` proposals | 64 |
| `Not Migrated (TBD)` | 12 |
| Routes with `301` proposal | 1 |
| Routes with `302` proposal | 63 |
| Static/legacy paths inventoried | 3 |
| Target routes approved | **100** |
| Policy-deferred routes (D-06/D-07 or tenant 0/83) | **18** |

Counts are derived from the table below; they are provisional and do not authorize implementation. The 100 entries comprise 92 HTTP route files (including `layouts/logout`), 3 static/upload paths, and 5 stale menu variants/aliases.

## Route inventory

| ID | Legacy path and query/action variants | Target area / slice | Proposed target route or disposition | Redirect type | Query-string / action handling | Auth / tenant notes | Approval status |
|---|---|---|---|---|---|---|---|

| R-001 | `/` (Legacy/app/index.php) | S0 Foundation | Redirect → `/app/sesion` | 302 | None; drop unknown query parameters | Public; legacy redirects to login | **Approved — T0-12-ROUTES-001** |
| R-002 | `/login/` | S1 Auth | Redirect → `/app/sesion` | 302 | None; POST body `email`, `password` becomes form body | Public; add throttling, lockout, status check, session rotation | **Approved — T0-12-ROUTES-001** |
| R-003 | `/registration/` | S1 Auth | Redirect → `/app/registro` | 302 | None; POST body becomes form body | Public; trial/registration policy blocked by D-07 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-004 | `/layouts/logout` | S1 Auth | Redirect → `/app/sesion` (the SPA signs out with `POST /api/v1/auth/sign-out`) | 302 | None; target should be POST + antiforgery | Session required; legacy logout is GET | **Approved — T0-12-ROUTES-001** |
| R-005 | `/destroy_session.php` | S1 Auth | Redirect → `/app/sesion` (the SPA signs out with `POST /api/v1/auth/sign-out`) | 302 | None | Session required; legacy direct session destruction | **Approved — T0-12-ROUTES-001** |
| R-006 | `/dashboard/` | S1 Company | Redirect → `/app/panel` | 302 | None | Session required; tenant from session `id_empresa` | **Approved — T0-12-ROUTES-001** |
| R-007 | `/insert-empresa/` | S1 Company | Redirect → `/empresa/registro` | 302 | None; preserve only safe return target if approved | Session required; tenant `0`/unassigned onboarding, D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-008 | `/insert-empresa/saveempresa.php` (POST) | S1 Company | Redirect → `/empresa/registro` (POST target) | 302 after POST | Form body only; reject GET; drop flash query flags | Session + tenant `0`; target must be transactional and CSRF-protected | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-009 | `/insert-empresa/save.php` (POST) | S1 Company | Not Migrated (TBD) | N/A | Legacy duplicate/older signature; do not preserve GET fallback | Session; superseded by `saveempresa.php`; resolve duplicate before migration | **Approved — T0-12-ROUTES-001** |
| R-010 | `/empresa/` | S1 Company | Redirect → `/app/empresa` | 302 | None | Session + `p_perfil_organizacion`; tenant from session | **Approved — T0-12-ROUTES-001** |
| R-011 | `/empresa/save.php` (POST) | S1 Company | Redirect → `/app/empresa` (POST target) | 302 after POST | Form body only; reject GET; drop flash query flags | Session + `p_perfiles`; tenant-scoped update required | **Approved — T0-12-ROUTES-001** |
| R-012 | `/usuarios/` | S1 Users | Redirect → `/app/administracion` | 302 | None | Session + `p_usuarios`; tenant-scoped list | **Approved — T0-12-ROUTES-001** |
| R-013 | `/usuarios/save.php` (POST) | S1 Users | Redirect → `/app/administracion` (POST target) | 302 after POST | Form body only; `id` as path/body; reject `deleteid` GET | Session + `p_usuarios`; legacy IDOR/no tenant predicate must be fixed | **Approved — T0-12-ROUTES-001** |
| R-014 | `/usuarios/data_permisos.php` (POST `id`) | S1 Users | Direct → `/app/administracion` (partial/JSON; the React administration screen is the destination and per-user permission editing does not exist because permissions are policy-derived, T1-08) | N/A — direct target | `id` in body; validate integer/tenant; no arbitrary column selection | Session + `p_usuarios`; return only authorized permission data | **Approved — T0-12-ROUTES-001** |
| R-015 | `/perfil-usuario/` | S1 Users | Redirect → `/app/cuenta` | 302 | None | Session required; self-service tenant scope | **Approved — T0-12-ROUTES-001** |
| R-016 | `/perfil-usuario/save.php` (POST) | S1 Users | Redirect → `/app/cuenta` (the POST form is retired: the React screen calls `PUT /api/v1/account/email`) | 302 after POST | Form body only; reject GET | Session; no cross-tenant user ID accepted | **Approved — T0-12-ROUTES-001** |
| R-017 | `/actividades/` | S1 Catalogs | Redirect → `/catalogos/actividades` | 302 | None | Session + `p_setup`; shared `83` or tenant query | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-018 | `/actividades/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/actividades` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup`; shared-catalog mutation policy D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-019 | `/sectores/` | S1 Catalogs | Redirect → `/catalogos/sectores` | 302 | None | Session + `p_setup`; shared `83` or tenant query | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-020 | `/sectores/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/sectores` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup`; shared-catalog mutation policy D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-021 | `/productos-servicios/` | S1 Catalogs | Redirect → `/catalogos/productos-servicios` | 302 | None | Session + `p_setup`; shared `83` or tenant query | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-022 | `/productos-servicios/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/productos-servicios` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup`; shared-catalog mutation policy D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-023 | `/frecuencias/` | S1 Catalogs | Redirect → `/catalogos/frecuencias` | 302 | None | Session + `p_setup` | **Approved — T0-12-ROUTES-001** |
| R-024 | `/frecuencias/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/frecuencias` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup` | **Approved — T0-12-ROUTES-001** |
| R-025 | `/nivel-empresarial/` | S1 Catalogs | Redirect → `/catalogos/niveles-empresariales` | 302 | None | Session + `p_setup` | **Approved — T0-12-ROUTES-001** |
| R-026 | `/nivel-empresarial/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/niveles-empresariales` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup` | **Approved — T0-12-ROUTES-001** |
| R-027 | `/relacion-externa/` | S1 Catalogs | Redirect → `/catalogos/relaciones-externas` | 302 | None | Session + `p_setup`; tenant-scoped | **Approved — T0-12-ROUTES-001** |
| R-028 | `/relacion-externa/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/relaciones-externas` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_setup`; tenant-scoped | **Approved — T0-12-ROUTES-001** |
| R-029 | `/glosario/` | S1 Catalogs | Redirect → `/app/catalogos` | 302 | None | Session + `p_glosario`; shared `83` or tenant query | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-030 | `/glosario/save.php` (POST) | S1 Catalogs | Redirect → `/app/catalogos` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_glosario`; shared-catalog mutation D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-031 | `/links/` | S1 Catalogs | Redirect → `/catalogos/links` | 302 | None | Session + `p_links`; tenant `0` and `83` data split | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-032 | `/links/save.php` (POST) | S1 Catalogs | Redirect → `/catalogos/links` (POST target) | 302 after POST | Form body only; drop flash flags | Session + `p_links`; tenant `0`/`83` policy D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-033 | `/leyesdocumentos/` | S1 Documents | Redirect → `/app/documentos` | 302 | None | Session + `p_setup`/`p_documentos`; tenant-scoped document list | **Approved — T0-12-ROUTES-001** |
| R-034 | `/leyesdocumentos/save.php` (POST multipart) | S1 Documents | Redirect → `/app/documentos` (POST target) | 302 after POST | Multipart body only; reject GET; no client filename trust | Session + `p_setup`; upload target outside web root, randomized names | **Approved — T0-12-ROUTES-001** |
| R-035 | `/leyesdocumentos2/` | S1 Documents | Not Migrated (TBD) | N/A | Duplicate module; do not preserve as a separate catalog | Session + `p_setup`; duplicate of `leyesdocumentos` | **Approved — T0-12-ROUTES-001** |
| R-036 | `/leyesdocumentos2/save.php` (POST multipart) | S1 Documents | Not Migrated (TBD) | N/A | Duplicate upload path; no redirect compatibility | Session + `p_setup`; duplicate/unsafe upload path | **Approved — T0-12-ROUTES-001** |
| R-037 | `/view-glosario/` | S1 Catalogs | Redirect → `/app/catalogos` | 302 | None | Session + `p_view_glosario`; read-only shared/tenant view | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-038 | `/view-glosario/save.php` (POST) | S1 Catalogs | Not Migrated (TBD) | N/A | Legacy read-only view has a save endpoint; disposition TBD | Session + `p_view_glosario`; do not expose write unless owner approves | **Approved — T0-12-ROUTES-001** |
| R-039 | `/view-links/` | S1 Catalogs | Redirect → `/catalogos/links/ver` | 302 | None | Session + `p_view_links`; read-only shared/tenant view | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-040 | `/view-links/save.php` (POST) | S1 Catalogs | Not Migrated (TBD) | N/A | Legacy read-only view has a save endpoint; disposition TBD | Session + `p_view_links`; do not expose write unless owner approves | **Approved — T0-12-ROUTES-001** |
| R-041 | `/uploads/<legacy path>` (static) | S0/S1 Security | Not Migrated (TBD) | N/A | Do not preserve raw path; if retained, target `/archivos/{id}` with authorized file ID only | Legacy public web root; no auth; target must be outside web root with tenant authorization | **Approved — T0-12-ROUTES-001** |
| R-042 | `/departamentos/` (`ca=1` or `ca=2`) | S2 Departments | Redirect → `/organizacion/departamentos?categoria=administrativo` or `=taller` | 302 | Map `ca=1` to `categoria=administrativo`; `ca=2` to `categoria=taller`; reject other values; drop flash flags | Session + `p_departamentos_adm`/`p_departamentos_taller`; tenant from session | **Approved — T0-12-ROUTES-001** |
| R-043 | `/departamentos/save.php` (POST; `add`, `update`, `deleteid`, `ca`) | S2 Departments | Redirect → `/organizacion/departamentos` (POST target) | 302 after POST | Form body; `ca` maps to category; reject destructive `deleteid` GET; require POST + antiforgery | Session + generic `p_departamentos`; target specific admin/workshop policy and tenant scope | **Approved — T0-12-ROUTES-001** |
| R-044 | `/escalas/` | S2 Scales | Redirect → `/organizacion/escalas` | 302 | None | Session + `p_escalas`; company/category scale scope | **Approved — T0-12-ROUTES-001** |
| R-045 | `/escalas/save.php` (POST) | S2 Scales | Not Migrated (TBD) | N/A | Legacy copy-paste calls department methods; do not preserve | Session + `p_escalas`; broken/duplicate endpoint | **Approved — T0-12-ROUTES-001** |
| R-046 | `/escalas/saveesacalas.php` (POST) | S2 Scales | Redirect → `/organizacion/escalas` (POST target) | 302 after POST | Form body `escala_administrativo`, `escala_planta`; no query | Session + `p_escalas`; target validates scales and re-grade policy D-03 | **Approved — T0-12-ROUTES-001** |
| R-047 | `/cargos/` (`ca=1` or `ca=2`; `new`, `des`, `val`) | S2 Jobs | Redirect → `/app/estructura` with `categoria=administrativo` or `taller`; the React screen is terminal, so the action is recorded but does not extend the path | 302 | Map `ca` to category; record `new`/`des`/`val` without appending a path segment; drop unknown flags | Session + `p_cargos_adm`/`p_cargos_taller`, `p_descripcion_*`, `p_valoracion_*`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-048 | `/cargos/save.php` (POST) | S2 Jobs | Redirect → `/app/estructura` (POST target) | 302 after POST | Form body only; reject GET; drop flash flags | Session + generic `p_cargos`; target validates category/tenant/uniqueness | **Approved — T0-12-ROUTES-001** |
| R-049 | `/cargos/descripcion-cargo-administrativo.php?id&nombre&cargo&departamento&empresa` | S2 Descriptions | Redirect → `/app/estructura?categoria=administrativo` | 302 | Validate `id` (reject missing/non-positive) but do not forward it: the React screen lists the jobs; drop display-only `nombre`, `cargo`, `departamento`, `empresa` | Session + `p_descripcion_adm`; tenant/category scope | **Approved — T0-12-ROUTES-001** |
| R-050 | `/cargos/descripcion-cargo-taller.php?id&nombre&cargo&departamento&empresa` | S2 Descriptions | Redirect → `/app/estructura?categoria=taller` | 302 | Validate `id` (reject missing/non-positive) but do not forward it; drop display-only metadata | Session + `p_descripcion_taller`; tenant/category scope | **Approved — T0-12-ROUTES-001** |
| R-051 | `/cargos/savedescripcion.php` (POST) | S2 Descriptions | Redirect → `/app/estructura` (POST target) | 302 after POST | Form body only; `id` in path/body; reject GET | Session + generic `p_descripcion`; target specific policy and tenant scope | **Approved — T0-12-ROUTES-001** |
| R-052 | `/cargos/savedescripciontaller.php` (POST) | S2 Descriptions | Redirect → `/app/estructura` (POST target) | 302 after POST | Form body only; `id` in path/body; reject GET | Session + generic `p_descripcion`; target specific policy and tenant scope | **Approved — T0-12-ROUTES-001** |
| R-053 | `/cargos/valoracion-adm.php?idc&ca` | S2 Valuation | Redirect → `/app/valoracion?categoria=administrativo` | 302 | Validate `idc` (reject missing/non-positive) but do not forward it; map `ca=1`; reject missing/other category | Session + `p_valoracion_adm`; tenant/category scope; score server-computed | **Approved — T0-12-ROUTES-001** |
| R-054 | `/cargos/valoracion-taller.php?idc&ca` | S2 Valuation | Redirect → `/app/valoracion?categoria=taller` | 302 | Validate `idc` (reject missing/non-positive) but do not forward it; map `ca=2`; reject missing/other category | Session + `p_valoracion_taller`; tenant/category scope; score server-computed | **Approved — T0-12-ROUTES-001** |
| R-055 | `/cargos/buscar_grado.php?adm` or `?taller` (POST `puntaje`) | S2 Valuation | Direct → `/organizacion/cargos/valoracion/grado?categoria=administrativo` or `=taller` | N/A — direct target | Do not trust client `puntaje`; target recomputes or validates score; preserve only validated integer input | Session + `p_cargos`; tenant/category scope | **Approved — T0-12-ROUTES-001** |
| R-056 | `/matriz-nomina/` (`ca=1`) | S3 Payroll | Redirect → `/app/operaciones` | 302 | None; map `ca` only if approved | Session + `p_nomina`; payroll PII and tenant scope | **Approved — T0-12-ROUTES-001** |
| R-057 | `/matriz-nomina/save.php` (POST; `add`, `update`, `deleteid`) | S3 Payroll | Redirect → `/app/operaciones` (POST target) | 302 after POST | Form body only; reject `deleteid` GET; require POST + antiforgery | Session + `p_nomina`; payroll write must be single-writer and tenant-scoped | **Approved — T0-12-ROUTES-001** |
| R-058 | `/matriz-nomina/importar.php` (POST `data` JSON) | S3 Payroll | Direct → `/compensacion/nomina/importar` (POST) | N/A — direct target | JSON body becomes structured DTO; reject query-based import; validate each row | Session + `p_nomina`; staging/quarantine; no PII in logs | **Approved — T0-12-ROUTES-001** |
| R-059 | `/matriz-nomina/data.php` (GET/POST filters) | S3 Payroll | Direct → `/compensacion/nomina/datos` (JSON/partial) | N/A — direct target | Preserve documented category/department/date filters only; reject unknown params; tenant-scoped | Session + `p_nomina`; no cross-tenant data | **Approved — T0-12-ROUTES-001** |
| R-060 | `/matriz-nomina/datos_grafica.php` | S3 Payroll | Direct → `/compensacion/nomina/grafica` (JSON/partial) | N/A — direct target | Preserve documented chart filters only; reject unknown params | Session + `p_nomina`; tenant/department scope | **Approved — T0-12-ROUTES-001** |
| R-061 | `/matriz-jerarquizacion/` | S3 Bands | Redirect → `/app/bandas` | 302 | None | Session + `p_jerarquizacion`; tenant/category scope | **Approved — T0-12-ROUTES-001** |
| R-062 | `/matriz-jerarquizacion/save.php` (POST; `btn-banda`, `gca`, `gasig`, `add`, `update`, `deleteid`) | S3 Bands | Redirect → `/app/bandas` (POST target) | 302 after POST | Form body only; `ca`/`asig` mapped to approved values; reject destructive GET; drop flash flags | Session + `p_jerarquizacion`; band formula D-04 | **Approved — T0-12-ROUTES-001** |
| R-063 | `/matriz-jerarquizacion/matriz.php` | S3 Bands | Direct → `/compensacion/bandas/matriz` | N/A — direct target | Preserve approved category/assignment filters only | Session + `p_jerarquizacion`; tenant/category scope | **Approved — T0-12-ROUTES-001** |
| R-064 | `/matriz-jerarquizacion/data.php` | S3 Bands | Direct → `/compensacion/bandas/datos` | N/A — direct target | Preserve approved filters only; reject unknown params | Session + `p_jerarquizacion`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-065 | `/matriz-jerarquizacion/datos_grafica.php` | S3 Bands | Direct → `/compensacion/bandas/grafica` | N/A — direct target | Preserve approved chart filters only | Session + `p_jerarquizacion`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-066 | `/matriz-jerarquizacion/datos_indicadores.php` | S3 Bands | Direct → `/compensacion/bandas/indicadores` | N/A — direct target | Preserve approved filters only | Session + `p_jerarquizacion`; D-04 formulas | **Approved — T0-12-ROUTES-001** |
| R-067 | `/matriz-resultados/` (`ca=1`, `as=1`, `g`) | S3 Results | Redirect → `/app/resultados` | 302 | Map `ca` to category; map `as=1` to approved assignment view; preserve `g` as grade filter only if approved; drop flash flags | Session + `p_resultados`; tenant/department scope | **Approved — T0-12-ROUTES-001** |
| R-068 | `/matriz-resultados/matriz.php` | S3 Results | Direct → `/compensacion/resultados/matriz` | N/A — direct target | Preserve approved category/grade/assignment filters only | Session + `p_resultados`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-069 | `/matriz-resultados/percentiles.php` | S3 Results | Direct → `/compensacion/resultados/percentiles` | N/A — direct target | Preserve approved filters only; label semantics blocked by D-04 | Session + `p_resultados`; do not call it a statistical percentile until approved | **Approved — T0-12-ROUTES-001** |
| R-070 | `/matriz-resultados/indicadores.php` | S3 Results | Direct → `/compensacion/resultados/indicadores` | N/A — direct target | Preserve approved filters only | Session + `p_resultados`; indicator definitions D-04 | **Approved — T0-12-ROUTES-001** |
| R-071 | `/matriz-resultados/data.php` | S3 Results | Direct → `/compensacion/resultados/datos` | N/A — direct target | Preserve approved filters only; reject unknown params | Session + `p_resultados`; tenant/department scope | **Approved — T0-12-ROUTES-001** |
| R-072 | `/matriz-resultados/datos_grafica.php` | S3 Results | Direct → `/compensacion/resultados/grafica` | N/A — direct target | Preserve approved chart filters only | Session + `p_resultados`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-073 | `/matriz-resultados/datos_indicadores.php` | S3 Results | Direct → `/compensacion/resultados/indicadores/datos` | N/A — direct target | Preserve approved filters only | Session + `p_resultados`; D-04 formulas | **Approved — T0-12-ROUTES-001** |
| R-074 | `/matriz-resultados/save.php` (POST) | S3 Results | Redirect → `/app/resultados` (POST target) | 302 after POST | Form body only; reject GET | Session + `p_resultados`; do not persist unapproved formulas | **Approved — T0-12-ROUTES-001** |
| R-075 | `/beneficios/` | S4 Benefits | Redirect → `/app/beneficios` | 302 | None | Session + `p_beneficios`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-076 | `/beneficios/save.php` (POST) | S4 Benefits | Redirect → `/app/beneficios` (POST target) | 302 after POST | Form body only; reject GET; drop flash flags | Session + `p_beneficios`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-077 | `/matriz-beneficios/` | S4 Benefits | Redirect → `/app/beneficios` | 302 | None | Session + `p_beneficios`; period/level scope | **Approved — T0-12-ROUTES-001** |
| R-078 | `/matriz-beneficios/save.php` (POST) | S4 Benefits | Redirect → `/app/beneficios` (POST target) | 302 after POST | Form body only; reject GET; `periodo` validated as integer/tenant period | Session + `p_beneficios`; benefit formula D-04 and old/new model D-01/D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-079 | `/competencias/` | S5 Competencies | Redirect → `/desempeno/competencias` | 302 | None | Session + `p_setup`; shared `83` or tenant query | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-080 | `/competencias/save.php` (POST) | S5 Competencies | Redirect → `/desempeno/competencias` (POST target) | 302 after POST | Form body only; reject GET; drop flash flags | Session + `p_setup`; shared-catalog mutation D-06 | **Approved — T0-12-ROUTES-001 (policy deferred)** |
| R-081 | `/evaluacion_desempeno/` | S5 Performance | Redirect → `/app/desempeno` | 302 | None | Session + legacy `p_nomina`; target dedicated performance policy | **Approved — T0-12-ROUTES-001** |
| R-082 | `/evaluacion_desempeno/evaluacion.php` | S5 Performance | Direct → `/desempeno/evaluaciones/{id}/objetivos` | N/A — direct target | Preserve validated evaluation ID; reject arbitrary `id_matriz_nomina` unless authorized | Session + `p_setup`; payroll/worker linkage; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-083 | `/evaluacion_desempeno/competencias.php` | S5 Performance | Direct → `/desempeno/evaluaciones/{id}/competencias` | N/A — direct target | Preserve validated evaluation ID and approved filters | Session + `p_setup`; competency weights/categories D-04 | **Approved — T0-12-ROUTES-001** |
| R-084 | `/evaluacion_desempeno/tareas.php` (`ca`) | S5 Performance | Direct → `/desempeno/evaluaciones/{id}/tareas` | N/A — direct target | Map `ca` to category only if approved; preserve validated task/objective IDs | Session + `p_setup`; task/revision history | **Approved — T0-12-ROUTES-001** |
| R-085 | `/evaluacion_desempeno/data.php` | S5 Performance | Direct → `/desempeno/evaluaciones/datos` | N/A — direct target | Preserve approved filters only; reject unknown params | Session + legacy `p_nomina`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-086 | `/evaluacion_desempeno/datos_grafica.php` | S5 Performance | Direct → `/desempeno/evaluaciones/grafica` | N/A — direct target | Preserve approved chart filters only | Session + legacy `p_nomina`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-087 | `/evaluacion_desempeno/importar.php` (POST `data` JSON) | S5 Performance | Direct → `/desempeno/evaluaciones/importar` (POST) | N/A — direct target | JSON body becomes structured DTO; no query import | Session + legacy `p_nomina`; staging/quarantine | **Approved — T0-12-ROUTES-001** |
| R-088 | `/evaluacion_desempeno/save.php` (POST; add/delete/edit/finalize) | S5 Performance | Redirect → `/app/desempeno` (POST target) | 302 after POST | Form body only; reject GET; require POST + antiforgery; ignore client-computed totals | Session + `p_setup`; scoring D-04 | **Approved — T0-12-ROUTES-001** |
| R-089 | `/matriz-desempeno/` (`ca=1`) | S5 Performance | Redirect → `/app/desempeno` | 302 | Map `ca` only if approved; drop flash flags | Session + legacy `p_nomina`; target dedicated performance policy | **Approved — T0-12-ROUTES-001** |
| R-090 | `/matriz-desempeno/save.php` (POST) | S5 Performance | Redirect → `/app/desempeno` (POST target) | 302 after POST | Form body only; reject GET; no raw SQL string construction | Session + legacy `p_nomina`; salary-increase approval D-04 | **Approved — T0-12-ROUTES-001** |
| R-091 | `/matriz-desempeno/data.php` | S5 Performance | Direct → `/desempeno/matriz/datos` | N/A — direct target | Preserve approved filters only | Session + legacy `p_nomina`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-092 | `/matriz-desempeno/datos_grafica.php` | S5 Performance | Direct → `/desempeno/matriz/grafica` | N/A — direct target | Preserve approved chart filters only | Session + legacy `p_nomina`; tenant scope | **Approved — T0-12-ROUTES-001** |
| R-093 | `/matriz-desempeno/importar.php` (POST `data` JSON) | S5 Performance | Direct → `/desempeno/matriz/importar` (POST) | N/A — direct target | JSON body becomes structured DTO; no query import | Session + legacy `p_nomina`; staging/quarantine | **Approved — T0-12-ROUTES-001** |
| R-094 | `../importar-datos` (menu DB only; no file) | Legacy/Not Migrated | Not Migrated (TBD) | N/A | Stale menu URL; no route handler | Menu data artifact; do not expose | **Approved — T0-12-ROUTES-001** |
| R-095 | `../moneda` (menu DB only; no file) | Legacy/Not Migrated | Not Migrated (TBD) | N/A | Stale menu URL; no route handler | Menu data artifact; do not expose | **Approved — T0-12-ROUTES-001** |
| R-096 | `../tutorial` (menu DB only; no file) | Legacy/Not Migrated | Not Migrated (TBD) | N/A | Stale menu URL; no route handler | Menu data artifact; do not expose | **Approved — T0-12-ROUTES-001** |
| R-097 | `../leyes-documentos` (menu DB only; file is `leyesdocumentos`) | S1 Documents | Redirect → `/app/documentos` | 301 | No query; alias only | Menu alias; target route provisional | **Approved — T0-12-ROUTES-001** |
| R-098 | `../matriz-resultados?ca=1` (no `as`) | S3 Results | Redirect → `/app/resultados` | 302 | Map `ca`; default `as` must be owner-approved; drop unknown params | Session + `p_resultados`; provisional default | **Approved — T0-12-ROUTES-001** |
| R-099 | `/down/formato.xlsx` (static) | S0/Static | Not Migrated (TBD) | N/A | Static file; no query handling | No auth in legacy; do not serve from web root if retained | **Approved — T0-12-ROUTES-001** |
| R-100 | `/escalas/leyesdocumentos2.zip` (static) | S0/Static | Not Migrated (TBD) | N/A | Static archive; no query handling | No auth in legacy; archive integrity/retention decision required | **Approved — T0-12-ROUTES-001** |

## Query-string handling rules (proposal)

1. Map `ca=1` to `categoria=administrativo`; map `ca=2` to `categoria=taller`; reject other values. Do not expose `ca` as the target API.
2. Map `new`/`des`/`val` to path segments (`nuevo`, `descripcion`, `valoracion`); do not carry them as unvalidated query flags.
3. Preserve only approved filters (`g`, `as`, department/period/date filters); validate types and tenant ownership; reject or ignore unknown parameters explicitly.
4. Drop legacy flash/action flags (`inserted`, `edited`, `failure`, `failureSameDpto`, `failureedited`, `ban`, `failureban`, `deleteid`) from target URLs; use POST/Redirect/GET and server-side flash state.
5. Convert destructive `deleteid` GET usage to POST with antiforgery and authorization; legacy GET may redirect to the list with a 302 but must not mutate state.
6. Do not trust client-computed values (`puntaje`) or arbitrary IDs; recompute or validate server-side and enforce tenant/category scope.
7. No target route may accept a client filename or raw path; uploads use authorized file IDs.

## Auth and tenant notes legend

- **Public:** login, registration, root redirect.
- **Session:** requires an authenticated session; tenant from the legacy session `id_empresa`.
- **`p_*`:** legacy section flag observed in `$seccion`; target policy must be explicit and server-enforced.
- **Shared `83`:** legacy query uses `id_empresa = 83 OR tenant`; target visibility/mutation is blocked by D-06.
- **Tenant `0`:** unassigned/exceptional data; target handling is blocked by D-06.
- **Unscoped/IDOR:** legacy endpoint accepts object IDs without a tenant predicate; target must add tenant authorization and tests.
- **Public upload path:** legacy serves files under the web root; target must store outside the web root with randomized names and authorization.

## Retired Razor screens mapped to React routes (F4–F10)

The 100 approved rows above are the legacy→new contract and are unchanged in count. The Razor screens built during Slice 1 were themselves retired as their React replacements shipped (constitution §8, A-004/UI-6). `ReactRouteRedirects` holds the old→new map with a permanent redirect per retired route, and the rows whose target was an old Razor screen were repointed to the React route in a single hop. The React destinations referenced by that map are: `/app/panel`, `/app/estructura`, `/app/valoracion`, `/app/bandas`, `/app/resultados`, `/app/operaciones`, `/app/beneficios`, `/app/desempeno`, `/app/empresa`, `/app/empresa/onboarding`, `/app/administracion`, `/app/catalogos`, `/app/catalogos/enlaces`, `/app/catalogos/glosario`, `/app/documentos`, `/app/importaciones` and `/app/cuenta`. A retired screen never appears as a redirect target, and no row points at another redirect. F10 completed the retirement, so the map also answers the last Razor screens — `/cuenta/iniciar-sesion` → `/app/sesion`, `/cuenta/registro` → `/app/registro`, `/cuenta/acceso-denegado` → `/app/acceso-denegado`, `/cuenta/perfil` → `/app/cuenta`, `/admin/referencia` → `/app/referencia` and `/Home/Privacy` → `/app/privacidad` — and those destinations are part of the React route set: `/app/sesion`, `/app/registro`, `/app/acceso-denegado`, `/app/cuenta`, `/app/referencia` and `/app/privacidad`.

## Open route decisions (owner + T0-12)

| Decision | Why it matters | Current status |
|---|---|---|
| Approve final target routes and redirect codes | Caching and bookmarks depend on codes | **Approved — T0-12-ROUTES-001** |
| Decide whether `leyesdocumentos2`, `view-*-save`, and old description endpoints are retired | Duplicate/read-only modules have write endpoints and no clear owner | **Deferred — 404 in T0-12; no legacy fallback** |
| Decide stale menu URLs (`importar-datos`, `moneda`, `tutorial`, `leyes-documentos`) | Menu DB contains URLs with no matching file | **Resolved — Not Migrated 404 / R-097 301 alias** |
| Approve query mappings (`ca`, `as`, `g`, department/period filters) | Query semantics differ by module and some labels are unapproved | **Approved — rules 1–7; deferred values are dropped** |
| Approve upload compatibility | Legacy uploads are web-root served and unauthenticated | **Deferred — 404; no public exposure** |

## Verification and limitations

- Route inventory is static: derived from files and menu data, not from crawling a running legacy instance.
- No legacy route was exercised; no HTTP response, redirect, or auth behavior was observed live.
- No route was tested with a real user, tenant, or production data.
- The inventory does not assess whether each legacy endpoint is currently reachable or functional.
