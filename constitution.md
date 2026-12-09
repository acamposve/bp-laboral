# BPlaboral Migration Constitution

**Purpose:** Binding engineering guidance for migrating BPlaboral from the legacy PHP/MySQL application to .NET and PostgreSQL.
**Updated:** 2026-12-08
**Architecture choices confirmed by the product owner:** ASP.NET Core MVC with Razor; Aspire-orchestrated modular monolith.
**Target framework:** `net10.0` (compiled with .NET SDK `11.0.100`, runtime `10.0.15`) — pinned in `global.json` and recorded in ADR 0001 as amended by ADR 0002. Pin the exact SDK/runtime and update them deliberately; changing the target framework still requires an explicit ADR and constitution amendment.

This constitution guides implementation agents, including DeepSeek harness. It does not claim that migration work is complete or that production behavior has been verified.

## 1. Mission and scope

Migrate the existing Spanish-language HR, job architecture, compensation, benefits, and performance application into a maintainable .NET application backed by PostgreSQL. Preserve the business meaning, data, authorization, and observable calculation behavior while delivering a complete responsive UI modernization; do not copy the legacy AdminLTE presentation.

Migration is incremental. Replace functionality in tested vertical slices and retain the legacy application as a controlled fallback until each slice is accepted. Do not start a big-bang rewrite or production cutover.

The current Laravel project under `platform/` is a Phase 0 scaffold for an earlier target decision. The .NET solution is the target from this point forward. Do not silently delete or repurpose the Laravel scaffold, legacy source, dumps, archives, or evidence; keep changes scoped to the requested work.

## 2. Technology and architecture

