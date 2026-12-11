# ADR 0003 — Pin the React + TypeScript frontend toolchain

| Field | Value |
|---|---|
| Status | **Accepted** |
| Date | 2026-12-11 |
| Decision gate | **D-09 / UI-8 — resolved** (`constitution.md` §10, §12.6) |
| Constitution amendment | **A-004** (`constitution.md` §11) |
| Related | [ADR 0001](./0001-pin-dotnet-lts.md), [ADR 0002](./0002-sdk-11-0-100-pin.md) (pinning and upgrade rules reused here) |
| Implementation authorised | **Yes — frontend scaffolding (phase F0) with the versions below; no business behavior is approved by this ADR** |

## Context

Amendment A-004 replaces the ASP.NET Core MVC/Razor UI with a React + TypeScript single-page application served same-origin by `Bplaboral.Web`. Sign-in, registration and error pages are rebuilt in React (UI-2); the Razor UI is frozen and deleted as React screens ship (UI-6). UI-8 requires the frontend toolchain to be pinned exactly, under the same deliberate-update rules as the .NET toolchain (ADR 0001 decision 7).

The versions below were resolved on 2026-12-11 from the public npm registry (`npm view <package> version` and `peerDependencies`), the Node.js release index (`https://nodejs.org/dist/index.json`) and the NuGet flat container. The latest release of a package was **not** chosen when its peer ranges conflict with another pinned package; each such case is recorded in *Compatibility constraints*.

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

No chart library is added (UI-5: project-owned SVG charts). No component library, CSS-in-JS, state-management library or icon font is added; each would need a new reviewed decision.

### 3. Build, styling and types (`devDependencies`)

| Package | Version |
|---|---|
| `typescript` | `5.9.3` |
| `vite` | `8.4.2` |
| `@vitejs/plugin-react` | `6.3.1` |
| `tailwindcss` | `4.3.5` |
| `@tailwindcss/vite` | `4.3.5` |
| `@types/react` | `19.3.3` |
| `@types/react-dom` | `19.3.0` |
| `@types/node` | `26.6.12` |
| `openapi-typescript` | `7.13.0` (generates the TypeScript types from the OpenAPI document) |

Fonts are added during the design-token work as self-hosted, openly licensed packages (UI-3/§6); each one is pinned exactly when added, under rule 7 below.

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
5. **A major update** of React, React Router, TypeScript, Vite, Tailwind, Vitest, ESLint or Node, and **any new runtime dependency**, requires an amendment to this ADR (or a new ADR) with owner approval.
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

Peer ranges verified: `@vitejs/plugin-react@6.3.1` needs `vite ^8.0.0`; `@tailwindcss/vite@4.3.5` accepts `vite ^8`; `vitest@5.1.2` accepts `vite ^8.0.0` and Node `>=26.0.0`; `react-router@8.5.4` needs React `>=19.2.7` and Node `>=22.22.0`; `msw@3.0.10` needs Node `>=22.12.0`; `@testing-library/react@16.3.3` accepts React 19 and `@testing-library/dom ^10`.

## Consequences

- **Positive:** a single, reproducible frontend toolchain with the same fail-closed behavior as the .NET pins; one Playwright stack; production stays a single .NET App Service with no Node runtime.
- **Positive:** accessibility linting (`jsx-a11y`) and component-level axe checks are available from the first screen.
- **Negative:** TypeScript and ESLint are one major behind their newest releases until `typescript-eslint`, `openapi-typescript` and `eslint-plugin-jsx-a11y` support the newer majors; that upgrade is an amendment to this ADR.
- **Negative:** contributors and CI must install Node `26.15.0` exactly; the current local `26.13.0` fails `engine-strict`.
- **Not changed:** .NET SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`, EF Core/Npgsql/Aspire versions, and every A-002/A-003/A-004 rule.
- **Not authorised:** production access or deployment, any CDN or third-party runtime host, use of the Atelier template's code or assets (UI-3), or any change to formulas, tenancy or authorization.

## Alternatives considered

| Alternative | Why it is not accepted |
|---|---|
| Use the newest release of every package | TypeScript 7 and ESLint 10 break the peer ranges of `typescript-eslint`, `openapi-typescript` and `eslint-plugin-jsx-a11y`. |
| pnpm or Yarn | An extra tool to pin and audit with no material benefit for one frontend project. |
| `@playwright/test` for end-to-end tests | Two Playwright stacks and two browser downloads; loses the existing TRX "no skip" enforcement. |
| React Router framework mode / SSR | Needs a Node server in production, contrary to A-004 rule 1. |
| A component or chart library | Adds runtime surface and possible CSP conflicts (UI-5); can be proposed later with evidence. |

## Evidence

Resolved on 2026-12-11 in `C:\projects\bp-laboral` (read-only queries; no package was installed and no project data was sent):

- `node --version` → `v26.13.0` (local; below the pin); `npm --version` → `11.20.0`
- Node.js release index → `v26.15.0`, `lts: Lithium`, `security: true`, bundled `npm 11.21.3`
- `npm view <package> version` for each package listed above, and `npm view <package>@<version> peerDependencies engines` for the compatibility checks recorded in *Compatibility constraints*
- NuGet flat container → `Microsoft.AspNetCore.OpenApi` `10.0.15`/`10.0.16` available; `Aspire.Hosting.JavaScript` `17.0.1` available

Not yet verified (F0 acceptance): `npm ci`, `vite build`, `vitest run`, `eslint`, `tsc --noEmit`, the OpenAPI type generation and the Aspire dev-server integration have not been executed with these versions.

## Compliance and non-goals

- **No secrets or PII:** this ADR contains no credentials, tokens, connection strings, personal records or row data.
- **No schema, data or formula decision.**
- **No production action:** no deployment, credential use or cutover is authorised.
- **No functional change:** no application code was modified by this ADR.

## Change log

| Date | Change |
|---|---|
| 2026-12-11 | Initial pins (UI-8). |
