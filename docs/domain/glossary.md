# Domain glossary

Phase 0 / B0-44 · 2026-12-02 · Spanish is the product language; legacy identifiers are kept verbatim in the middle column so code and UI stay traceable.

**Companion:** [`invariants.md`](invariants.md) — provisional valuation/calculation invariants (B0-45 draft).

## Tenancy and identity

| Stable term | Legacy identifier | Table | Meaning |
|---|---|---|---|
| Company / tenant | `id_empresa`, `empresas` | `empresas` | A client organisation. The tenant key on every business row. Currently 91 rows. |
| Catalog company | `id_empresa = 83` (hardcoded) | `empresas` | Not a customer: the platform's shared reference catalog, visible to every tenant in 6 modules. Must become a first-class concept (ADR 0002). |
| User | `usuarios` | `usuarios` | Belongs to one company (`id_empresa`); onboarding (`insert-empresa`) runs when it is empty. |
| Permission flags | `permisos.p_*` | `permisos` | 30 boolean-ish `char(1)` columns per user; 22 are enforced by pages and menu. Not roles. |
| Department scope | `permisos.p_departamentos` | `permisos` | Comma-separated department ids that limit what a user can see; applied on top of tenant scope. |
| Trial | `usuarios.prueba` | `usuarios` | Date after which the account is logged out with a purchase prompt (see `layouts/header.php`). |

## Job architecture

| Stable term | Legacy identifier | Table | Meaning |
|---|---|---|---|
| Department | `departamentos` | `departamentos` | Organisational unit (gerencia, unidad, VP…). Split into administrative vs workshop (`ca=1`/`ca=2`). |
| Position / job | `cargos` | `cargos` | A role within a department; has `grado`, `puntaje`, `categoria` (1 = administrative, 2 = workshop). |
| Job description | `descripcion_cargos_admin`, `descripcion_cargos_taller` | same | Structured description (purpose, functions, responsibilities) per job. The largest forms in the app. |
| Job valuation | `valoracioncargosadmon`, `valoracioncargostaller` | same | Point-based scoring of a job across compensable factors. |
| Valuation factor | `educacion`, `experiencia`, `problemas`, `supervision`, `financiera`, `maquinarias`, `contactos`, `decisiones`, `informacion`, `esfuerzo`, `mental`, `sensorial`, `ambiental`, `riesgo` | `valoracion*` | The 14 administrative / 12 workshop scored dimensions; each contributes points to the unweighted sum. |
| Acreditación flag | `acreditacion` | `valoracion*` | Boolean `char(1)` (`0`/`1`): education credited by work experience (form radio `999`). Not a scored factor; it does not enter `puntaje`. |
| Grade | `grado` | `cargos`, `tipo_escala_empresarial` | Position on the salary scale, derived from the valuation points and the company's scale at save time; the stored copy can be stale. |
| Score | `puntaje` | `cargos`, `valoracion*` | Total valuation points. Stored twice (`cargos.puntaje` and `valoracion*.puntaje`); the copies do not always agree. |
| Category | `categoria` (1/2) | `cargos`, `departamentos` | The administrative vs workshop split — the single most duplicated dimension in the code. |
| Salary scale | `tipo_escala_empresarial`, `tipo_escala_trabajadores` | same | Grade→range table chosen per company (`empresas.id_escala_administrativo`, `id_escala_planta`). |

## Compensation analysis

| Stable term | Legacy identifier | Table | Meaning |
|---|---|---|---|
| Payroll matrix | `matriz_nomina` | `matriz_nomina` | One row per employee/position: base salary, monthly income, annual package, plus job/department links. The input to every other matrix. |
| Base salary | `sueldo_base` | `matriz_nomina` | Monthly base before variable pay. |
| Monthly income | `sueldomensual` | `matriz_nomina` | Total monthly compensation. |
| Annual package | `paqueteanual` | `matriz_nomina` | Annualised cost of the position; the denominator for percentiles. |
| Salary band | `minimo`, `medio`, `maximo` | `matriz_jerarquizacion` | The band per grade, computed from real salaries; used to place positions. |
| Hierarchisation | `matriz_jerarquizacion` | same | Grade-ordered matrix that produces the bands. |
| Percentile | `percentiles` | computed | Distribution of annual packages into <25, 25–50, 50–75, >75 buckets. |
| Indicator | `indicadores` | computed | Salaries vs sales, salaries vs budget, with regression line. |
| Benefits matrix | `matriz_beneficios` | `beneficios`, `beneficios_nivel_organizativo`, `calculos_beneficios` | Socioeconomic benefits per level/person, their cost, and comparison with budget. |
| Period | `periodos` | `periodos` | Evaluation/benefit period (10 rows). `periodo` (singular) is a dead duplicate. |

## Performance evaluation

| Stable term | Legacy identifier | Table | Meaning |
|---|---|---|---|
| Performance matrix | `matriz_desempeno` | `matriz_desempeno` | Links employees to an evaluation cycle. |
| Evaluation | `evaluacion_desempeno` | `evaluacion_desempeno` | Per-worker evaluation instance; nearly empty (1 row) in the snapshot. |
| Competency | `competencias` | `competencias` | Scored behavioural/technical competency; also a catalog module. |
| Competency evaluation | `evaluacion_competencias` | `evaluacion_competencias` | Scores per competency per evaluation. |
| Task | `tarea` | `tarea` | Weighted task within an evaluation (`_fecha`, `_comentario` columns are the injection site in audit V1). |
| Objective | `objetivo` | `objetivo` | Weighted goal (`peso`) within an evaluation. |

## Catalogs

| Stable term | Legacy identifier | Table | Meaning |
|---|---|---|---|
| Economic activity | `tipo_sector_empresa` | same | Activity classification shown in the Setup menu ("Actividad Económica"). |
| Sector | `tipo_sector` | same | Primary/secondary/tertiary… classification. |
| Product/service | `productos_servicios` | same | What the company sells. |
| External relation | `relaciones_externas` | same | Third parties a position interacts with. |
| Salary increase frequency | `tipo_frecuencia_salarial` | same | How often salaries are reviewed. |
| Link of interest | `links_interes` | same | Curated external links. |
| Glossary entry | `glosario` | same | Term + definition shown to end users. |
| Law / document | `documento` | same | Uploaded PDFs (20 labour-law documents). |
| Organisational level | `nivel_organizativo` | same | Level types used by the benefits matrix (VP, gerencia…). |

## Terms that differ between UI and code (watch for these in the port)

| UI label | Code identifier | Note |
|---|---|---|
| "Planta – Taller – Fábrica" | `taller`, `ca=2`, `categoria=2` | Workshop track |
| "Administrativos" | `adm`, `ca=1`, `categoria=1` | Administrative track |
| "Puestos/Cargos" | `cargos` | One word in code, two in UI |
| "Perfil de Organización" | `empresa` | The company profile screen |
| "Leyes y Documentos" | `leyesdocumentos`, `leyesdocumentos2`, `documento` | Two modules, one table |
| "Matriz de Nómina" | `matriz_nomina` | "Nómina" here means payroll roster, not a payment run |

## Open terminology questions (to confirm with product, feed B0-45)

1. Is "grado" always derived from "puntaje", or can it be set manually? Both columns exist on `cargos`.
2. Does "sueldomensual" include benefits, or only cash? The annual package math suggests cash only.
3. Are competencies per company or per catalog (company 83)?
4. Is `beneficios_nivel_organizativo` a per-period or per-company configuration? It is currently unreferenced.
