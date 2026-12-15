# BPlaboral Migration Constitution

**Purpose:** Binding engineering guidance for migrating BPlaboral from the legacy PHP/MySQL application to .NET and PostgreSQL.
**Updated:** 2026-12-11
**Architecture choices confirmed by the product owner:** ASP.NET Core as JSON API and same-origin host for a React + TypeScript single-page application (amendment A-004; the Razor UI is not maintained and is removed as React screens ship); Aspire-orchestrated modular monolith.
**Target framework:** `net10.0` (compiled with .NET SDK `11.0.100`, runtime `10.0.15`) — pinned in `global.json` and recorded in ADR 0001 as amended by ADR 0002. Pin the exact SDK/runtime and update them deliberately; changing the target framework still requires an explicit ADR and constitution amendment.

This constitution guides implementation agents, including DeepSeek harness. It does not claim that migration work is complete or that production behavior has been verified.

## 1. Mission and scope

Migrate the existing Spanish-language HR, job architecture, compensation, benefits, and performance application into a maintainable .NET application backed by PostgreSQL. Preserve the business meaning, data, authorization, and observable calculation behavior while delivering a complete responsive UI modernization; do not copy the legacy AdminLTE presentation.

Migration is incremental. Replace functionality in tested vertical slices and retain the legacy application as a controlled fallback until each slice is accepted. Do not start a big-bang rewrite or production cutover.

The current Laravel project under `platform/` is a Phase 0 scaffold for an earlier target decision. The .NET solution is the target from this point forward. Do not silently delete or repurpose the Laravel scaffold, legacy source, dumps, archives, or evidence; keep changes scoped to the requested work.

## 2. Technology and architecture

- Target framework `net10.0`, built with the pinned .NET SDK `11.0.100` and running on runtime `10.0.15`. The SDK and runtime are pinned in `global.json` and in project configuration; the owner decision is recorded in ADR 0001 (as amended by ADR 0002). Do not infer or select a concrete framework version autonomously. Any target-framework bump requires an explicit ADR and constitution amendment. Pin SDK and package versions and update them deliberately.
- The user interface is a React + TypeScript single-page application (amendment A-004), built from `frontend/` and served **same-origin** by `Bplaboral.Web` as static assets; production runs no Node process. `Bplaboral.Web` is the backend-for-frontend: it hosts the SPA, exposes the versioned JSON API under `/api/v1`, and keeps authentication, authorization, antiforgery and tenant resolution on the server. API controllers are thin adapters over `Bplaboral.Application` use cases; the SPA holds no business rule, calculation or authorization decision. The generated OpenAPI document is the API contract, and the TypeScript client types are generated from it. The existing Razor UI, sign-in, registration and error pages included, is frozen: it receives no further changes, is not a fallback, and each Razor view is deleted when its React replacement ships (§8). The SPA shell (`index.html` and static assets) is served without authentication so that sign-in and registration run in React; it contains no data, and every data endpoint stays default-deny. Frontend toolchain and package versions are pinned in ADR 0003 under the same deliberate-update rules as ADR 0001/0002.
- Use .NET Aspire for local application composition, service discovery, health checks, and telemetry defaults. Aspire is orchestration, not a reason to split the product into microservices or a requirement that production use Aspire.
- Build a modular monolith: one deployable web application with explicit business boundaries. Separate deployable services only after an evidenced operational or scaling need and an approved architecture decision.
- Use PostgreSQL with EF Core and the Npgsql provider. EF Core migrations are the schema source of truth; ETL and data repair are explicit, separately testable operations.
- Prefer these boundaries:

  ```text
  src/
    Bplaboral.AppHost/          # Aspire orchestration
    Bplaboral.ServiceDefaults/  # shared Aspire health/telemetry defaults
    Bplaboral.Web/              # /api/v1, SPA host, authentication, authorization (no Razor UI at target)
    Bplaboral.Application/      # use cases, orchestration, transactions
    Bplaboral.Domain/           # business rules and value objects; pure .NET
    Bplaboral.Infrastructure/  # EF Core, PostgreSQL, storage, imports/exports
  frontend/                     # React + TypeScript SPA (Vite); build output is not committed
  tests/
    Bplaboral.UnitTests/
    Bplaboral.IntegrationTests/
    Bplaboral.WebTests/
  ```

- Dependencies point inward: Domain has no ASP.NET, EF Core, database, or Aspire dependency; Application may depend on Domain; Infrastructure implements persistence and external I/O; Web is the HTTP/presentation edge.
- Do not add generic `IRepository<T>` wrappers around `DbContext`, or a repository/interface per table. Use EF Core directly in application use cases. Add interfaces only for true external boundaries (for example, a clock, file storage, or external integration) or where they materially improve independent unit testing.
- Prefer explicit, strongly typed domain concepts and validated input models over magic strings, dynamic table/column names, and raw SQL concatenation.
- Use transactions for operations that must preserve related records atomically. Do not imply that legacy multi-statement writes were atomic.

## 3. Product and domain rules

The application is Spanish-first. Keep legacy identifiers traceable in mappings and migration reports, but use clear domain names in new code and user-facing labels.

Core business areas and their dependencies:

1. Company setup, account/users, permissions, and shared reference catalogs.
2. Departments, company salary scales, jobs (`cargos`), job descriptions, and job valuation.
3. Payroll matrix, salary hierarchy/bands, results, indicators, and percentiles.
4. Benefits by organizational level and period.
5. Performance matrix and per-worker evaluations, competencies, objectives, tasks, and revisions.

Preserve these established legacy facts unless production evidence and an owner-approved decision supersede them:

- `ca=1` is administrative; `ca=2` is workshop/plant. This distinction affects departments, cargos, descriptions, valuation factors, scales, permissions, and matrix views. Model it explicitly; do not duplicate entire workflows where a category-specific policy or factor set is sufficient.
- A valuation score is an unweighted sum of 14 administrative or 12 workshop factor inputs. `acreditacion` is a separate boolean flag and is not part of the score.
- `grado` is a separate lookup against the company/category salary scale. Stored grades may be stale after a scale changes.
- The cargo and valuation tables contain separate score/grade copies that may disagree. Detailed and direct-format saves persist differently. Preserve source values and provenance; do not invent factor details for rows whose breakdown was not saved.
- Tenant `id_empresa=83` is a reference/test tenant that also owns the four shared catalogs; tenants `0` and `1` are reference/test data, not customers. Their operational rows are visible only to an authorized platform administrator (`Platform.ReferenceData.Read`), never to customer principals or customer flows. The shared catalogs (`competencias`, `tipo_sector_empresa`, `productos_servicios`, `glosario`) are controlled read-only for customers; incomplete/pending `83` accounts receive no broad access. Model reference/test tenancy explicitly; never treat it as an ordinary customer.
- **PHP is functional reference, not a template.** A confirmed legacy defect (client-only score, viewer-company grade scale, missing transactions, IDOR, fail-open routes, comma department lists, reversible encryption, dynamic SQL, ignored status/trial) is corrected in C# and covered by tests; inconsistent legacy values are retained only as audit/reference. Do not copy a defect for parity.
- The legacy `permisos` table has 30 flag-like columns; it is migration input only. The 22/8 partition is superseded by amendment A-003: authorization uses resource/action policies with default deny. Preserve all 30 values as mapping evidence until each has a signed disposition. Department access is a normalized relation and an additional scope, never a substitute for tenant authorization.
- Payroll is an input to downstream compensation analysis. Benefits are period-based. Performance evaluation is associated with employees/payroll records. Do not assume that similarly named legacy tables are interchangeable.

Calculation behavior for salary bands, percentiles, indicators, benefits, performance, and historical periods is not fully grounded yet. Do not infer formulas from labels or sample values. Capture representative legacy inputs, intermediate values, outputs, rounding, null behavior, and owner decisions before implementing parity-sensitive rules.