- Target framework `net10.0`, built with the pinned .NET SDK `11.0.100` and running on runtime `10.0.15`. The SDK and runtime are pinned in `global.json` and in project configuration; the owner decision is recorded in ADR 0001 (as amended by ADR 0002). Do not infer or select a concrete framework version autonomously. Any target-framework bump requires an explicit ADR and constitution amendment. Pin SDK and package versions and update them deliberately.
- Use ASP.NET Core MVC and Razor for the web application. Keep browser-side JavaScript focused on interactions that need it; do not introduce a separate SPA without an approved decision.
- Use .NET Aspire for local application composition, service discovery, health checks, and telemetry defaults. Aspire is orchestration, not a reason to split the product into microservices or a requirement that production use Aspire.
- Build a modular monolith: one deployable web application with explicit business boundaries. Separate deployable services only after an evidenced operational or scaling need and an approved architecture decision.
- Use PostgreSQL with EF Core and the Npgsql provider. EF Core migrations are the schema source of truth; ETL and data repair are explicit, separately testable operations.
- Prefer these boundaries:

  ```text
  src/
    Bplaboral.AppHost/          # Aspire orchestration
    Bplaboral.ServiceDefaults/  # shared Aspire health/telemetry defaults
    Bplaboral.Web/              # MVC, Razor, HTTP, authentication, authorization
    Bplaboral.Application/      # use cases, orchestration, transactions
    Bplaboral.Domain/           # business rules and value objects; pure .NET
    Bplaboral.Infrastructure/  # EF Core, PostgreSQL, storage, imports/exports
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

Domain rules, authorization policies, and calculation outputs require strict behavioral parity with verified legacy behavior and explicit owner sign-off before a vertical slice is accepted. URL structure, Razor views, and UI task workflows may be modernized; any breaking URL change must have an explicit old-to-new mapping and redirect/compatibility behavior, and any workflow change must be logged with its rationale and owner approval.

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
- Require anti-forgery protection for browser state-changing requests, server-side validation, context-appropriate output encoding, parameterized database operations, secure session settings, login throttling, and non-sensitive error messages.
- Store user uploads outside the public web root with randomized names, tenant ownership checks, size/type validation, authorization on download/delete, and safe logging. Do not trust a client filename or extension.
- Keep personal, salary, credential, session, and tenant data out of committed fixtures and reports unless explicitly sanitized and approved.
- Use **synthetic-only** fixtures for all unit, integration, and web tests; there is no anonymization path (amendment A-002). Never paste real production/dump rows, personal records, or credentials into prompts, logs, or committed artifacts.

## 6. UI and accessibility

- Redesign the interface around task workflows, not the legacy visual layout. Preserve parity of meaning, not parity of markup.
- Domain rules, authorization policies, and calculation outputs remain subject to strict parity and owner sign-off. Razor views and UI task workflows may be modernized; record and obtain approval for workflow changes. Map and redirect any breaking URL changes explicitly.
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
- **Browser and accessibility tests:** responsive key flows, keyboard support, and automated accessibility scans.
- **Security and privacy tests:** cross-tenant isolation, file access, and absence of secrets/PII in logs and committed artifacts.
- **Test data:** every unit, integration, and web test uses synthetic-only fixtures (amendment A-002); real production/dump rows, personal records, and credentials must never be copied into prompts, logs, or committed artifacts.

A task is not complete because code compiles or a page renders. State exactly which checks ran, their results, and what remains blocked. Never mark a production or data-migration gate complete based only on static analysis or a stale snapshot. Every agent planning or implementation report must end with the `Verification & Blockers` format defined in Section 9.

## 8. Migration and cutover discipline

- Migrate one coherent module at a time. URL structure may be modernized; map every breaking legacy URL to its new route and provide an explicit redirect or compatibility behavior. Log and obtain approval for workflow changes.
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
| D-04 | Salary-band, percentile, indicator/regression, benefits, performance, and historical-period formulas and rounding | **Partially approved for T2-08** — integer/no-rounding and max-1000 only; other formulas open | Alex Campos Velazquez | 2026-12-06 |
| D-05 | Meaning of monthly income versus annual package and any salary-frequency conversions | Open | — | — |
| D-06 | Shared catalog visibility and mutation rules for tenant 83; classification and disposition of tenant 0 records | **Approved 2026-12-08** — 83 operational rows and 0/1 are admin-only reference/test data; four shared catalogs read-only to customers; incomplete 83 accounts restricted | Alex Campos Velazquez | 2026-12-08 |
| D-07 | Exact legacy permission-to-policy mapping and trial/registration behavior | **Approved 2026-12-08** — resource/action default deny replaces the 30-flag model; 30 flags are mapping input; trial least-privilege/server-enforced; modern password migration | Alex Campos Velazquez | 2026-12-08 |
| D-08 | Production hosting, deployment, queue/session/cache services, retention, recovery-point, and recovery-time objectives | Open | — | — |

Existing documentation was written for a Laravel target in places. This constitution supersedes Laravel-specific technology decisions, but does not erase useful legacy findings, domain evidence, security findings, fixtures, or data-migration gates. Update conflicting plans/ADRs as part of the relevant migration work and record new decisions rather than silently treating old Laravel choices as .NET requirements.

## 11. Amendment record

Amendments are appended here; the amended text above is the governing text from the recorded date. Superseded wording is preserved in the decision history of the referenced ADR rather than deleted.

| ID | Date | Authority | Section(s) | Amendment | Source |
|---|---|---|---|---|---|
| A-001 | 2026-12-06 | Product owner (session decision) | Header `Target framework`; §2 first bullet | Resolved the `[PINNED_NET_LTS_VERSION]` placeholder introduced before the pin existed. The pinned toolchain is now: **.NET SDK `11.0.100`** in `global.json` (`rollForward: latestPatch`, `allowPrerelease: false`), **target framework `net10.0`**, **runtime `10.0.15`**. The owner superseded the earlier SDK `10.0.115` decision; the target framework was deliberately **not** changed. SDK pin history: ADR 0001 (superseded pin) → ADR 0002 (current pin). | `docs/adr/0002-sdk-11-0-100-pin.md` |
| A-002 | 2026-12-06 | Product owner (session decision) | §5 (fixtures, credentials); §7 test data; §8 legacy handling; §9 rule 9 | **Three binding rules.** (1) **The legacy tree is never versioned:** `Legacy/` is migration reference material only, excluded from version control, and every credential or sensitive datum it contains must be purged at migration decommission. (2) **Synthetic-only fixtures:** the "irreversibly anonymized" alternative is withdrawn; there is no anonymization path, and any task title implying one is corrected. (3) **D-06/D-07 remain Open:** no "baseline recorded" state is authoritative without a signed owner decision in §10. | `docs/migration/AUDIT_2026-12-06.md` §6 |
| A-003 | 2026-12-08 | Product owner | §3 (tenant reference/test; permissions; correction principle); §5 (identity/trial); §10 (D-02/D-06/D-07) | **Five binding rules.** (1) PHP is functional reference only; confirmed defects are corrected in C# and covered by tests; legacy inconsistent values are audit/reference only. (2) Resource/action policies with default deny replace the 22+8/30-flag model; legacy flags are mapping input only. (3) `83` operational rows and tenants `0`/`1` are admin-only test/reference data; only the four shared catalogs are customer-readable (controlled, read-only); incomplete `83` accounts get no broad access. (4) Registration/trial: 30 days, least-privilege defaults, server-side status/trial/verification, session rotation, antiforgery, safe errors, modern password hash; no reversible storage. (5) D-02/D-06/D-07 are resolved; D-04/D-05 (later-module formulas) and D-08 (production) remain open. | `MIGRATION_PLAN.md` §3.4/§3.5/§3.9/§6.5; `MIGRATION_FIDELITY_AUDIT_2026-12-07.md` |

**Effect of A-002 on task definitions (historical; D-06/D-07 status superseded by A-003):** `TASK_BACKLOG.md` T0-08 is retitled to drop the "anonymization toolkit"; `SYNTHETIC_FIXTURES_SPEC.md` §10 is resolved in favour of synthetic-only; `MIGRATION_PLAN.md` no longer describes a D-06/D-07 baseline as recorded.

**Deliberately unchanged by A-001:** target framework `net10.0`, EF Core `10.0.15`, Npgsql provider `10.0.4`, Aspire `17.0.1`, test packages, central package management, lock-file policy, and the upgrade rules that require a new ADR. A move to `net11.0` remains a separate decision requiring its own ADR and a further amendment to this constitution.

**Observed discrepancies recorded, not resolved here** (each needs its own owner decision; none of them is closed by this amendment):

- §1 refers to "the current Laravel project under `platform/`". No `platform/` directory exists in the repository as of 2026-12-06. The retention instruction still stands; the disposition of the reference itself is pending an owner decision.
- **Superseded 2026-12-08 by A-003:** D-06 and D-07 are Approved; the D-02/D-06/D-07 decisions are recorded in `MIGRATION_PLAN.md` §6.5 and A-003. The 2026-12-06 note above is retained as history.
