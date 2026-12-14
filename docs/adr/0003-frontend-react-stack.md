# ADR 0003 — Pin the React + TypeScript frontend toolchain

| Field | Value |
|---|---|
| Status | **Accepted; amended 2026-12-14 by A-006** |
| Date | 2026-12-11; amended 2026-12-14 |
| Decision gate | **D-09 / UI-8 — resolved** (`constitution.md` §10, §12.6); UI-3 and UI-4 amended by A-006 |
| Constitution amendment | **A-004; A-006 recorded in §11** |
| Related | [ADR 0001](./0001-pin-dotnet-lts.md), [ADR 0002](./0002-sdk-11-0-100-pin.md) (pinning and upgrade rules reused here) |
| Implementation authorised | **Yes — frontend scaffolding (phase F0) with the versions below; no business behavior is approved by this ADR** |

## Context

Amendment A-004 replaces the ASP.NET Core MVC/Razor UI with a React + TypeScript single-page application served same-origin by `Bplaboral.Web`. Sign-in, registration and error pages are rebuilt in React (UI-2); the Razor UI is frozen and deleted as React screens ship (UI-6). UI-8 requires the frontend toolchain to be pinned exactly, under the same deliberate-update rules as the .NET toolchain (ADR 0001 decision 7).

The versions below were resolved on 2026-12-11 from the public npm registry (`npm view <package> version` and `peerDependencies`), the Node.js release index (`https://nodejs.org/dist/index.json`) and the NuGet flat container. The latest release of a package was **not** chosen when its peer ranges conflict with another pinned package; each such case is recorded in *Compatibility constraints*.

On 2026-12-14 the owner approved **A-006**: the MIT-licensed Material UI component library and Emotion runtime replace the Tailwind styling layer, the UI moves to a single pastel light theme (no dark mode), and UI-3/UI-4 are amended accordingly. The implementing package pins and license compliance are recorded in the amendment section below.

## Decision

### 1. Runtime and package manager

| Tool | Pinned version | Notes |
|---|---|---|
| Node.js | **`26.15.0`** (LTS "Lithium", security release of 2026-12-07) | Recorded in `frontend/.nvmrc` and `package.json` `engines.node` = `26.15.0`. Build and CI only: **no Node process in production** (A-004 rule 1). The local machine currently has `26.13.0` and must be updated. |
| npm | **`11.21.3`** (bundled with Node 26.15.0) | `package.json` `packageManager` = `npm@11.21.3`; `engines.npm` = `11.21.3`. No pnpm/yarn, so no extra tool to install or audit. |

`frontend/.npmrc` contains only `save-exact=true` and `engine-strict=true`. It must never hold a registry token or any credential.

### 2. Application dependencies (`dependencies`)

| Package | Version |
|---|---|
| `react` | `19.3.1` |
| `react-dom` | `19.3.1` |
| `react-router` | `8.5.4` (declarative/data router in the browser; **no** framework mode, SSR or Node server) |
| `openapi-fetch` | `0.17.0` (typed client over `fetch`; adds the `X-CSRF-TOKEN` header in one middleware) |
| `@mui/material` | `9.6.0` (MIT; the approved component library, A-006) |
| `@mui/icons-material` | `9.6.0` (MIT; approved icon set, A-006) |
| `@emotion/react` | `11.14.0` (MIT; MUI styling runtime, A-006) |
| `@emotion/styled` | `11.14.1` (MIT; MUI styled engine, A-006) |
| `@fontsource/public-sans` | `5.3.1` (OFL-1.1; self-hosted Public Sans, A-006) |

No chart library is added (UI-5: project-owned SVG charts). MUI (`@mui/material`, `@mui/icons-material`) and its Emotion runtime are the approved component/CSS-in-JS stack under A-006; no other component library, CSS-in-JS, state-management library or icon font is added without a new reviewed decision.

### 3. Build, styling and types (`devDependencies`)

| Package | Version |
|---|---|
| `typescript` | `5.9.3` |
| `vite` | `8.4.2` |
| `@vitejs/plugin-react` | `6.3.1` |
| `@types/react` | `19.3.3` |
| `@types/react-dom` | `19.3.0` |
| `@types/node` | `26.6.12` |
| `openapi-typescript` | `7.13.0` (generates the TypeScript types from the OpenAPI document) |