Domain rules, authorization policies, and calculation outputs require strict behavioral parity with verified legacy behavior and explicit owner sign-off before a vertical slice is accepted. URL structure, Razor views/React screens, and UI task workflows may be modernized; any breaking URL change must have an explicit old-to-new mapping and redirect/compatibility behavior, and any workflow change must be logged with its rationale and owner approval.

## 4. Legacy evidence and data migration

Use the legacy application and SQL dump as evidence, not as unquestioned specifications. The available database snapshot is dated 2024-04-26; fixture catalogs and conclusions derived from it are provisional until checked against a fresh production dump and schema inventory.

Evidence precedence:

1. Approved, verified production behavior and a fresh production database snapshot.
2. Current source and reproducible captures, with source/version/hash recorded.
3. Existing migration reports, fixtures, and ADRs.
4. Assumptions inferred from names, comments, or old snapshots.

Distinguish two kinds of evidence variance:

- **Provisional snapshot drift:** differences in row IDs, counts, values, encodings, tenant assignments, or other facts derived from the stale 2024 snapshot. Log and flag each for revalidation against the fresh production dump. This does not block unrelated work that does not depend on the affected evidence.
- **Material semantic, schema, or calculation conflict:** contradictory business meaning, incompatible schema behavior, authorization behavior, or calculation results that could change the affected slice. Halt that vertical slice or decision, record the conflict, evidence, and impact, and request owner resolution. Do not silently choose the convenient interpretation.

Before schema generation or production data loading:

- Obtain authorized production access and a fresh, checksummed database and upload inventory. Keep all credentials and sensitive data in approved secret storage, never in code, prompts, logs, or committed artifacts.
- Reconcile the table map and open owner questions. The current table map says 36 keep, 11 awaiting owner confirmation, and 27 dead/archive; do not drop or omit unresolved tables without signed disposition and a recoverable archive.
- Treat the 2024 dump's selected fixture IDs, row counts, encodings, tenant assignments, and calculations as provisional until revalidated.
- The reports classify `token` as unused and `log_operaciones` as broken legacy code paths. Do not recreate them from old planning text. Implement native ASP.NET Core Identity/token or structured audit capabilities only when required by an active vertical slice and backed by an approved specification.
- Preserve source primary keys where required for references and compatibility, then set PostgreSQL identity sequences beyond imported IDs.
- Convert MySQL zero dates only under a documented field-level rule; record every substitution. Audit mixed legacy encodings for mojibake before and after conversion.
- Infer and review foreign keys. Quarantine orphans and ambiguous data; never silently coerce, drop, or fabricate records.
- Make ETL deterministic, idempotent, restartable, and safe to run against isolated targets. Use staging, explicit transactions, row-count/checksum reports, encoding checks, orphan reports, and a restoration drill.
- Use PostgreSQL-native schema and behavior. Document decimal precision, rounding, null/empty-string, collation, timezone, boolean, sequence, and aggregation differences.

No live production writes, captures, credential rotation, destructive data operation, or cutover may be performed without explicit authorization and the relevant backup, environment, and approval gates.

## 5. Tenancy, identity, and security

- Resolve tenant context from the authenticated user on every request. Enforce tenant scope in application queries and write paths. Database query filters may be a safety net, not the sole control.
- Require tests for cross-tenant reads, mutations, exports, uploads, background work, and shared-catalog visibility. Raw SQL must include an explicit tenant constraint where applicable.
- Represent department permissions as validated IDs/relations, not a comma-separated SQL fragment.
- Enforce authorization on the server for every route, query, mutation, export, upload and background job. Hiding a menu item is not authorization. Use default-deny resource/action policies; map the 30 legacy flags through a signed catalog and preserve undocumented flags until reviewed.
- Use ASP.NET Core's supported password hashing and authentication mechanisms for new credentials. If legacy password verification is required for a transition, isolate it in one compatibility component, source its key only from secret storage, upgrade the hash immediately after successful verification, measure remaining legacy accounts, and remove the bridge on an approved sunset date.
- Rotate credentials known to exist in legacy source/archive material before relying on them. Never print, quote, copy, or test real secrets in generated documentation or harness output.
- **SPA rules (A-004):** authentication stays the server-issued `HttpOnly` cookie. Never store access tokens, session identifiers, credentials or tenant data in `localStorage`, `sessionStorage`, IndexedDB or JavaScript-readable cookies; the antiforgery request token is the only exception. Every state-changing `/api` request carries the antiforgery token in the `X-CSRF-TOKEN` header. `/api` endpoints answer `401`/`403` with sanitized `ProblemDetails` instead of redirecting to HTML. The SPA never supplies an authoritative tenant identifier; tenant scope is always resolved from the authenticated user. SPA navigation and hidden controls are UX only. The Content-Security-Policy stays same-origin (`script-src 'self'`, `style-src 'self' 'unsafe-inline'` as the sole A-006 exception for Emotion runtime styles): no inline scripts, CDNs or third-party font hosts. Frontend packages are installed from a committed lockfile and covered by the vulnerability gate.
- **Sign-in, registration and errors in React (A-004, UI-2):** sign-in, registration, sign-out and the access-denied, not-found and error screens are React screens. Authentication runs through `/api/v1/auth` endpoints that keep every A-003 rule: session rotation on sign-in, login throttling, server-side status/trial/verification, generic failure messages that do not reveal whether an account exists, and the modern password hash. Sign-in and registration require antiforgery like every other state-changing request; the antiforgery token is re-issued after sign-in and sign-out because it is bound to the user identity. Server failures still return the sanitized response of the exception handler; the SPA renders its own error screen from the status code and correlation id, never from exception text.
- Require anti-forgery protection for browser state-changing requests, server-side validation, context-appropriate output encoding, parameterized database operations, secure session settings, login throttling, and non-sensitive error messages.
- Store user uploads outside the public web root with randomized names, tenant ownership checks, size/type validation, authorization on download/delete, and safe logging. Do not trust a client filename or extension.
- Keep personal, salary, credential, session, and tenant data out of committed fixtures and reports unless explicitly sanitized and approved.
- Use **synthetic-only** fixtures for all unit, integration, web and frontend tests, including API mocks, component stories and end-to-end seeds; there is no anonymization path (amendment A-002). Never paste real production/dump rows, personal records, or credentials into prompts, logs, or committed artifacts.

## 6. UI and accessibility

- Redesign the interface around task workflows, not the legacy visual layout. Preserve parity of meaning, not parity of markup.
- Domain rules, authorization policies, and calculation outputs remain subject to strict parity and owner sign-off. Razor views, React screens and UI task workflows may be modernized; record and obtain approval for workflow changes. Map and redirect any breaking URL changes explicitly.
- The React UI (A-004, A-006) uses a project-owned design-token system (primitives → roles → components), the MIT-licensed Material UI component library (`@mui/material`) with Emotion as its styling runtime, and self-hosted, openly licensed fonts. A third-party template may inspire the visual direction, but its code, markup or assets may be used only under a signed license decision (§12.6, UI-3). A-006 (2026-12-14) approves MUI/Emotion and the Mantis-inspired single pastel light theme; there is no dark theme (UI-4 amended). Every theme is verified against WCAG 2.2 AA, and the CSP exception for Emotion is limited to `style-src`; scripts, images, fonts and connections remain same-origin.
- In the SPA: move focus to the page heading and announce route changes; keep a skip link; use semantic tables (`caption`, `th` with `scope`, `aria-sort`); provide a table alternative for every chart; respect `prefers-reduced-motion`. Money travels as a decimal string and is formatted with `Intl`; it is never converted to a JavaScript `number` for calculation.
- Support administrative and workshop context visibly; do not hide the category distinction solely in a query parameter.
- Provide responsive desktop, tablet, and mobile layouts; clear validation, loading, empty, success, and error states; accessible tables/forms/charts; and Spanish labels.
- Target WCAG 2.2 AA. Use semantic HTML, keyboard-operable controls, visible focus, associated labels/errors, and never rely on color alone.
- Do not introduce autosave, destructive behavior, role changes, or altered business workflow without a recorded decision and tests.

