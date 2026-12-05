# Session and permission behaviour audit

Phase 0 / B0-16 · 2026-12-02 · derived from `layouts/session.php`, `layouts/menu.php`, `login/class.crud.php`, `layouts/header.php` and every module `index.php`. Live verification against three real profiles is pending credentials (B0-01).

## Mechanism, as implemented

```
login/index.php
  └─ crud::doLogin()
       ├─ SELECT … FROM usuarios JOIN permisos JOIN empresas WHERE email = :uname AND password = :upass
       ├─ $_SESSION['user_session'] = usuarios.id
       ├─ $_SESSION['user']         = the whole joined row
       └─ $_SESSION['permisos']     = { p_flag => value } built by introspecting
                                      INFORMATION_SCHEMA.COLUMNS for `permisos`,
                                      excluding an inline list of 30 legacy column names

any module/index.php
  ├─ $seccion = 'p_…'                      ← literal per file
  ├─ include layouts/session.php
  │     ├─ cookie/gc lifetime = 7200 s (2 h)
  │     ├─ no session id regeneration
  │     ├─ if !$_SESSION['user_session'] → Location: ../login/
  │     └─ if $seccion <> '' && <> 'dashboard' && $permisos[$seccion] <> 1
  │            → Location: ../dashboard
  ├─ include layouts/header.php
  │     └─ if now >= usuarios.prueba → SweetAlert + redirect to ../layouts/logout
  └─ include layouts/menu.php (hides items whose flag <> 1)
```

## Route → permission flag

| Module | URL | Guard flag | Menu entry |
|---|---|---|---|
| `actividades` | `/actividades/` | `p_setup` | yes |
| `beneficios` | `/beneficios/` | `p_beneficios` | no (reached from another screen) |
| `cargos` | `/cargos/` | `p_cargos_adm` | yes |
| `competencias` | `/competencias/` | `p_setup` | yes |
| `dashboard` | `/dashboard/` | `dashboard` | yes |
| `departamentos` | `/departamentos/` | `p_departamentos_adm` | yes |
| `empresa` | `/empresa/` | `p_perfil_organizacion` | yes |
| `escalas` | `/escalas/` | `p_escalas` | yes |
| `evaluacion_desempeno` | `/evaluacion_desempeno/` | `p_nomina` | no (reached from another screen) |
| `frecuencias` | `/frecuencias/` | `p_setup` | yes |
| `glosario` | `/glosario/` | `p_glosario` | yes |
| `leyesdocumentos` | `/leyesdocumentos/` | `p_setup` | yes |
| `leyesdocumentos2` | `/leyesdocumentos2/` | `p_setup` | yes |
| `links` | `/links/` | `p_links` | yes |
| `matriz-beneficios` | `/matriz-beneficios/` | `p_beneficios` | yes |
| `matriz-desempeno` | `/matriz-desempeno/` | `p_nomina` | yes |
| `matriz-jerarquizacion` | `/matriz-jerarquizacion/` | `p_jerarquizacion` | yes |
| `matriz-nomina` | `/matriz-nomina/` | `p_nomina` | yes |
| `matriz-resultados` | `/matriz-resultados/` | `p_resultados` | yes |
| `nivel-empresarial` | `/nivel-empresarial/` | `p_setup` | no (reached from another screen) |
| `perfil-usuario` | `/perfil-usuario/` | `p_perfil_usuario` | yes |
| `productos-servicios` | `/productos-servicios/` | `p_setup` | yes |
| `relacion-externa` | `/relacion-externa/` | `p_setup` | yes |
| `sectores` | `/sectores/` | `p_setup` | yes |
| `usuarios` | `/usuarios/` | `p_usuarios` | yes |
| `view-glosario` | `/view-glosario/` | `p_view_glosario` | yes |
| `view-links` | `/view-links/` | `p_view_links` | yes |


Administrative and workshop variants are distinguished by the `ca` query parameter (`?ca=1` / `?ca=2`) and have **separate** flags (`p_cargos_adm` vs `p_cargos_taller`, `p_departamentos_adm`/`_taller`, `p_descripcion_*`, `p_valoracion_*`). A user can therefore see departments but not their cargos.

## Behavioural rules that must be preserved (or deliberately changed)

| # | Rule | Legacy behaviour | Recommended new behaviour |
|---|---|---|---|
| S1 | Unauthenticated access | 302 to `../login/` | 302 to `/login` (same) |
| S2 | Authorised section but flag ≠ 1 | 302 to `../dashboard` (silent) | 403 page or dashboard with a message — decide (Q: UX) |
| S3 | Unknown flag key | PHP notice, `$permisos[$seccion]` undefined → evaluates to null → redirect to dashboard | Explicit `unknown section` exception; must never silently redirect |
| S4 | Session lifetime | 7200 s hardcoded (`ini_set`) | `config('session.lifetime')` = 120 min |
| S5 | Session fixation | no `session_regenerate_id()` | regenerate on login (Laravel default) |
| S6 | Logout | destroys session, then attempts a broken audit insert | destroy + audit event (new table) |
| S7 | Trial expiry | compares `usuarios.prueba` on **every** page load in `header.php` | middleware `EnsureTrialActive`, one place |
| S8 | Trial expiry on `dashboard` | same alert, but redirect leaves the user unable to act | decide: grace read-only mode (Q5 in plan) |
| S9 | Password | reversible AES-256-CBC, hardcoded key | bcrypt/argon + rehash on login (ADR 0003) |
| S10 | Login throttling | none | 5 attempts/minute per email+IP |
| S11 | CSRF | none anywhere | Laravel default on all writes |
| S12 | Menu visibility | 22 distinct `p_*` flags checked inline | same flags via a single policy + Blade component |

## Gaps found

1. `session.php` reads `$permisos[$seccion]` **before** verifying the key exists → for any page whose `$seccion` is not a column of `permisos` (e.g. `'dashboard'` is special-cased, but `'p_setup'` is only valid because the column exists) the guard degrades silently. List of columns actually consumed: 22 of the 30 in the table.
2. `header.php` runs a `DateTime` comparison on every request and triggers a SweetAlert **after** the page has started rendering; the redirect lands on `/layouts/logout`, which is a GET that destroys the session — a prefetcher can log the user out.
3. `login/index.php` builds the session before checking `id_empresa`; the onboarding redirect (`insert-empresa`) happens afterwards, so a user without a company occupies a fully privileged session.
4. `permisos.p_departamentos` is a comma-separated string of department ids used directly in `IN (...)` clauses — an unvalidated list, and a second place where tenant scope is composed as text.

## Verification still required (needs credentials)

- [ ] Capture the menu for an administrative-only profile, a taller-only profile, and a full-access profile (three screenshots + DOM) → confirms S2/S12.
- [ ] Confirm the 2 h timeout empirically (login, idle 2 h 1 min, request a page).
- [ ] Confirm that a user with `p_cargos_taller = 1` and `p_cargos_adm = 0` cannot open `/cargos/?ca=1` by URL (expect dashboard redirect).
- [ ] Confirm the trial-expiry path with an expired `prueba` row on staging.