`tailwindcss` and `@tailwindcss/vite` were removed on 2026-12-14 by A-006; `frontend/vite.config.ts` no longer registers a styling plugin. The self-hosted Public Sans font is pinned as `@fontsource/public-sans` `5.3.1` (OFL-1.1, A-006). Any additional font is added as a self-hosted, openly licensed package (UI-3/§6) and pinned exactly under rule 7 below.

### 4. Quality and tests (`devDependencies`)

| Package | Version |
|---|---|
| `vitest` | `5.1.2` |
| `@vitest/coverage-v8` | `5.1.2` |
| `jsdom` | `31.2.0` |
| `@testing-library/react` | `16.3.3` |
| `@testing-library/dom` | `10.4.2` |
| `@testing-library/user-event` | `14.6.15` |
| `@testing-library/jest-dom` | `8.0.0` |
| `msw` | `3.0.10` (synthetic API mocks only, A-002) |
| `axe-core` | `4.14.1` (component-level accessibility assertions through a small project helper) |
| `eslint` | `9.39.5` |
| `@eslint/js` | `9.39.5` |
| `typescript-eslint` | `8.75.0` |
| `eslint-plugin-react-hooks` | `7.1.1` |
| `eslint-plugin-jsx-a11y` | `6.10.2` |
| `globals` | `17.15.0` |
| `prettier` | `3.10.2` |

### 5. Browser and end-to-end tests stay in .NET

End-to-end flows and authenticated axe scans run in the existing .NET test projects with the versions already pinned in `Directory.Packages.props`: `Microsoft.Playwright` `1.65.2` and `Deque.AxeCore.Playwright` `4.14.0`. No `@playwright/test` package is added. This keeps one Playwright stack and one browser download, and lets `scripts/verify_trx_results.py` keep enforcing "no skipped tests" on TRX output.

### 6. .NET packages added for the SPA (Central Package Management)

| Package | Version | Purpose |
|---|---|---|
| `Microsoft.AspNetCore.OpenApi` | `10.0.15` | OpenAPI document for `/api/v1` (the contract, A-004 rule 2). Matches runtime `10.0.15`; `10.0.16` exists but would move the band ahead of the runtime pin. |
| `Aspire.Hosting.JavaScript` | `17.0.1` | Development-only orchestration of the Vite dev server from `Bplaboral.AppHost`; matches the pinned Aspire `17.0.1`. |

Both go into `Directory.Packages.props` with a locked restore. Their API surface and build behavior are verified in F0 before any further work depends on them.

### 7. Pinning and upgrade rules

1. **Exact versions only** in `package.json`: no `^`, `~`, ranges, tags or preview builds.
2. **`frontend/package-lock.json` is committed**; CI installs with `npm ci` and fails if the lock file is missing or out of date.
3. **Fail closed:** a Node or npm version other than the pinned one fails the install (`engine-strict=true`) and CI (`actions/setup-node` with `node-version-file: frontend/.nvmrc`).
4. **Patch and minor updates** of a package within its pinned major may go through a normal reviewed change with an updated lock file, the vulnerability gate and full CI; they are recorded in this ADR's change log.
5. **A major update** of React, React Router, TypeScript, Vite, Vitest, ESLint, Node, MUI or Emotion, and **any new runtime dependency** beyond those approved by A-006, requires an amendment to this ADR (or a new ADR) with owner approval.
6. **Vulnerability gate:** `npm audit --audit-level=high` (registry metadata only, no project data sent) joins `scripts/check_vulnerabilities.py` in CI; a high or critical advisory fails the build.
7. **Supply-chain hygiene:** install scripts of new packages are reviewed before they are added; no package is loaded from a CDN at runtime (same-origin CSP, A-004 rule 3).

### Compatibility constraints (why a newer release was not chosen)