## 7. Testing and completion gates

Every vertical slice must include its schema/data mapping, authorization, UI, focused tests, and operational notes before it is called complete.

- **Domain unit tests:** score/band/percentile/benefit/performance rules without HTTP, EF Core, PostgreSQL, or Aspire.
- **PostgreSQL integration tests:** migrations, constraints, tenant scoping, persistence, transactions, and representative queries against PostgreSQL, not SQLite alone.
- **Web tests:** authentication, authorization, anti-forgery, validation, and route compatibility.
- **Golden-master tests:** compare structured legacy outputs and intermediate values. Do not use pixel similarity as a substitute for calculation parity. Every exception needs an owner and rationale.
- **ETL tests:** deterministic reruns, row counts/checksums, identity values, zero-date substitutions, encoding, and orphan handling.
- **Browser and accessibility tests:** responsive key flows, keyboard support, and automated accessibility scans, **authenticated routes included**. In CI an authenticated scan that cannot run must fail, never skip.
- **Frontend tests (A-004):** unit and component tests with automated accessibility assertions against synthetic API mocks; a contract check that fails when the generated TypeScript types drift from the OpenAPI document; end-to-end tests against the real backend with a synthetic-only seed.
- **Security and privacy tests:** cross-tenant isolation, file access, and absence of secrets/PII in logs and committed artifacts.
- **Test data:** every unit, integration, and web test uses synthetic-only fixtures (amendment A-002); real production/dump rows, personal records, and credentials must never be copied into prompts, logs, or committed artifacts.

A task is not complete because code compiles or a page renders. State exactly which checks ran, their results, and what remains blocked. Never mark a production or data-migration gate complete based only on static analysis or a stale snapshot. Every agent planning or implementation report must end with the `Verification & Blockers` format defined in Section 9.

## 8. Migration and cutover discipline

- Migrate one coherent module at a time. The React UI replaces the Razor UI module by module (A-004, UI-6). The Razor UI is not maintained and is not a fallback: when a React screen ships, its Razor view and view-only controller actions are deleted in the same change, its old route redirects to the React route, and legacy PHP URLs are remapped in the route catalog; owner acceptance of the slice is still required before the slice is called complete. The legacy PHP application remains the only controlled fallback (§1). URL structure may be modernized; map every breaking legacy URL to its new route and provide an explicit redirect or compatibility behavior. Log and obtain approval for workflow changes.
- There must be exactly one authoritative writer for each live mutable table/resource at any point in time. No silent dual writes. Document read and write ownership before enabling a new writer.
- Legacy fallback/coexistence is permitted during incremental slice migration only with explicit read/write ownership boundaries. A fallback route must not cause both systems to write the same live mutable table/resource; any ownership transfer must be deliberate, observable, and reversible.
- Preserve strict parity and require owner sign-off for domain rules, authorization policies, and calculation outputs before accepting a slice.
- Cut over only after data parity, authorization, tenant isolation, operational monitoring, backup/restore, UAT, and rollback criteria pass.
- Make rollback an exercised procedure. Application rollback and database/data rollback are separate plans; account for writes and files created after a switch.
- Do not delete the legacy application, source archives, database snapshots, or evidence until archive integrity, retention ownership, and decommission approval are recorded.
- **The legacy tree is never versioned** (amendment A-002). `Legacy/` — source, dump, uploads, and any credential-bearing file — is reference material for the migration only, is excluded from version control, and must be purged of every credential and sensitive datum when the migration is decommissioned. Never `git add` it, never force-add it past its ignore rule, and never copy its contents into a commit, log, prompt, or generated artifact.

## 9. Autonomous harness operating rules

For every task, an implementation agent must:

1. Read this constitution and the directly relevant existing documentation/source before editing.
2. Identify the affected module, source evidence, data risk, and acceptance tests.
3. Make the smallest complete change; do not broaden scope, overwrite user work, or perform destructive cleanup.
4. Keep framework and infrastructure concerns out of Domain; avoid speculative abstractions and unapproved dependencies.
5. Add or update focused tests and directly related documentation. Run the smallest relevant test/build/lint command and report its actual result.
6. Explicitly report assumptions, unresolved decisions, data that was not verified, and blocked acceptance criteria.
7. Stop and ask for approval before production access/actions, irreversible data changes, credential use/rotation, tenant-policy changes, formula changes, or cutover.
8. Never expose secret values, personal records, or unredacted production captures in a response, log, commit, or generated artifact.
9. Use only synthetic fixtures in unit, integration, and web tests; no anonymization path is authorised (amendment A-002). Never paste real production/dump rows, personal records, or credentials into prompts, logs, or committed artifacts.
10. End every planning or implementation report with exactly this structured section, filled with actual evidence; if no command was run, say so explicitly:

   ```text
   ## Verification & Blockers
   - Commands and results:
     - `<exact command>` — PASS or FAIL (observed result)
     - No commands executed — reason
   - Unverified assumptions:
     - <assumption, or "None identified">
   - Open decision gates blocking completion:
     - <gate and impact, or "None">
   ```

   Do not report a command as passed unless it was executed and its result observed. Include the same section at the end of planning-only reports, marking commands as not applicable/not run where appropriate.

## 10. Decision gates and open questions

Do not make irreversible choices on these unresolved areas without owner approval and evidence. Record resolutions in this table; use one row per decision and retain the record when status changes.

| ID | Area / Question | Status | Owner Decision | Date |
|---|---|---|---|---|
| D-01 | Fresh production schema/data and final disposition of the 11 owner-confirmation tables | **Approved 2026-12-06** — final map 41 keep / 0 owner-confirmation / 33 dead/archive; snapshot accepted; T0-04 is only an optional operational refresh | Alex Campos Velazquez | 2026-12-06 |
| D-02 | Canonical score/grade when legacy copies disagree; handling of direct-format and missing-detail valuations | **Approved 2026-12-08** — server-recomputed canonical score; grade from the cargo company/category scale; explicit direct/incomplete provenance; legacy copies audit-only | Alex Campos Velazquez | 2026-12-08 |
| D-03 | Whether grade is always re-derived after scale changes or may be manually assigned | **Approved 2026-12-06** — Option A derived-only; direct score provenance; explicit gap/overlap states | Alex Campos Velazquez | 2026-12-06 |
| D-04 | Salary-band, percentile, indicator/regression, benefits, performance, and historical-period formulas and rounding | **Approved 2026-12-10** — T2-08 part (integer/no-rounding, max-1000) plus all 43 sub-decisions in §12.2 (NOM-1…NOM-7, BAN-1…BAN-7, RES-1…RES-7, BEN-1…BEN-8, DES-1…DES-9 incl. DES-5 option A, PER-1…PER-5) approved as recommended | Alex Campos Velazquez | 2026-12-10 |
| D-05 | Meaning of monthly income versus annual package and any salary-frequency conversions | **Approved 2026-12-10** — §12.3 (FRE-1…FRE-6) approved as recommended: monthly amounts, informational per-company frequency, independent annual package, separate foreign-currency component | Alex Campos Velazquez | 2026-12-10 |
| D-06 | Shared catalog visibility and mutation rules for tenant 83; classification and disposition of tenant 0 records | **Approved 2026-12-08** — 83 operational rows and 0/1 are admin-only reference/test data; four shared catalogs read-only to customers; incomplete 83 accounts restricted | Alex Campos Velazquez | 2026-12-08 |
| D-07 | Exact legacy permission-to-policy mapping and trial/registration behavior | **Approved 2026-12-08** — resource/action default deny replaces the 30-flag model; 30 flags are mapping input; trial least-privilege/server-enforced; modern password migration | Alex Campos Velazquez | 2026-12-08 |
| D-08 | Production hosting, deployment, queue/session/cache services, retention, recovery-point, and recovery-time objectives | **Approved 2026-12-10 (partial); amended 2026-12-13 (A-005)** — OPS-1: single DigitalOcean droplet, **USD 20/month** all-inclusive ceiling, on-call/break-glass **Alex Campos Velazquez**; OPS-6: **RPO 15 days / RTO 4 h**; OPS-7: **7-day retention, no WAL/PITR**; OPS-10 budget and operator resolved. OPS-2/3/4 (Azure DB/Blob/Key Vault) are superseded in effect and require a re-decision before production | Alex Campos Velazquez | 2026-12-13 |
| D-09 | User-interface stack and transition (React SPA replacing Razor) | **Approved 2026-12-11 — resolved** — UI-1 (A-004): same-origin React + TypeScript SPA served by `Bplaboral.Web` as backend-for-frontend (cookie session, `/api/v1`, module-by-module replacement); UI-2 (sign-in, registration and error pages in React) and UI-6 (Razor UI not maintained, no fallback) with the alternative option; UI-3, UI-4, UI-5, UI-7 and UI-8 as recommended (§12.6). Exact toolchain versions are pinned in ADR 0003 (UI-8); UI-3 and UI-4 are amended by A-006 (2026-12-14: MUI + single pastel light theme, no dark mode) | Alex Campos Velazquez | 2026-12-11 |
| G-EVID | Missing migration reports (schema inventory, counts/checksums, zero dates, encoding, orphans, sequences) | **Approved 2026-12-10 — resolved** — reports accepted; §12.5 follow-ups GE-1…GE-6 approved as recommended (GE-2: tenant-less read-only history; GE-5: dispositions confirmed) | Alex Campos Velazquez | 2026-12-10 |

