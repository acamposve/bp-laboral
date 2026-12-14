# BPlaboral — Plan de migración de la UI al lenguaje visual Mantis (aprobado: Opción A, MUI pastel light)

| Campo | Valor |
|---|---|
| Estado | **Aprobado por el owner (2026-12-14) — Opción A implementada en la rama `feat/ui-mui-pastel-light-theme`; pendiente de revisión/merge del PR** |
| Fecha | 2026-12-14 |
| Versión | 0.2 |
| Referencia externa | [`codedthemes/mantis-free-react-admin-template`](https://github.com/codedthemes/mantis-free-react-admin-template) v2.2.0, licencia MIT (revisado; no versionado en este repositorio) |
| Documentos relacionados | [`constitution.md`](../../constitution.md) (A-004, A-006, UI-3, UI-4, UI-5), [`ADR 0003`](../adr/0003-frontend-react-stack.md), [`frontend/src/theme/pastelTheme.ts`](../../frontend/src/theme/pastelTheme.ts), [`TASK_BACKLOG.md`](./TASK_BACKLOG.md) |
| Alcance | Migración visual del SPA. No modifica API, dominio, autorización, tenancy, esquema ni datos. |

> **Historial de la decisión.** La versión 0.1 (2026-12-14) recomendaba la Opción B (recrear el lenguaje visual sobre Tailwind) y un modo oscuro. El owner aprobó el 2026-12-14 la **Opción A**: adoptar **Material UI** y una **única paleta pastel clara, sin modo oscuro** (A-006). Esta versión 0.2 reemplaza aquella recomendación; la decisión y sus consecuencias están en `constitution.md` (A-006) y `ADR 0003`.

---

## 1. Objetivo, alcance y no-objetivos

### 1.1 Objetivo

Sustituir el lenguaje visual "Atelier/bench" del SPA React por un lenguaje **Mantis-inspired** con la paleta pastel, adaptado a la identidad de BPlaboral:

- **MUI** (`@mui/material`, `@mui/icons-material`) con Emotion como runtime de estilos y `Public Sans` self-hosted;
- una **única paleta pastel clara** (sin tema oscuro ni preferencia de tema): superficies azuladas/off-white, bordes suaves, badges y alertas pastel, texto y controles con contraste WCAG 2.2 AA;
- layout de dashboard: drawer de navegación, header, breadcrumbs, footer, tarjetas y tablas con sombras suaves;
- UI en español, con la marca BPlaboral y sin activos, branding ni rutas de Mantis.

Aplica a **todas** las pantallas: anónimas, autenticadas, de dominio, de administración y estados de error/vacío/carga.

### 1.2 No-objetivos (explícitos)

- No cambia el backend, el contrato OpenAPI, la base de datos, las fórmulas ni las reglas de negocio.
- No cambia la autenticación, la sesión por cookie, el CSRF, la autorización, la resolución de tenant ni los guards de tenants de referencia.
- No se añaden funcionalidades ni pantallas nuevas (solo se reestilizan las existentes).
- No se copian datos demo, branding, logos, rutas ni código de Mantis.
- No se introduce un chart library (UI-5: gráficos SVG propios con alternativa en tabla).
- No se almacena sesión, tenant, credenciales ni tokens en `localStorage`/`sessionStorage` (A-004).
- No se cambia el hosting same-origin ni se añade un proceso Node en producción.
- No se toca `Legacy/`, datos reales ni se ejecuta producción/cutover (`G-EVID`, `H-03` siguen sin autorización de carga productiva).

---

## 2. Decisiones aprobadas (A-006)

| ID | Decisión | Resolución |
|---|---|---|
| **G-UI-1** | Estrategia técnica | **Opción A:** adoptar `@mui/material` **9.6.0**, `@mui/icons-material` **9.6.0**, `@emotion/react` **11.14.0** y `@emotion/styled` **11.14.1** (MIT). Mantis es inspiración visual, no una fuente de código. |
| **G-UI-2** | Licencia y trazabilidad | MUI/Emotion (MIT) y Public Sans (OFL-1.1) se consumen desde el lockfile npm; Mantis (MIT) no se vende ni se copia. Cumplimiento registrado en `ADR 0003`. |
| **G-UI-3** | Paleta y tipografía | **Una sola paleta pastel clara**; `Public Sans` self-hosted (`@fontsource/public-sans` 5.3.1, OFL-1.1); se retiran la serif de display y la estética paper/ink/clay. |
| **G-UI-4** | Modo oscuro | **No hay modo oscuro, tema oscuro ni preferencia de tema.** UI-4 queda sustituida por A-006. |
| **G-UI-5** | Alcance de la entrega | Migrar shell, pantallas anónimas, dashboard y todas las vistas de la aplicación; preservar rutas `/app/...`, sesión, CSRF, tenant, OpenAPI, seguridad y comportamiento. |
| **G-UI-6** | CSP | El CSP sigue same-origin; solo se amplía `style-src` con `'unsafe-inline'` por los estilos runtime de Emotion. `default-src`, `script-src`, `img-src`, `font-src`, `connect-src`, `form-action`, `base-uri`, `frame-ancestors` y `object-src` no cambian y no hay CDNs ni orígenes externos. |

---

## 3. Sistema visual (tema claro pastel)

La paleta vive en `frontend/src/theme/pastelTheme.ts` como tokens de proyecto (`pastelTokens`), no como valores dispersos. No existen tokens oscuros.

| Rol | Valor claro |
|---|---|
| Fondo de aplicación | `#f5f8fc` |
| Tarjeta/superficie | `#ffffff` |
| Superficie tintada | `#eef4fb` |
| Texto principal / secundario | `#1f2a37` / `#4b5a6b` |
| Borde de control (3:1) | `#74879e` |
| Primario / oscuro / pastel | `#2f6fb3` / `#245a93` / `#e6f0fb` |
| Éxito (texto sobre pastel) | `#1f5c39` sobre `#e7f4ec` |
| Advertencia | `#7a4700` sobre `#fdf3e2` |
| Error | `#8c1d18` sobre `#fbe9e7` |
| Info | `#185567` sobre `#e8f5f8` |

- **Tipografía:** `Public Sans` en pesos 400/500/600/700, auto-hospedada por `@fontsource/public-sans`; se eliminó la fuente serif de display.
- **Contraste:** `frontend/src/theme/pastelTheme.test.ts` valida pares de texto (≥ 4.5:1), botones rellenos y bordes de control (≥ 3:1), además de comprobar que el tema es solo claro y usa Public Sans.
- **Movimiento:** el tema respeta `prefers-reduced-motion` (duración de animaciones/transiciones reducida).
- **Shell:** MUI `AppBar`, `Drawer` permanente (responsive con drawer temporal), `List`/`ListItemButton` con iconos, breadcrumbs, footer, skip link, foco al titular y `aria-current` en la navegación.
- **Componentes:** `PanelCard`, `DetailList`, `Button`, `Hint`, `FieldError`, `Legend` y los `Fields` MUI (`TextField`, `SelectField`, `TextAreaField`, `CheckboxField`) sobre la API existente; tablas con `Table*` de MUI y captions/row headers preservados.

---

## 4. Arquitectura de la implementación

### 4.1 Tema y providers

- `frontend/src/theme/pastelTheme.ts`: `createTheme` con `palette.mode = "light"`, paleta pastel, tipografía Public Sans, overrides de componentes y CssBaseline.
- `frontend/src/theme/PastelThemeProvider.tsx`: `ThemeProvider` + `CssBaseline`, sin `useColorScheme` ni preferencia almacenada.
- `SessionProvider` incluye el provider de tema para que todas las pantallas (también en pruebas) compartan la misma identidad visual.
- `frontend/src/main.tsx` importa los cuatro pesos de `@fontsource/public-sans` y ya no importa tokens CSS propios.

### 4.2 Estilos y dependencias

- Se retiraron `tailwindcss` y `@tailwindcss/vite` (sin uso) y se eliminó `frontend/src/styles/tokens.css` (tema Atelier y modo oscuro).
- Se instalaron con versión exacta MUI, Emotion, iconos y Public Sans; `frontend/package-lock.json` está actualizado y `npm audit --audit-level=high` no reporta vulnerabilidades.
- `frontend/vite.config.ts` queda con `react()` como único plugin de build; el resto del contrato same-origin no cambia.

### 4.3 CSP (backend)

`src/Bplaboral.Web/Security/SecurityApplicationBuilderExtensions.cs` mantiene:

```text
default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline';
img-src 'self' data:; font-src 'self'; connect-src 'self'; form-action 'self';
frame-ancestors 'none'; base-uri 'self'; object-src 'none'
```

`style-src` es la única ampliación y existe solo para los estilos inyectados por Emotion (MUI). `Bplaboral.WebTests` verifica la directiva exacta, que `script-src` sigue siendo `'self'` sin `'unsafe-inline'`, y que no aparecen `'unsafe-eval'`, `http:`, `https:` ni wildcards.

### 4.4 Invariantes preservadas

- `openapi-fetch`, `SessionContext`, cookie `HttpOnly`, `X-CSRF-TOKEN`, claims de tenant, guards de tenants `83/0/1`, rutas `/app/...`, redirects legacy y `NavigationCatalog`.
- Gráficos SVG propios (puntuación, banda, cuartiles) con su alternativa en tabla (UI-5), recoloreados con tokens pastel.
- Cero almacenamiento de sesión/tenant en `localStorage`/`sessionStorage`; cero datos reales; mocks sintéticos (A-002).

---

## 5. Fases (estado)

| Fase | Contenido | Estado |
|---|---|---|
| **F0** | Aprobación, A-006, enmienda ADR 0003, actualización de UI-3/UI-4 | **Completado** |
| **F1** | Tema pastel, Public Sans, CssBaseline, contraste, retiro de tokens Atelier | **Completado** |
| **F2** | Shell MUI (drawer, header, breadcrumbs, footer, skip link, foco) | **Completado** |
| **F3** | Primitivas MUI y campos accesibles | **Completado** |
| **F4** | Acceso, registro, acceso denegado, 404, privacidad | **Completado** |
| **F5** | Panel, Estructura, Valoración, Bandas, Resultados (tablas, indicadores, cuartiles, SVG) | **Completado** |
| **F6** | Operaciones, nómina, beneficios, desempeño, editores y mutaciones | **Completado** |
| **F7** | Empresa, usuarios, catálogos, documentos, importaciones, onboarding, cuenta, contexto y referencia | **Completado** |
| **F8** | Limpieza de tokens/estilos, documentación y gates completos | **Completado en la rama; gates finales en el PR/CI** |

La implementación no re-puntúa tareas del backlog ni reclama aceptación de slice (`T0-15`, `T3-16`, `T4-09`, `T5-12` siguen abiertas). No se autoriza producción, carga productiva ni cutover.

---

## 6. Pruebas y aceptación

- Vitest + Testing Library: suite existente actualizada y ampliada; axe-core en las pantallas.
- Nuevo test de contraste WCAG para la paleta pastel (texto, botones, alertas y bordes).
- Nuevo test del shell (drawer + breadcrumbs) y test de seguridad de que no se inyectan scripts ni handlers inline (`script-src 'self'`).
- `npx tsc --noEmit`, `npx eslint .`, `npx vitest run`, `npx vite build`, `npm run generate:api`, `npm audit --audit-level=high`.
- Backend: `dotnet restore --locked-mode`, build Release `-warnaserror`, suite con PostgreSQL 18.6, `verify_trx_results.py`, `dotnet format --verify-no-changes`, `dotnet ef migrations has-pending-model-changes`, scanners y `git diff --check`.
- Aceptación: todas las rutas con tema pastel; sin restos de Atelier/Tailwind/modo oscuro; sin branding Mantis; español; AA; CSP y flujos de seguridad intactos; suite verde.

---

## 7. Riesgos y mitigaciones

| Riesgo | Mitigación |
|---|---|
| Estilos runtime de Emotion bloqueados por CSP | A-006 amplía solo `style-src`; el test de seguridad fija el resto de directivas. |
| Contraste del pastel insuficiente | Tonos de texto/acción más oscuros, test de contraste y axe; `#1677ff`/`#8c8c8c` no se usan para texto normal. |
| Regresión funcional por cambio de librería | No se tocan lógica/API; tests existentes; contratos accesibles preservados (labels, roles, captions, row headers). |
| Modo oscuro residual | No hay tokens, provider de color scheme ni media query oscura; test de tema solo claro. |
| Licencia/plantilla | MUI/Emotion MIT, Public Sans OFL; Mantis solo inspiración visual y no se versiona. |
| Dependencias nuevas | Versiones exactas en `package.json` y lockfile; `npm audit`; ADR 0003 actualizado. |

---

## 8. Checklist de aprobación (completado)

- [x] Opción A aprobada (MUI + Emotion, no Tailwind).
- [x] Tema pastel claro único, sin modo oscuro.
- [x] Public Sans self-hosted.
- [x] A-006 y ADR 0003 actualizados con licencias y CSP.
- [x] Migración de shell, anónimas, panel y vistas.
- [x] Tests de contraste y axe; CI pendiente en el PR.

---

## 9. Verification & Blockers

- Comandos ejecutados en la rama (2026-12-14; evidencia en el PR y en `Verification & Blockers` del reporte final):
  - `dotnet restore BPlaboral.slnx --locked-mode` — PASS
  - `dotnet build BPlaboral.slnx -c Release --no-restore -warnaserror` — PASS (0 warnings)
  - `dotnet test BPlaboral.slnx --no-build -c Release --filter "Category!=Accessibility"` con PostgreSQL 18.6 y `BPLABORAL_REQUIRE_POSTGRES=1` — PASS: **993 passed, 0 failed, 0 skipped** (244 unit, 52 harness, 205 integration, 492 web)
  - `python3 scripts/verify_trx_results.py /tmp/bplaboral-trX-final` — PASS: 993 resultados, 0 `NotExecuted`
  - `dotnet format BPlaboral.slnx --verify-no-changes --no-restore` — PASS
  - `dotnet ef migrations has-pending-model-changes` — PASS: sin cambios pendientes
  - `npx tsc --noEmit`, `npx eslint .`, `npx vitest run` (**121 tests, 12 files**), `npx vite build` — PASS (Vite avisa del chunk MUI > 500 kB; no falla)
  - `npm run generate:api` — PASS (sin drift de contrato); `npm audit --audit-level=high` — PASS (0 vulnerabilidades)
  - Playwright/axe local con seed sintético en PostgreSQL 18.6: `Passed: 2, Skipped: 0` (privacidad pública + 14 rutas autenticadas + referencia); `verify_trx_results.py` sobre su TRX — PASS
  - `python3 scripts/scan_secrets.py`, `scan_pii.py`, `test_scanners.py`, `check_table_dispositions.py`, `test_reconcile_evidence.py` — PASS; `git diff --check` — PASS
- Supuestos no verificados:
  - No se ha ejecutado la autorización de corte/carga productiva ni se ha leído `Legacy/`; el job de navegador de CI usará los secretos sintéticos del repositorio y se espera su confirmación en el PR.
- Bloqueos abiertos (ajenos a la UI):
  - `H-03` autorización de carga productiva/cutover; re-decisión `OPS-2/3/4`; `T4-02`; aceptaciones `T0-15`/`T3-16`/`T4-09`/`T5-12`. **Ninguno** bloquea el trabajo de la UI de esta rama.