| Package | Newest seen | Pinned | Reason |
|---|---|---|---|
| `typescript` | `7.0.2` | `5.9.3` | `typescript-eslint@8.75.0` requires `typescript >=4.8.4 <6.1.0`; `openapi-typescript@7.13.0` requires `typescript ^5.x`; `msw@3.0.10` requires `>=5.9`. `5.9.3` is the newest version that satisfies all three. |
| `eslint` | `10.16.0` | `9.39.5` | `eslint-plugin-jsx-a11y@6.10.2` declares `eslint` only up to `^9`. Accessibility linting takes priority over the ESLint major. |
| `vitest-axe` | `0.1.0` | not used | Last published 2025-01; replaced by direct use of `axe-core` through a small helper. |
| `@playwright/test` | `1.66.0` | not used | Browser tests stay on the pinned .NET Playwright `1.65.2` (decision 5). |
| `Microsoft.AspNetCore.OpenApi` | `10.0.16` | `10.0.15` | Kept on the runtime patch pinned by ADR 0001/0002. |

Peer ranges verified: `@vitejs/plugin-react@6.3.1` needs `vite ^8.0.0`; `@mui/material@9.6.0` accepts React `^17.0.0 || ^18.0.0 || ^19.0.0` and requires `@emotion/react ^11.5.0` / `@emotion/styled ^11.3.0`; `@mui/icons-material@9.6.0` requires `@mui/material ^9.6.0`; `vitest@5.1.2` accepts `vite ^8.0.0` and Node `>=26.0.0`; `react-router@8.5.4` needs React `>=19.2.7` and Node `>=22.22.0`; `msw@3.0.10` needs Node `>=22.12.0`; `@testing-library/react@16.3.3` accepts React 19 and `@testing-library/dom ^10`.

## Amendment 2026-12-14 — MUI pastel light UI (A-006)

| Field | Value |
|---|---|
| Authority | Product owner (Alex Campos Velazquez), approval in session 2026-12-14 |
| Constitution | **A-006** (`constitution.md` §11); UI-3 and UI-4 amended in §12.6 |
| Approved runtime packages | `@mui/material` **9.6.0**, `@mui/icons-material` **9.6.0**, `@emotion/react` **11.14.0**, `@emotion/styled` **11.14.1** |
| Approved font package | `@fontsource/public-sans` **5.3.1** (self-hosted, no CDN) |
| Removed dependency | `tailwindcss` and `@tailwindcss/vite` (no longer used or registered in Vite) |
| Theme scope | **Single pastel light theme; no dark theme, no customizer** (UI-4 amended) |
| CSP | `style-src 'self' 'unsafe-inline'` solely for Emotion runtime styles; every other directive stays same-origin (see A-006) |
| Template use | Mantis Free React Admin Template (**MIT**, CodedThemes) is visual inspiration only: no code, markup, assets, demo data, branding, logos or routes are copied |

### License compliance

| Component | Pinned version | License | Use |
|---|---|---|---|
| `@mui/material` | 9.6.0 | MIT | Component library |
| `@mui/icons-material` | 9.6.0 | MIT | Icons |
| `@emotion/react` | 11.14.0 | MIT | Styling runtime required by MUI |
| `@emotion/styled` | 11.14.1 | MIT | Styled engine required by MUI |
| `@fontsource/public-sans` | 5.3.1 | SIL Open Font License 1.1 | Self-hosted Public Sans font files |
| Mantis Free React Admin Template | 2.2.0 (reviewed, not vendored) | MIT | Visual reference only; no template source, assets, demo data, branding or routes copied |

The packages remain consumed through the committed npm lockfile; their license notices are shipped inside the installed package directories and are not edited or stripped. `npm audit --audit-level=high` reports **0 vulnerabilities** for this dependency set. This amendment records the license basis for the approved MUI/Emotion/font additions and does not authorize any other third-party template code, asset, CDN or font host.

### Security boundary

The backend CSP remains same-origin. The only change is the `style-src` source list: Emotion injects `<style>` elements and MUI emits style attributes that the former `style-src 'self'` would block. `script-src`, `default-src`, `img-src`, `font-src`, `connect-src`, `form-action`, `base-uri`, `frame-ancestors` and `object-src` are unchanged and contain no external origins. `Bplaboral.WebTests` asserts the exact directive split, the absence of `'unsafe-inline'` in `script-src`, and the absence of `unsafe-eval`, `http:`, `https:` and wildcard sources.