**Binding rule (2026-12-10).** No rule, option or follow-up marked `Proposed` or `Open` — in this table or in the §12 register — **is binding** until its status reads `Approved <date>` with the owner recorded here or in an §11 amendment. As of 2026-12-10 the owner approved D-04 (all 43 sub-decisions), D-05 (FRE-1…FRE-6), G-EVID (GE-1…GE-6) and D-08 OPS-1…OPS-9 plus the OPS-10 jurisdiction (Venezuela / LOTTT); the remaining OPS-10 inputs (monthly budget ceiling, on-call operator) are open but do not block development or Slice 2. On 2026-12-11 the owner approved D-09 in full (UI-1…UI-8, §12.6; A-004); the frontend toolchain versions are pinned in ADR 0003 (UI-8). Implementation agents must still respect **D-02** (no manual grade override; derived-only) and the approved formula semantics exactly as written in §12. On 2026-12-13 the owner amended OPS-1/OPS-6/OPS-7 and closed the OPS-10 budget/operator inputs (A-005); OPS-2/3/4 are superseded in effect pending a re-decision, and no production load or cutover is authorized. On 2026-12-14 the owner approved A-006: MUI/Emotion for the UI, a single pastel light theme with no dark mode, and a `style-src`-only CSP exception for Emotion; UI-3 and UI-4 are amended accordingly. On 2026-12-15 the owner approved A-007: a single Linode instance as a **client test publication environment only** (disposable, own budget ceiling, local PostgreSQL, test-only OPS-2/3/4 stand-ins, fixed window with teardown, restricted network access, operator Alex Campos Velazquez, synthetic data only); the H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02 and every slice acceptance remain open. On 2026-12-15 the owner approved A-008, superseding the A-007 Linode host: the client test publication uses a **single disposable DigitalOcean Droplet** (same provider and single-node shape as the A-005 production droplet, separate test instance with its own budget ceiling, local PostgreSQL, test-only OPS-2/3/4 stand-ins, fixed window with teardown, restricted network access, operator Alex Campos Velazquez, synthetic data only); the same gates remain open.

Existing documentation was written for a Laravel target in places. This constitution supersedes Laravel-specific technology decisions, but does not erase useful legacy findings, domain evidence, security findings, fixtures, or data-migration gates. Update conflicting plans/ADRs as part of the relevant migration work and record new decisions rather than silently treating old Laravel choices as .NET requirements.

## 11. Amendment record

Amendments are appended here; the amended text above is the governing text from the recorded date. Superseded wording is preserved in the decision history of the referenced ADR rather than deleted.

