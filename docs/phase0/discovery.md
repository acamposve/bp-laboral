# Personas and key workflows (draft)

Phase 0 / B0-20 + B0-21 · 2026-12-02 · derived from the permission model (`docs/phase0/permission-audit.md`), the module inventory, and the two-track design of the product (`?ca=1` administrative / `?ca=2` workshop).
**Status:** draft — needs product-owner validation before B0-22 (visual direction).

## Why these three

The legacy app does not model roles, it models **flags**. But the flag combinations cluster into three real jobs, confirmed by how the menu is grouped: `Setup` + `Cargos` + `Matrices` (analyst), the workshop half of the same (plant), and `Usuarios` + `Perfil de Organización` (company administrator).

## P1 — Compensation analyst (administrative track)

| | |
|---|---|
| **Context** | HR generalist in a 200–2,000-employee company; desktop, Excel-fluent |
| **Goal** | Produce a defensible salary structure: descriptions → points → bands → comparison with budget |
| **Typical session** | 1–3 h, in bursts around review cycles |
| **Frequency** | Weekly during a project, monthly afterwards |
| **Permissions** | `p_setup`, `p_departamentos_adm`, `p_cargos_adm`, `p_descripcion_adm`, `p_valoracion_adm`, `p_escalas`, `p_nomina`, `p_jerarquizacion`, `p_resultados`, `p_beneficios` |
| **Needs** | Bulk import/export (Excel), printable descriptions, numbers that reconcile, visible calculation basis |
| **Friction today** | 3,700-line description form, no validation feedback, matrices that fail silently when a row lacks a score |
| **Success looks like** | "I can re-run the whole cycle next quarter without asking for help." |

## P2 — Plant / workshop supervisor (taller track)

| | |
|---|---|
| **Context** | Technical supervisor entering the same data for mechanics, electricians, carpenters; often a tablet on the floor |
| **Goal** | Keep workshop descriptions and valuations current without HR intermediation |
| **Permissions** | `p_departamentos_taller`, `p_cargos_taller`, `p_descripcion_taller`, `p_valoracion_taller` |
| **Needs** | Large tap targets, short forms, save-and-resume, no jargon, works on a 10" screen |
| **Friction today** | Identical desktop form as the administrative track; long scrolling; loses data on validation error |
| **Success looks like** | "I finished a description in one sitting, on the tablet." |

## P3 — Company administrator (RH director)

| | |
|---|---|
| **Context** | Owns the account; configures users and permissions; reviews results with direction |
| **Goal** | Control access, keep company data current, present outcomes |
| **Permissions** | All or most flags; `p_usuarios`, `p_perfil_organizacion`, `p_perfil_usuario`, `p_view_*` |
| **Needs** | Clear permission editor (30 flags is a lot), company profile, read-only shareable views, mobile review |
| **Friction today** | Permission editor is a raw flag table; no explanation of what each flag unlocks; trial expiry logs the user out abruptly |
| **Success looks like** | "I gave the new analyst exactly the access she needs in two minutes." |

## W1 — First login and onboarding

| Step | Actor | System behaviour | Notes |
|---|---|---|---|
| 1 | P3 | Login with email + password | legacy: AES compare; new: bridge + rehash |
| 2 | — | If `id_empresa` empty → `/insert-empresa` wizard | 4 steps: company, size/scale, currency, contact |
| 3 | — | Create the `permisos` row with defaults | currently done at registration, not onboarding |
| 4 | P3 | Land on dashboard (3-slide product intro) | to be redesigned: task-oriented home, not marketing |

**Decision points:** company scale (determines the salary scale), currency (VES/USD), number of workers (grade range).
**Expected result:** a tenant with a company profile and one administrator who can invite users.

## W2 — Configure the catalogs

| Step | Actor | System behaviour |
|---|---|---|
| 1 | P1 | Open Setup → competency / activity / sector / product / relation / frequency |
| 2 | P1 | Create, edit, deactivate entries (name uniqueness enforced) |

**Decision:** are catalog rows shared (company 83) or tenant-owned? Both exist today — the UI must show which is which.
**Expected result:** all lookup data needed by descriptions and valuation exists.

## W3 — Describe a job

| Step | Actor | System behaviour |
|---|---|---|
| 1 | P1/P2 | Choose department, then job |
| 2 | P1/P2 | Fill purpose, functions, responsibilities, competencies, external relations |
| 3 | — | Save (currently 2 endpoints: `savedescripcion.php` / `savedescripciontaller.php`) |
| 4 | P1 | Print/export the description |

**Decision points:** which administrative/workshop template; whether competency selection is required.
**Expected result:** a complete description record that can be printed and later valuated.
**Risk:** this is the largest form in the product; the redesign must add sectioning, autosave, and per-section validation.

## W4 — Value the job by points

| Step | Actor | System behaviour |
|---|---|---|
| 1 | P1 | Open valuation for a job (37 fields across 15 factors) |
| 2 | P1 | Score education, experience, problem-solving, supervision, financial, machinery, contacts, decisions, information, effort, mental/sensorial/environmental, risk, accreditation |
| 3 | — | Sum → `puntaje`; derive/assign `grado` |
| 4 | P1 | Save; the job becomes available to the payroll matrix |

**Decision points:** grade is derived from points *and* editable (both columns exist) — must be resolved (glossary Q1).
**Expected result:** every job has a score and a grade.
**Risk:** rounding and NULL handling are undocumented; golden masters (B0-25) are the contract.

## W5 — Review the matrices

| Step | Actor | System behaviour |
|---|---|---|
| 1 | P1/P3 | Payroll matrix: enter/import salary data for all jobs |
| 2 | — | Hierarchisation: compute bands per grade from real salaries |
| 3 | — | Results: place each salary in its band; percentiles; indicators vs sales/budget |
| 4 | — | Benefits: cost per level/person vs budget |
| 5 | P1 | Export/print for direction |

**Decision points:** which period; whether to include the shared catalog; what to do with jobs missing a score (today they break the charts silently).
**Expected result:** a review pack that explains where each job sits and what it costs.

## Cross-cutting observations for the redesign

1. **The `ca=1` / `ca=2` split is invisible in the UI** — users discover it through the menu. The redesign should make "Administrative / Workshop" an explicit context switch with a persistent indicator.
2. **Permission flags need human labels.** 30 flags → the admin UI must group them by module and explain the effect, otherwise P3 will over-grant.
3. **Long forms need structure:** sections, progress, autosave, per-section validation, and a clear "what's missing" summary before save.
4. **Numbers need provenance.** Every matrix figure should link to the rows that produced it (P1's trust requirement, and also the fastest way to debug parity).