## Consequences

- **Positive:** a single, reproducible frontend toolchain with the same fail-closed behavior as the .NET pins; one Playwright stack; production stays a single .NET App Service with no Node runtime.
- **Positive:** accessibility linting (`jsx-a11y`) and component-level axe checks are available from the first screen.
- **Negative:** TypeScript and ESLint are one major behind their newest releases until `typescript-eslint`, `openapi-typescript` and `eslint-plugin-jsx-a11y` support the newer majors; that upgrade is an amendment to this ADR.
- **Negative:** contributors and CI must install Node `26.15.0` exactly; the current local `26.13.0` fails `engine-strict`.
- **Not changed:** .NET SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`, EF Core/Npgsql/Aspire versions, and every A-002/A-003/A-004 rule.
- **Not authorised:** production access or deployment, any CDN or third-party runtime host, use of Mantis template code, markup or assets (UI-3; visual reference only), or any change to formulas, tenancy or authorization.
- **A-006 consequences:** MUI/Emotion add runtime styling and a component stack; `style-src` is widened only for Emotion (A-006), the app is light-only by owner decision, and Tailwind is no longer part of the toolchain.

## Alternatives considered

| Alternative | Why it is not accepted |
|---|---|
| Use the newest release of every package | TypeScript 7 and ESLint 10 break the peer ranges of `typescript-eslint`, `openapi-typescript` and `eslint-plugin-jsx-a11y`. |
| pnpm or Yarn | An extra tool to pin and audit with no material benefit for one frontend project. |
| `@playwright/test` for end-to-end tests | Two Playwright stacks and two browser downloads; loses the existing TRX "no skip" enforcement. |
| React Router framework mode / SSR | Needs a Node server in production, contrary to A-004 rule 1. |
| A chart library | Adds runtime surface and possible CSP conflicts (UI-5); can be proposed later with evidence. The MUI component library is separately approved by A-006. |

## Evidence

Resolved on 2026-12-11 in `C:\projects\bp-laboral` (read-only queries; no package was installed and no project data was sent):

- `node --version` → `v26.13.0` (local; below the pin); `npm --version` → `11.20.0`
- Node.js release index → `v26.15.0`, `lts: Lithium`, `security: true`, bundled `npm 11.21.3`
- `npm view <package> version` for each package listed above, and `npm view <package>@<version> peerDependencies engines` for the compatibility checks recorded in *Compatibility constraints*
- NuGet flat container → `Microsoft.AspNetCore.OpenApi` `10.0.15`/`10.0.16` available; `Aspire.Hosting.JavaScript` `17.0.1` available

Amendment 2026-12-14 (A-006) evidence from the public npm registry and the installed lockfile:

- `npm view` / installed `package.json` licenses: `@mui/material` 9.6.0 (MIT), `@mui/icons-material` 9.6.0 (MIT), `@emotion/react` 11.14.0 (MIT), `@emotion/styled` 11.14.1 (MIT), `@fontsource/public-sans` 5.3.1 (OFL-1.1)
- `npm audit --audit-level=high` → 0 vulnerabilities after installing the approved pins; `npm ci` installs from the committed lockfile
- Test evidence for the UI migration is recorded in the PR and `Verification & Blockers` of the change set; no package or project data left the local environment.

Not yet verified (F0 acceptance): `npm ci`, `vite build`, `vitest run`, `eslint`, `tsc --noEmit`, the OpenAPI type generation and the Aspire dev-server integration have not been executed with these versions.

## Compliance and non-goals

- **No secrets or PII:** this ADR contains no credentials, tokens, connection strings, personal records or row data.
- **No schema, data or formula decision.**
- **No production action:** no deployment, credential use or cutover is authorised.
- **No functional change:** no business rule, API contract, schema or authorization was changed; the A-006 UI migration is presentation-only.

## Change log

| Date | Change |
|---|---|
| 2026-12-11 | Initial pins (UI-8). |
| 2026-12-14 | A-006 amendment: approve MUI 9.6.0 + Emotion + icons + self-hosted Public Sans; remove Tailwind; record license compliance and the style-src-only CSP exception; light-only pastel theme and UI-3/UI-4 updates. |