| ID | Date | Authority | Section(s) | Amendment | Source |
|---|---|---|---|---|---|
| A-001 | 2026-12-06 | Product owner (session decision) | Header `Target framework`; §2 first bullet | Resolved the `[PINNED_NET_LTS_VERSION]` placeholder introduced before the pin existed. The pinned toolchain is now: **.NET SDK `11.0.100`** in `global.json` (`rollForward: latestPatch`, `allowPrerelease: false`), **target framework `net10.0`**, **runtime `10.0.15`**. The owner superseded the earlier SDK `10.0.115` decision; the target framework was deliberately **not** changed. SDK pin history: ADR 0001 (superseded pin) → ADR 0002 (current pin). | `docs/adr/0002-sdk-11-0-100-pin.md` |
| A-002 | 2026-12-06 | Product owner (session decision) | §5 (fixtures, credentials); §7 test data; §8 legacy handling; §9 rule 9 | **Three binding rules.** (1) **The legacy tree is never versioned:** `Legacy/` is migration reference material only, excluded from version control, and every credential or sensitive datum it contains must be purged at migration decommission. (2) **Synthetic-only fixtures:** the "irreversibly anonymized" alternative is withdrawn; there is no anonymization path, and any task title implying one is corrected. (3) **D-06/D-07 remain Open:** no "baseline recorded" state is authoritative without a signed owner decision in §10. | `docs/migration/AUDIT_2026-12-06.md` §6 |
| A-003 | 2026-12-08 | Product owner | §3 (tenant reference/test; permissions; correction principle); §5 (identity/trial); §10 (D-02/D-06/D-07) | **Five binding rules.** (1) PHP is functional reference only; confirmed defects are corrected in C# and covered by tests; legacy inconsistent values are audit/reference only. (2) Resource/action policies with default deny replace the 22+8/30-flag model; legacy flags are mapping input only. (3) `83` operational rows and tenants `0`/`1` are admin-only test/reference data; only the four shared catalogs are customer-readable (controlled, read-only); incomplete `83` accounts get no broad access. (4) Registration/trial: 30 days, least-privilege defaults, server-side status/trial/verification, session rotation, antiforgery, safe errors, modern password hash; no reversible storage. (5) D-02/D-06/D-07 are resolved; D-04/D-05 (later-module formulas) and D-08 (production) remain open. | `MIGRATION_PLAN.md` §3.4/§3.5/§3.9/§6.5; `MIGRATION_FIDELITY_AUDIT_2026-12-07.md` |
| A-004 | 2026-12-11 | Product owner (Alex Campos Velazquez) | Header `Architecture choices`; §2 (UI stack, solution layout); §3 parity sentence; §5 (SPA rules, fixtures); §6 (React UI, accessibility); §7 (browser and frontend tests); §8 (module-by-module replacement, no Razor fallback); §10 (D-09); §12.6 | **Supersedes the ASP.NET Core MVC/Razor UI choice and lifts the UI pause of 2026-12-11.** Six binding rules. (1) The UI is a React + TypeScript SPA served same-origin by `Bplaboral.Web`, which acts as backend-for-frontend; no separate frontend host and no Node process in production (OPS-1 and OPS-5 unchanged). (2) The SPA calls only the versioned `/api/v1` JSON API; controllers are thin adapters over `Bplaboral.Application`; business rules, calculations and authorization stay on the server; the generated OpenAPI document is the contract. (3) The session remains the server-issued `HttpOnly` cookie; no tokens in browser storage; antiforgery via the `X-CSRF-TOKEN` header; `/api` returns `401`/`403` `ProblemDetails`; tenant scope is server-resolved and tenants `83`/`0`/`1` keep the A-003 rules; the same-origin CSP is not relaxed. (4) The current Razor UI, sign-in, registration and error pages included, is not maintained and is not a fallback: those screens are rebuilt in React, and each Razor view is deleted when its React replacement ships, with tested redirects (UI-2, UI-6). (5) Frontend tests, mocks and seeds are synthetic-only (A-002); the frontend is held to WCAG 2.2 AA, with authenticated axe scans in CI that fail instead of skipping. (6) Toolchain versions are pinned in ADR 0003; the sub-decisions UI-1…UI-8 are recorded in §12.6 (all approved 2026-12-11). **Unchanged:** modular monolith, PostgreSQL/EF Core, target framework, approved formulas (§12) and every A-002/A-003 rule. | Owner approval in session, 2026-12-11; §12.6; `docs/adr/0003-frontend-react-stack.md` |
| A-005 | 2026-12-13 | Product owner (Alex Campos Velazquez) | §10 (D-08); §12 (heading, preamble, §12.4 OPS-1/2/3/4/6/7/10, §12.5 G-EVID) | **Production parameters aligned with the owner-approved 2026-12-12 runbook values, and the G-EVID identifier clarified.** (1) OPS-1: single DigitalOcean droplet, no managed cluster or additional infrastructure, **USD 20/month all-inclusive** ceiling, on-call/break-glass **Alex Campos Velazquez**. (2) OPS-6: **RPO 15 days** (full backup every 15 days) and **RTO/service SLA 4 hours**. (3) OPS-7: **7-day retention of full backups**; **no WAL/PITR** unless separately budgeted and contracted. (4) OPS-10: budget ceiling and operator resolved. (5) OPS-2/3/4 (Azure Database/Blob/Key Vault) are **superseded in effect** by OPS-1 and require a re-decision before production; this amendment authorizes no managed service, PITR or additional provider. (6) G-EVID: the evidence pack remains resolved; the separate production-load/cutover authorization remains open and is not granted here. **Unchanged:** every A-002/A-003/A-004 rule, the approved formulas, slice acceptance and the production cutover prohibition. | Owner decision 2026-12-13 (H-06/M-15 remediation); `CUTOVER_RUNBOOK.md` §6; `BACKUP_ROLLBACK_SPEC.md` §1/§12 |
| A-006 | 2026-12-14 | Product owner (Alex Campos Velazquez) | §5 (SPA CSP); §6 (React UI theme); §10 (D-09 note); §12.6 (UI-3, UI-4) | **Owner approves the MUI component library and a single pastel light theme (no dark mode).** (1) MUI (`@mui/material` 9.6.0) with Emotion (`@emotion/react` 11.14.0, `@emotion/styled` 11.14.1) and `@mui/icons-material` 9.6.0 are authorized as the UI component stack (MIT); Public Sans (`@fontsource/public-sans` 5.3.1, OFL) is self-hosted; the former Tailwind styling dependency is retired. (2) The UI is a single eye-friendly pastel light theme; there is **no dark theme and no dark-mode preference**, superseding UI-4's dark-mode option. (3) The Mantis Free template (MIT) is a visual reference only: no code, markup, assets, demo data, branding, logos or routes are copied from it. (4) UI-3 is amended accordingly. (5) The CSP remains same-origin but `style-src` becomes `'self' 'unsafe-inline'` solely because Emotion injects runtime styles; `default-src`, `script-src`, `img-src`, `font-src`, `connect-src`, `form-action` and `base-uri` remain `'self'` (with `img-src` allowing `data:` as before), and there are no external CDNs. (6) UI-5 (SVG charts with table alternatives) remains unchanged. **Unchanged:** A-002/A-003/A-004/A-005, cookie session, CSRF, tenant resolution, reference-tenant guards, no browser storage of session/tenant, no API or schema changes, and no production authorization. | Owner approval in session, 2026-12-14; `docs/adr/0003-frontend-react-stack.md`; `docs/migration/UI_MIGRATION_PLAN.md` |
| A-007 | 2026-12-15 | Product owner (Alex Campos Velazquez) | §12.4 (D-08 note); `docs/migration/LINODE_TEST_DEPLOYMENT_PLAN.md` (file removed by A-008) | **Owner approves a Linode client test publication environment, separate from production.** (1) **L-1:** a single Linode instance is authorized for the **client test publication only**; production hosting remains the A-005 DigitalOcean droplet. (2) **L-2:** the test instance is disposable with its own small budget ceiling, torn down after the test window; this is distinct from the A-005 USD 20/month all-inclusive production ceiling. (3) **L-3:** single-node local PostgreSQL on the same Linode instance; no managed external database. (4) **L-4:** test-only stand-ins for the superseded OPS-2/3/4 — local PostgreSQL (OPS-2), local filesystem document store (OPS-3), environment-based secrets plus a protected Data Protection key file outside the app directory (OPS-4); the production OPS-2/3/4 re-decisions remain open and are not affected. (5) **L-5:** a fixed test window followed by teardown (instance destroyed, deploy key revoked, secrets deleted). (6) **L-6:** restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance (allow-list, not public). (7) On-call/break-glass operator for the test window: **Alex Campos Velazquez**. (8) The test publication uses **strictly synthetic data** (A-002); zero PII, zero secrets in repo or CI logs, zero `Legacy/` access. **Superseded by A-008 (2026-12-15):** the Linode-specific host choice (L-1) is replaced by a DigitalOcean Droplet; the host-independent parameters carry over. **Unchanged and explicitly open:** the H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02, and every slice acceptance; this amendment authorizes no production load, no cutover, and no `Legacy/` access. | Owner approval in session, 2026-12-15; superseded by A-008 |
| A-008 | 2026-12-15 | Product owner (Alex Campos Velazquez) | §12.4 (D-08 note); `docs/migration/DO_DROPLET_TEST_DEPLOYMENT_PLAN.md` | **Owner supersedes the A-007 Linode test host: the client test publication uses a DigitalOcean Droplet.** (1) The client test publication environment is a **single DigitalOcean Droplet** — the same provider and single-node shape as the A-005 production droplet, but a **separate, disposable test instance** with its own small budget ceiling, torn down after the test window; it is not the production droplet and grants no production authorization. (2) Single-node **local PostgreSQL** on the same Droplet; no managed external database. (3) The SPA is served **same-origin** by `Bplaboral.Web` from `wwwroot/app` with **no Node.js in production** (A-004/ADR 0003 unchanged). (4) Test-only stand-ins for the superseded OPS-2/3/4 continue to apply: local PostgreSQL (OPS-2), local filesystem document store (OPS-3), environment-based secrets plus a protected Data Protection key directory outside the app directory (OPS-4); the production OPS-2/3/4 re-decisions remain open and are not affected. (5) A fixed test window followed by teardown (Droplet destroyed, deploy key revoked, secrets deleted). (6) Restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance (UFW/Cloud Firewall allow-list, not public). (7) On-call/break-glass operator for the test window: **Alex Campos Velazquez**. (8) The test publication uses **strictly synthetic data** (A-002); zero PII, zero secrets in repo or CI logs, zero `Legacy/` access. (9) The A-007 Linode-specific host choice is **superseded**; the A-007 parameters that are host-independent (disposable test environment, own budget ceiling, local PostgreSQL, OPS-2/3/4 test stand-ins, fixed window with teardown, restricted access, operator, synthetic data) carry over unchanged. **Unchanged and explicitly open:** the H-03 / G-EVID production-load/cutover authorization, the production OPS-2/3/4 re-decisions, T4-02, and every slice acceptance; this amendment authorizes no production load, no cutover, and no `Legacy/` access. | Owner approval in session, 2026-12-15; `docs/migration/DO_DROPLET_TEST_DEPLOYMENT_PLAN.md` |

**Effect of A-002 on task definitions (historical; D-06/D-07 status superseded by A-003):** `TASK_BACKLOG.md` T0-08 is retitled to drop the "anonymization toolkit"; `SYNTHETIC_FIXTURES_SPEC.md` §10 is resolved in favour of synthetic-only; `MIGRATION_PLAN.md` no longer describes a D-06/D-07 baseline as recorded.

**Deliberately unchanged by A-001:** target framework `net10.0`, EF Core `10.0.15`, Npgsql provider `10.0.4`, Aspire `17.0.1`, test packages, central package management, lock-file policy, and the upgrade rules that require a new ADR. A move to `net11.0` remains a separate decision requiring its own ADR and a further amendment to this constitution.

**Observed discrepancies recorded, not resolved here** (each needs its own owner decision; none of them is closed by this amendment):

- §1 refers to "the current Laravel project under `platform/`". No `platform/` directory exists in the repository as of 2026-12-06. The retention instruction still stands; the disposition of the reference itself is pending an owner decision.
- **Superseded 2026-12-08 by A-003:** D-06 and D-07 are Approved; the D-02/D-06/D-07 decisions are recorded in `MIGRATION_PLAN.md` §6.5 and A-003. The 2026-12-06 note above is retained as history.

## 12. Decision register — D-04, D-05, D-08, G-EVID (approved 2026-12-10; D-08 amended 2026-12-13), D-09 (2026-12-11)

**This section is the single source of truth for these decisions.** On 2026-12-10 the product owner (Alex Campos Velazquez) approved the recommended option of every row below; their *Status* reads the recorded approval date (2026-12-10, or the later amendment date where noted). D-08 was amended on 2026-12-13 by A-005: OPS-1/6/7/10 now use the owner-approved DigitalOcean / USD 20 / 15-day RPO / 7-day retention values; OPS-2/3/4 are superseded in effect and require a re-decision. A row is **not binding** until its *Status* reads `Approved <date>`, with the owner's name recorded in §10 or in an amendment in §11. Until then, an implementation agent must treat the matching gate as **open**, exactly as §4 and §9 rule 7 require, and must not implement a proposed option as if it were approved. When a row is signed, change its status here; do not copy the decision into another document. `MIGRATION_PLAN.md` and `TASK_BACKLOG.md` should link to this section instead of restating it.

Approving the recommendation: write `Approved YYYY-MM-DD` in *Status*. Choosing another option: write `Approved YYYY-MM-DD — option X`.

### 12.1 Evidence

- **Source:** `Legacy/app` (131 PHP files) and `Legacy/BPlaboral_database_dump.sql`, SHA-256 `aaf49d3610966f10fc2e65b3656331a4a021cdb8240352b0af00f9eaeaac301a` (the signed 2024-04-26 snapshot). Both are git-ignored (A-002).
- **Evidence reports:**
  - `docs/migration/evidence/G-EVID_MIGRATION_REPORT_2026-12-10.md`
  - `docs/migration/evidence/D-04A_D-05_EVIDENCE_2026-12-10.md`
  - `docs/migration/evidence/D-04B_EVIDENCE_2026-12-10.md`
- **Content and checks:** the reports contain aggregates, schema facts and `file:line` citations only. `scripts/scan_pii.py` and `scripts/scan_secrets.py` both PASS.
- **Parity principle for these modules (from A-003):** the **stored** legacy values for payroll factors, bands, results, benefit totals and performance scores are corrupted by confirmed defects:
  - comma-decimal truncation (0 of 315 factors keep decimals);
  - two contradictory band algorithms;
  - benefit totals never written (42 of 42 are 0);
  - performance scores computed by the client and stored as sent (2 of 10 are stale).

  The stored values are therefore **audit reference only**. Golden-master parity is measured against the **corrected formula applied to the legacy inputs**. Every difference from a stored value is recorded as a corrected legacy defect.

### 12.2 D-04 — Formulas (proposed)

Key legacy formulas:

| Area | Formula | Where |
|---|---|---|
| Payroll factor | `annual_package / monthly_salary` | `matriz-nomina/class.crud.php:1233`, `nomina.js:1332-1380` |
| Bands | Per grade: `mid = min×(1+p)`, `max = mid×(1+p)`, `next_min = min×(1+g)`. Defaults: `M = company minimum × 0.8`, `g = 50 %`, `p = 90 %` | `matriz-jerarquizacion` |
| Benefits | `total = amount × headcount × frequency` (an annual figure); `difference = budget − total` | `matriz-beneficios/index.php:564-572` |
| Performance | Objective weights sum to 200; `task_weight = objective_weight / task_count`; `result = task_weight × quality (1–5)`; scale 0–1000; categories at 801/601/401/201 | `evaluacion_desempeno/class.crud.php:225-236`, `matriz-desempeno/index.php:861-893` |

The *Recommended* column is the proposed option.

| ID | Question | Options | Recommended | Status |
|---|---|---|---|---|
| NOM-1 | Persist the payroll factor? | A: server-derived `decimal(9,2)`, recomputed when the amounts change · B: compute on read | A | Approved 2026-12-10 |
| NOM-2 | Factor rounding | A: half-up, 2 dp · B: banker's · C: 4 dp internally | A | Approved 2026-12-10 |
| NOM-3 | Monthly salary = 0 | A: reject · B: accept with a null factor, flagged incomplete | A for new input; B for imported rows only | Approved 2026-12-10 |
| NOM-4 | `base ≤ monthly ≤ annual` | A: hard reject · B: warn and quarantine | A for new input; B for the 44 legacy rows | Approved 2026-12-10 |
| NOM-5 | Truncated legacy values in ETL | A: import as-is with `precision_lost = true` · B: recompute | A (the cents cannot be recovered) | Approved 2026-12-10 |
| NOM-6 | Regression and grade averages | A: server-side report with an explicit empty or degenerate result · B: drop the regression | A | Approved 2026-12-10 |
| NOM-7 | Payroll period semantics | A: monthly snapshot with history · B: a single current snapshot | A, using PER-1 | Approved 2026-12-10 |
| BAN-1 | Grade indexing for compounding | A: grade ordinal of the scale, including empty grades · B: populated grades only (the legacy defect) | A | Approved 2026-12-10 |
| BAN-2 | Band shape | A: `max = min×(1+p)²` (legacy) · B: symmetric band | A | Approved 2026-12-10 |
| BAN-3 | Rounding | A: round at each step · B: exact values, rounded only for display and persistence | B | Approved 2026-12-10 |
| BAN-4 | Defaults (−20 % / 50 % / 90 %) | A: stored explicitly per tenant · B: owner must configure · C: other values | A | Approved 2026-12-10 |
| BAN-5 | `por_defecto` flag | A: one flag per category · B: remove the flag and always store parameters | B | Approved 2026-12-10 |
| BAN-6 | Annual bands | A: independent annual parameters · B: monthly band × factor · C: monthly only | A | Approved 2026-12-10 |
| BAN-7 | Population for the default minimum | A: whole company category · B: the viewer's permitted departments | A (results must not depend on who is viewing) | Approved 2026-12-10 |
| RES-1 | "Percentiles" | A: true statistical percentiles · B: keep the fraction-of-maximum buckets, relabelled "Rango respecto al máximo" | B now; A later | Approved 2026-12-10 |
| RES-2 | Bucket edges | A: legacy (top bucket closed) · B: uniformly half-open | B | Approved 2026-12-10 |
| RES-3 | Actual-vs-band metric | A: absolute difference · B: compa-ratio · C: both | C | Approved 2026-12-10 |
| RES-4 | Band source for results | A: the same band service as BAN · B: per-screen logic | A | Approved 2026-12-10 |
| RES-5 | Sales comparison | A: `sales − total` and `diff/sales` · B: payroll cost as % of sales | A | Approved 2026-12-10 |
| RES-6 | Tenure | A: whole years · B: fractional years | A | Approved 2026-12-10 |
| RES-7 | Zero or empty budget or sales | A: show "n/d" · B: treat as 0 | A | Approved 2026-12-10 |
| BEN-1 | Persist total and difference? | A: compute and persist · B: always derive (legacy zeros are not migrated) | B | Approved 2026-12-10 |
| BEN-2 | Money precision | A: `numeric(18,2)` · B: integers | A | Approved 2026-12-10 |
| BEN-3 | Frequency unit | A: closed set {1,2,3,4,6,12,24,365}, the 8 off-set rows quarantined · B: free integer 1–366 | A | Approved 2026-12-10 |
| BEN-4 | Headcount | A: manual (legacy) · B: derived from payroll | A | Approved 2026-12-10 |
| BEN-5 | Default period | A: latest start date · B: `MAX(id)` | A | Approved 2026-12-10 |
| BEN-6 | Fixed vs occasional | A: closed enum · B: anything that is not "Ocasional" counts as fixed | A | Approved 2026-12-10 |
| BEN-7 | Orphan rows | A: quarantine · B: archive | A | Approved 2026-12-10 |
| BEN-8 | Old `matriz_beneficios_empresa*` model | A: archive only · B: import as history (no tenant map exists) | A | Approved 2026-12-10 |
| DES-1 | Performance score authority | A: server recomputes on finalize and locks the evaluation · B: recompute on every read | A | Approved 2026-12-10 |
| DES-2 | Unrated tasks | A: block finalize · B: count as 0 · C: exclude from the divisor | A | Approved 2026-12-10 |
| DES-3 | Score precision | A: `numeric(7,2)` · B: integer | A | Approved 2026-12-10 |
| DES-4 | Category edges | A: 801/601/… on an integer score · B: half-open ranges, reject > 1000 | B | Approved 2026-12-10 |
| DES-5 | **Competency scoring** — derived from legacy evidence (2026-12-10) | The legacy screen (`evaluacion_desempeno/competencias.php`) mirrors objectives: **up to 10 competencies** (`:193-197`), **weights totalling 200** (`:201-205`, `:865`), a per-competency **`rango`** (column `evaluacion_competencias.rango int`; the UI shows a `rango`/`puntaje` column pair, `:486-491`), and a result on a **1–1,000 scale** (help text, `evaluacion_desempeno/index.php:629`). Objectives and competencies are scored and shown **separately** ("por Objetivos y/o Competencias", `matriz-desempeno/index.php:117`); no combined score exists. The rating scale was never implemented: 4 of 4 rows have `rango` NULL, and 1 of 43 matrix rows has a competency score | **A: `rango` ∈ 1–5 (the same scale as task `calidad`); `puntaje = peso × rango`; competency score = Σ puntaje (max 200 × 5 = 1,000, which matches the documented scale); objective and competency scores reported separately with no combined total; categories as DES-4.** B: a different scale or a weighted combined score (needs a new owner rule) | Approved 2026-12-10 |
| DES-6 | Salary-increase base | A: snapshot the base at evaluation time, 2 dp, computed server-side; applied to payroll as a manual step · B: use the current base | A | Approved 2026-12-10 |
| DES-7 | Evaluation cycle | A: explicit period, one evaluation per employee per period · B: free | A | Approved 2026-12-10 |
| DES-8 | Revisions | A: normalized child table · B: 3 fixed columns | A | Approved 2026-12-10 |
| DES-9 | Orphan or misparented performance data | A: quarantine · B: archive | A | Approved 2026-12-10 |
| PER-1 | Period model | A: one tenant-scoped `Period` (type payroll, benefit or evaluation; status Open or Closed) · B: separate models | A | Approved 2026-12-10 |
| PER-2 | Closing | A: explicit close; reopen by an admin only, audited · B: always open | A | Approved 2026-12-10 |
| PER-3 | Copy-forward | A: explicit, audited action · B: start empty | A | Approved 2026-12-10 |
| PER-4 | Overlaps and duplicates | A: reject, and quarantine the 5 overlaps and 2 duplicate names · B: allow | A | Approved 2026-12-10 |
| PER-5 | Payroll rows with `periodo = 0` (163) | A: import with no period · B: assign a period before import | A | Approved 2026-12-10 |

Before parity tests, an isolated capture (never against production) must confirm how MariaDB in non-strict mode coerces comma-decimal input into integer and FLOAT columns.

### 12.3 D-05 — Salary frequency (proposed)

Evidence summary:
- Frequency exists only per company (`empresas.id_frecuenciasalarial`) and no calculation uses it. There is no ×12/×13/×14 conversion anywhere in the code.
- 56 companies have no frequency set; no payroll row belongs to a company that has one.
- 204 of 315 factors are about 14.
- Foreign-currency pay is a separate monthly amount and is never converted.

| ID | Question | Options | Recommended | Status |
|---|---|---|---|---|
| FRE-1 | Meaning of "sueldo mensual" | A: always a monthly amount · B: an amount per pay period, converted | A | Approved 2026-12-10 |
| FRE-2 | Frequency scope | A: drop it · B: informational, per company · C: per worker or contract, with a multiplier | B | Approved 2026-12-10 |
| FRE-3 | Annual package | A: independent input, validated `≥ monthly`, with a warning when the factor is outside [12, 18] · B: derived · C: sum of components | A | Approved 2026-12-10 |
| FRE-4 | Annual bands | Same as BAN-6 | A | Approved 2026-12-10 |
| FRE-5 | Foreign-currency pay | A: separate component, excluded from local totals · B: converted at an audited per-period rate · C: included in the monthly amount | A | Approved 2026-12-10 |
| FRE-6 | Frequency catalog | A: renumber and add `periods_per_year` · B: keep the ids and add the multiplier | B | Approved 2026-12-10 |

### 12.4 D-08 — Production (approved 2026-12-10; amended 2026-12-13 by A-005; test-publication note added 2026-12-15 by A-007, superseded by A-008)

Legacy baseline: PHP and MariaDB 10.11 on CloudLinux shared hosting, with a 3.8 MB database (about 19k rows) and 36 MB of uploads in 22 files. A single application instance is enough.

> **A-008 (2026-12-15) — DigitalOcean Droplet client test publication (supersedes the A-007 Linode host).** The client test publication environment is a **single DigitalOcean Droplet** — same provider and single-node shape as the A-005 production droplet, but a **separate, disposable test instance** with its own small budget ceiling, single-node local PostgreSQL, test-only stand-ins for the superseded OPS-2/3/4, fixed window with teardown, restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance, operator Alex Campos Velazquez, and strictly synthetic data (A-002). The SPA is served same-origin by `Bplaboral.Web` with no Node.js in production. This does **not** change any production row below: OPS-1 remains the production DigitalOcean droplet, OPS-2/3/4 remain superseded pending re-decision, and the H-03 / G-EVID production-load/cutover authorization remains open. Details: `docs/migration/DO_DROPLET_TEST_DEPLOYMENT_PLAN.md`.

| ID | Question | Recommended | Alternatives | Status |
|---|---|---|---|---|
| OPS-1 | Hosting | **DigitalOcean Droplet** — single droplet, no managed cluster and no additional infrastructure; monthly budget ceiling **USD 20/month**, all-inclusive (droplet, backups, egress, monitoring); on-call/break-glass operator **Alex Campos Velazquez** | A managed host or additional infrastructure requires a new owner decision and budget | Approved 2026-12-13 (supersedes the 2026-12-10 Azure App Service choice) |
| OPS-2 | Database | Azure Database for PostgreSQL Flexible Server (Burstable), with PITR | Superseded in effect by A-005: OPS-1 has no managed database or PITR; the replacement choice must be re-decided by the owner before production | **Superseded 2026-12-13 by A-005 — re-decision required; not binding** |
| OPS-3 | Document storage | Private Blob Storage, through a new `IDocumentFileStore` adapter | Superseded in effect by A-005: no additional storage provider is budgeted under OPS-1; the replacement choice must be re-decided | **Superseded 2026-12-13 by A-005 — re-decision required; not binding** |
| OPS-4 | Secrets and Data Protection keys | Key Vault; key ring persisted to Blob and protected with Key Vault (fixes audit finding H-2) | Superseded in effect by A-005: no Key Vault/Blob under OPS-1; the replacement choice (for example a protected key file outside the app directory plus the break-glass envelope) must be re-decided | **Superseded 2026-12-13 by A-005 — re-decision required; not binding** |
| OPS-5 | Session, cache and queue | None for now (cookie authentication, single instance) | Redis if the app scales out | Approved 2026-12-10 |
| OPS-6 | RPO / RTO | **RPO 15 days (full backup every 15 days), RTO / service SLA ≤ 4 h** | — | Approved 2026-12-13 (supersedes the 2026-12-10 RPO ≤ 15 min) |
| OPS-7 | Backup retention | **7-day retention of full backups; no WAL/PITR unless separately budgeted and contracted** | — | Approved 2026-12-13 (supersedes the 2026-12-10 35-day PITR and monthly backup) |
| OPS-8 | Data retention | Documents: soft-delete for 30 days, then physical deletion after **N days (owner or legal)**. Audit records ≥ 5 years (confirm with legal). Logs 30–90 days, no PII | — | Approved 2026-12-10 |
| OPS-9 | Deployment | GitHub Actions: automatic to staging, manual approval to production | — | Approved 2026-12-10 |
| OPS-10 | Owner inputs | **Derived from legacy (2026-12-10):** jurisdiction **Venezuela**. 54 of 91 companies have `id_pais` = Venezuela, currency `VEF`, phone prefixes 041x/0212; the other countries are the first entries of the country list (test data). Venezuela has no general data-protection statute; the Constitution (art. 28, habeas data) applies, and the 10-year prescription of labor claims (LOTTT art. 51) suggests keeping HR and payroll records ≥ 10 years after termination. **Confirm both points with legal counsel.** Cost baseline: the legacy runs on low-cost shared hosting. **Resolved 2026-12-13:** monthly budget ceiling **USD 20/month all-inclusive**; on-call/break-glass operator **Alex Campos Velazquez**. | No additional region, managed failover or warm standby is budgeted under OPS-1/OPS-7 | Resolved 2026-12-13 (budget, operator) |

### 12.5 G-EVID — Migration reports (proposed closure)

The reports now exist in `docs/migration/evidence/G-EVID_MIGRATION_REPORT_2026-12-10.md`:
- 74 tables, 1,111 columns and 19,078 rows, matching `MIGRATION_PLAN.md` §2.2.
- 124 INSERT statements, 0 rejected tuples and 0 invalid UTF-8 bytes.
- Dispositions of 41 keep / 33 archive, matching the signed map.
- 0 mojibake cases.
- 544 zero-date rows across 7 columns.
- Orphans in 27 of the 76 inferred foreign keys.
- 65 float/double columns, including salaries.
- 1,138 rows on tenant 0, 507 on tenant 83 and 6 on tenant 1.

**Approved 2026-12-10: G-EVID is resolved.** The follow-ups below were approved as recommended and do not block Slice 2.

**Scope clarification (A-005, 2026-12-13).** This row resolves the **G-EVID evidence pack** only. It does not authorize a production load or cutover; the separate production-load/cutover authorization remains open under H-03. Where `CUTOVER_RUNBOOK.md` writes “G-EVID production-load authorization”, it means that separate authorization, not a re-opening of the evidence pack.

| ID | Follow-up | Recommended | Status |
|---|---|---|---|
| GE-1 | Review the 76 inferred foreign keys | Sign them. Confirm that `matriz_beneficios_empresa_detalle.idnivel` references `beneficios_niveles` (100 % match), not `nivel_organizativo` | Approved 2026-12-10 |
| GE-2 | `codempresa` in `auditoria` (2,171 rows, 2020–2023) and `leyes` (3 rows, 2020) cannot be linked to `empresas` | **Evidence (2026-12-10):** neither table is referenced by any current PHP code. The "Leyes y documentos" module uses `documento` (`leyesdocumentos/*.php`). The codes are opaque tokens of 13–32 characters that match no company id, tax code or name, and the two tables share no code. Both are leftovers of a predecessor system; `auditoria` also holds user names. **Recommended: B, change both dispositions to dead/archive** (restorable from the signed snapshot; nothing imported) | Approved 2026-12-10 |
| GE-3 | Zero dates | `NULL` plus `legacy_zero_date = true`, with every substitution logged (§4) | Approved 2026-12-10 |
| GE-4 | `table_reconciliation.owner.csv` records PKs as `NONE_DECLARED` | Correct the evidence field (the PKs are declared in the dump's trailing `ALTER TABLE` block); no disposition changes | Approved 2026-12-10 |
| GE-5 | Disputed dispositions | **Evidence (2026-12-10), PHP reads/writes:** `calculos_beneficios` 3/2, the live benefit-calculation table (`matriz-beneficios`) → **change to keep** (Slice 4 input; see BEN-*). `relaciones_externas` 5/2, a live per-company catalog (`cargos`, `relacion-externa`) → **change to keep**. `tipo_escala_trabajadores_copy` 2/0, read by `empresa` and `escalas`, with **different** bands (`nombre`/`minimo`/`maximo`) from `tipo_escala_trabajadores` (7 reads) → **change to keep**; the owner picks one canonical worker-size catalog in Slice 1/2 and maps the other. `menu_sub_level_2` (8 rows) and `menu_sub_level_3` (0 rows, currently keep) → **archive both**: navigation is policy-derived (T1-08) and menu content is not migrated | Approved 2026-12-10 |
| GE-6 | Target types | Money as `numeric(18,2)` (never float); char(1) mapped to boolean or enum through a signed map; HTML entities decoded in the ETL | Approved 2026-12-10 |

### 12.6 D-09 — User interface (A-004, 2026-12-11)

Added after the 2026-12-10 approvals above, so the statement at the top of §12 does not cover this table: each row is binding only when its own *Status* reads `Approved <date>`.

| ID | Question | Recommended | Alternatives | Status |
|---|---|---|---|---|
| UI-1 | UI stack and hosting | Same-origin React + TypeScript SPA served by `Bplaboral.Web` (backend-for-frontend, cookie session, `/api/v1`, OpenAPI contract, module-by-module replacement) | Separate frontend host with token-based API; keep Razor | Approved 2026-12-11 |
| UI-2 | Sign-in, registration, access-denied and error pages | Stay server-rendered in Razor (already tested for session rotation, throttling and antiforgery; work without JavaScript) | Rebuild them in React | Approved 2026-12-11 — alternative: rebuild them in React (§5) |
| UI-3 | Visual reference and component library | **Mantis (MIT, CodedThemes) as visual inspiration only; MUI 9.6.0 (MIT) + Emotion 11.14.x (MIT) adopted under A-006; no Mantis code, markup, assets, demo data, branding, logos or routes copied; Public Sans (OFL) self-hosted** | Buy a license and reuse template code; keep the Atelier reference | Approved 2026-12-14 — supersedes the Atelier reference (A-006) |
| UI-4 | Theme scope | **Single pastel light theme, verified WCAG 2.2 AA; no dark theme and no runtime customizer** | Dark mode; several schemes; user customizer | Approved 2026-12-14 — supersedes the dark-mode option (A-006) |
| UI-5 | Chart library | Project-owned accessible SVG charts, or a library proven compatible with `style-src 'self'`, always with a table alternative | Any library that needs a CSP exception (not allowed without an amendment) | Approved 2026-12-11 |
| UI-6 | Razor fallback window | Keep each module's Razor screen as a fallback until the owner accepts its React replacement; then redirect and delete after a tested release | Delete Razor screens as soon as the React screen ships | Approved 2026-12-11 — alternative: the Razor UI is not maintained and is not a fallback; each view is deleted when its React screen ships (§8) |
| UI-7 | Currency shown for legacy amounts (`VEF`) | Show the stored currency code as recorded; any `VEF`→`VES` conversion is a separate signed formula decision | Convert on display | Approved 2026-12-11 |
| UI-8 | Frontend toolchain pins (Node LTS, package manager, React, TypeScript, Vite, router, test tools) | Exact versions recorded in ADR 0003, with lockfile and `engines`/`.nvmrc` | — | Approved 2026-12-11 |
