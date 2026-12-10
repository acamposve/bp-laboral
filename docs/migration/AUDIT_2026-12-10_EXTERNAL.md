# External Audit — BPlaboral .NET Migration

| Field | Value |
|---|---|
| Date | 2026-12-10 |
| Auditor role | Independent external reviewer (code, security, process) |
| Scope | Whole repository at `b342cd5` (`main` + T1-12) **plus** the uncommitted T1-13 working tree on `feat/t1-13-glossary-links-documents` |
| Out of scope | `Legacy/` tree (not versioned by design), production environment, live data, D-08 hosting |
| Method | Read governing docs (constitution, plan, backlog, prior audits); static review of `src/` and `tests/`; Release build; test run of the working tree **and** of a clean `HEAD` worktree for comparison; GitHub PR history |

> No production data, credentials, or PII were accessed or reproduced in this report.

---

## 1. Executive summary

The project has an **unusually strong engineering foundation for its age** (≈3 days, 52 commits, 36 PRs). The governance model (binding constitution, signed decision gates, ADRs), the CI quality gates, and the security baseline (default-deny authorization, explicit-policy enforcement, PBKDF2, antiforgery, sanitized errors, PII-redacting logs) are well above typical for a migration at this stage.

However, the audit found **two classes of problem that the existing test suite does not catch**:

1. **Things that are tested in isolation but broken when wired together** — the legacy-route authentication check runs before authentication, the data-protection key ring is validated but never used, and the role→permission mapping means most "delivered" Slice 1 features are unreachable by any real customer user.
2. **The uncommitted T1-13 work is not ready to merge** — it breaks 12 existing/new tests, relies only on EF global query filters for tenant isolation (which the constitution forbids), models the glossary in a way that conflicts with signed decision D-06, and has a Content-Disposition bug that will 500 on Spanish file names.

There is also a **process risk**: every PR is authored and self-merged by the same account within 3–6 minutes, with zero reviews, on PRs of up to ~1,900 lines. The CI gates are good, but they cannot detect the integration-level defects above.

### Verdict

| Area | Rating |
|---|---|
| Governance & documentation | **Strong** (with a volume/maintainability caveat) |
| Architecture & layering | **Good** |
| Security baseline (design) | **Good** |
| Security baseline (as wired) | **Needs correction** — 3 high findings |
| Tenant isolation | **Good in merged services; regressed in T1-13** |
| Testing & CI | **Strong gates, gaps at integration level** |
| Delivery process | **Needs correction** — no independent review |
| T1-13 (uncommitted) | **Not mergeable** |

---

## 2. What has been done well

### 2.1 Governance and traceability
- **`constitution.md`** is a genuinely binding, specific document: layering rules, tenancy rules, "PHP is functional reference, not a template", synthetic-only fixtures (A-002), and a mandatory *Verification & Blockers* section. Amendments are recorded with date, authority and source.
- **Decision gates D-01…D-08** are tracked with owner, date and status; formula work (D-04/D-05) is correctly kept blocked rather than guessed.
- **ADRs** document the SDK/TFM pin (`net10.0` on SDK `11.0.100`) and the reasoning.
- **The legacy tree is excluded from version control** and the plan/backlog deliberately cite schema facts and counts only — no PII.
- Prior audits (`AUDIT_2026-12-06`, `…_FOLLOWUP`, `…_REMEDIATION`, `MIGRATION_FIDELITY_AUDIT`) show the team acting on findings.

### 2.2 Architecture
- Clean modular monolith exactly as prescribed: `Domain` (pure), `Application` (contracts/policies), `Infrastructure` (EF Core/Npgsql), `Web` (MVC edge), `AppHost`/`ServiceDefaults` (Aspire).
- `ArchitectureTests.cs` enforces dependency direction.
- No generic `IRepository<T>`; EF Core used directly as the constitution requires.
- Rich domain types with private setters and factory methods (`AppUser`, `Company`, `SalaryScale`, `StoredDocument`), and pure domain services for valuation score and grade derivation.
- Composite tenant-consistent foreign keys (e.g. `UserDepartmentAccess`, `UserManagementAudit` → `(TenantId, Id)`) make cross-tenant rows impossible at the database level — an excellent choice.

### 2.3 Build and supply chain
- `TreatWarningsAsErrors`, nullable enabled, latest analyzers, deterministic builds.
- Central package management, **lock files with locked-mode restore in CI**, `NuGetAudit` in `all` mode, and an explicit vulnerability gate.
- Release build verified during this audit: **0 warnings, 0 errors**.

### 2.4 Security design
- **Default deny**: fallback policy requires authentication, and `ExplicitPolicyMiddleware` returns 403 for any controller action that forgets a named policy — a strong safety net, with a coverage test (`ControllerPolicyCoverageTests`).
- Policies generated only from a closed `PolicyCatalog`; the 30 legacy flags are mapping input only.
- Global `AutoValidateAntiforgeryToken`, strict antiforgery cookie, `__Host-` cookie prefixes outside Development, `HttpOnly`, non-sliding 8 h expiry, API paths answer 401/403 rather than redirecting.
- PBKDF2-SHA256 at 210k iterations, fixed-time compare, transparent rehash on login, reset-only gate for legacy credentials (no reversible legacy crypto carried over).
- Per-account lockout (5 attempts / 15 min), trial expiry and status enforced server-side, generic error messages.
- Sanitized exception handler (`server_error`, `no-store`), basic security headers, canonical-host/HTTPS redirect driven only by configuration (no open redirect).
- PII-redacting console logger, allow-listed log fields, W3C trace context, correlation IDs.
- Fail-closed startup configuration validation for deployed environments.

### 2.5 Tenant isolation (merged code)
- Tenant is resolved only from the authenticated principal; malformed/missing tenant claims are rejected by `TenantContextMiddleware`.
- Merged services (`CompanyProfileService`, `UserAdministrationService`, `DepartmentScopeService`, catalog services) apply **explicit** `TenantId` predicates and re-load the actor to verify tenant membership and active status, with global query filters as a second layer — exactly what §5 of the constitution requires.
- User administration has role ceilings, self-escalation and self-deactivation protection, last-platform-admin protection, and an audit trail.
- Multi-row writes (registration, onboarding, scale replacement) use explicit transactions inside the execution strategy.

### 2.6 Testing and CI
- Seven test axes: unit, PostgreSQL integration, web, golden-master, ETL determinism, tenant-access matrix, accessibility (Playwright + axe).
- CI runs secret scan, PII scan, signed table-disposition check, vulnerability audit, **migration drift check**, backup/restore drill, `dotnet format --verify-no-changes`, Debug + Release builds, and tests.
- **`BPLABORAL_REQUIRE_POSTGRES=1` plus `verify_trx_results.py`** ensure CI can never go green with skipped database tests — a rare and valuable control.
- Evidence artifacts uploaded with 14-day retention.

---

## 3. Findings that need correction

Severity: **Critical** (exploitable or data-loss), **High** (security/correctness defect in shipped code), **Medium** (defect or gap with limited impact), **Low** (hygiene/maintainability).

### 3.1 Merged code (`main`)

#### H-1 — Legacy-route authentication check runs before authentication (High, correctness)
`Program.cs` calls `app.UseLegacyRoutes()` **before** `UseRouting()`/`UseAuthentication()`. `LegacyRouteMiddleware` checks `context.User.Identity?.IsAuthenticated`, which is always `false` at that point. Every legacy route marked `RequiresAuthentication` (e.g. `/dashboard` → `/panel`) therefore returns **401 for signed-in users**, breaking old bookmarks for the people who use them.
`LegacyRouteMiddlewareTests.SessionRoute_RequiresAuthenticationBeforeRedirecting` sets `HttpContext.User` by hand, so it passes while the real pipeline fails.
**Fix:** move `UseLegacyRoutes()` after `UseAuthentication()` (keeping it before MVC), and add a `WebApplicationFactory` test with an authenticated cookie.

#### H-2 — Data-protection key ring is validated but never configured (High, security/operability)
`DataProtection:KeyRingPath` is required in deployed environments (`RuntimeConfigurationValidationExtensions`), and `ENVIRONMENT_MATRIX.md` promises "missing/unwritable: startup fails". But nothing calls `AddDataProtection().PersistKeysToFileSystem(...)` or `SetApplicationName(...)`. Keys stay in the default per-machine/per-container location, so:
- auth and antiforgery cookies are invalidated on every container restart/redeploy;
- multi-instance deployments cannot read each other's cookies;
- writability is never checked.
**Fix:** wire `AddDataProtection()` with the configured path and application name, protect keys at rest (D-08 secret store), and add a test asserting the configured repository is used.

#### H-3 — Role→permission mapping makes most delivered Slice 1 features unreachable (High, functional/authorization design)
`UserClaimsFactory` grants customer and trial users only `Profile.*` and `Companies.*`. Platform administrators get every non-admin-only permission, but most services (`UserAdministrationService`, `DepartmentScopeService`, the T1-13 services) refuse any tenant that is not `Customer`. The result:
- no customer user can manage users, departments, documents, links or glossary (T1-09, T1-10, T1-13);
- these features only work for a `PlatformAdmin`-role user who sits inside a customer tenant, which mixes the platform-wide and tenant-admin roles.

The backlog marks T1-09/T1-10 as "delivered" based on service-level tests that inject claims directly, so the gap has not been noticed.
**Fix:** introduce an explicit tenant-administrator role (or a permission-grant table) mapped through the signed D-07 catalog; derive claims from it; add end-to-end tests that log in as each role and call each feature.

#### H-4 — Permissions and status are frozen in the cookie for 8 hours (High, security)
Claims are computed once at login, and there is no `OnValidatePrincipal`/security-stamp check. A user who is deactivated, demoted, locked or whose trial expires **keeps full access until the cookie expires** (up to 8 h). Logout only clears the client cookie, so a stolen cookie stays valid.
**Fix:** store a security stamp/session version on `AppUser`, validate it in `CookieAuthenticationEvents.OnValidatePrincipal` (cached for a short interval), and bump it on role/status/password change.

#### M-1 — No IP/global login throttling; user enumeration through timing (Medium, security)
- Lockout is per account only. There is no ASP.NET Core rate limiter on `/cuenta/iniciar-sesion` or `/cuenta/registro`. That allows credential stuffing across many accounts, deliberately locking a victim's account, and creating trial tenants in bulk (each registration creates a tenant).
- `AuthenticationService` returns immediately for unknown emails and blocked accounts, but runs PBKDF2 (~100 ms+) for real ones, so response time reveals which accounts exist.
**Fix:** add `AddRateLimiter` partitioned by IP and by normalized email; run a dummy hash verification on every early-exit path; consider CAPTCHA/e-mail verification for trial registration (A-003 mentions verification).

#### M-2 — Platform-admin flag disables every global query filter (Medium, defence in depth)
All query filters start with `this.isPlatformAdmin || …`. Combined with H-3 (platform admins working inside customer tenants), any query that relies on the filter alone returns **all tenants' rows** to that user. Merged services add explicit predicates, so this is latent in `main`, but it becomes a real leak in T1-13 (see T-2).
Also, `HttpTenantContextAccessor` treats both `Role=PlatformAdmin` and a `platform_admin=true` claim as admin, while authorization policies only accept the role. Two sources of truth for the same privilege should be reduced to one.

#### M-3 — No optimistic concurrency (Medium, data integrity)
No entity has a concurrency token (`xmin`/row version). Concurrent edits to company profile, users or scales overwrite each other silently ("last write wins"), including in audited fields.
**Fix:** map PostgreSQL `xmin` as a concurrency token on mutable aggregates and return 409 on conflict.

#### M-4 — No Content-Security-Policy / HSTS preload settings (Medium, security)
Headers include `nosniff`, `X-Frame-Options`, `Referrer-Policy` and `Permissions-Policy`, but no CSP. For a Razor app with little JavaScript, a strict CSP (`default-src 'self'; frame-ancestors 'none'; object-src 'none'`) is low-cost, high-value protection.

#### M-5 — Delivery process has no independent review (Medium, process)
PRs #33–#36 (359–1,924 added lines each) were authored and merged by the same account **3–6 minutes after opening, with 0 reviews**. The constitution relies on an "owner sign-off" model, but in practice the implementer, approver and merger are the same person (with AI agents generating most of the code). H-1, H-2 and H-3 are exactly the kind of cross-cutting defects a second reviewer catches.
**Fix:** require at least one approving review in branch protection (or an independent AI + human review step), and require end-to-end evidence before a task is marked "delivered" in the backlog.

#### L-1 — Missing `.gitattributes`; one test fails on Windows (Low)
`SyntheticDatasetGeneratorTests.GenerateAll_IsDeterministicAndUsesOnlySafeSyntheticValues` fails locally on Windows because of CRLF (`"\r"` found in generated JSON), on clean `HEAD` as well. Git also warns about LF→CRLF conversion on several source files. CI (Linux) hides this.
**Fix:** add `.gitattributes` (`* text=auto eol=lf`) and generate fixtures with explicit `\n`.

#### L-2 — Documentation volume and drift (Low)
About 6,700 lines of migration docs, with a single 1,456-line backlog whose "Changes made" header is one paragraph thousands of characters long. Status claims are duplicated across the constitution, plan and backlog (for example, the plan still says "252 backend cases"; the working tree now has ≈300). The constitution still refers to a non-existent `platform/` Laravel scaffold.
**Fix:** move change history to a CHANGELOG, keep one source of truth for status, and resolve the `platform/` reference.

#### L-3 — Minor code observations (Low)
- `PermissionAuthorizationHandler` XML doc says it also accepts the platform-admin role; the code does not (the code is the safer one, so fix the comment).
- `UserClaimsFactory` comment says customers "can only manage their profile" but also grants `Companies.*`.
- Controllers resolve services through `IServiceProvider.GetService` (service locator) so the app can run without a database. Consider registering a "persistence unavailable" implementation instead, so that dependencies are explicit.
- `TenantContextMiddleware` returns a bare 403 with no body or logging. Add a safe log event for security monitoring.

### 3.2 Uncommitted T1-13 work (glossary, links, documents)

Test run of the working tree: **Unit 108/108 ✅, Web 93 passed / 6 failed, Integration 19 passed / 6 failed / 50 skipped (no local PostgreSQL), Harness 23/24 (L-1)**. On clean `HEAD`, Web and Integration are fully green, so **all 12 new failures come from T1-13**.

#### T-1 — T1-13 breaks the build gate (High, blocking)
- `IdentityServiceCollectionExtensions` makes `Storage:DocumentsRoot` mandatory via `ValidateOnStart` whenever a connection string exists. Every web test that configures a database (`ReadinessEndpointTests`, `ReadinessProbeResourceTests`, the new `ContentEndpointTests`) now fails at host start.
- `ContentServicesTests` has two public constructors (xUnit refuses to run it).
- `BplaboralDbContextModelTests` still expects 14 entity sets (now 17).
- The new web test project additions and `RuntimeConfigurationValidation` / `ENVIRONMENT_MATRIX.md` do not document the new setting.

#### T-2 — Tenant isolation relies only on global query filters (High, security)
`DocumentService`, `GlossaryService` and `InterestLinkService` query `StoredDocuments`, `GlossaryEntries` and `InterestLinks` **without an explicit `TenantId` predicate** (e.g. `OpenAsync`, `DeactivateAsync`, `ListAsync`, `UpdateAsync`). This violates constitution §5 ("query filters may be a safety net, not the sole control") and departs from the pattern every merged service follows. Combined with M-2, a `PlatformAdmin`-role user in a customer tenant can **list, download and deactivate other tenants' documents** (the `IsCustomer` check passes because the tenant kind is `Customer`).
**Fix:** add `candidate.TenantId == tenant.TenantId` to every query, and add an integration test with a platform-admin principal in tenant A reading tenant B's document by ID.

#### T-3 — Glossary model conflicts with signed decision D-06 (High, domain)
The constitution (§3, D-06) and `MIGRATION_PLAN.md §348` classify `glosario` as one of the **four shared catalogs owned by tenant 83, read-only for customers** (55 of 57 legacy rows are on 83). T1-13 implements the glossary as a **per-customer, customer-editable** table with no shared rows. That is a material semantic conflict. Under §4 the slice should stop and ask the owner, not pick an interpretation.
**Fix:** either serve the glossary from the shared-catalog mechanism (T1-11/T1-12), or record an owner decision that supersedes D-06 for the glossary before merging.

#### T-4 — Download fails for non-ASCII file names (Medium, correctness)
`DocumentsController.Download` writes `Content-Disposition: attachment; filename="<original>"` by hand. Kestrel rejects non-ASCII header values, so any file named with `ñ`, `á` or `é` (common in a Spanish-first app) fails with a 500. **Fix:** use `ContentDispositionHeaderValue` with `FileNameStar` (RFC 5987), or pass `fileDownloadName` to `File(...)`.

#### T-5 — File and database writes are not atomic; no retention (Medium, data integrity)
- The file is written before `SaveChangesAsync`. If the database write fails, an orphaned file remains.
- `ReplaceAsync` uploads the new document and deactivates the old one in two separate saves with no transaction.
- `IDocumentFileStore.DeleteAsync` is never called. Deactivated documents stay on disk forever, with no retention policy (D-08).
- Upload, replace and deactivate are **not audited**, unlike user and company changes.

#### T-6 — Upload validation gaps (Medium, security)
- Magic-byte checks cover only PDF, PNG and JPEG. `text/*`, CSV and all Office types are accepted on the client-declared type alone. Legacy `application/msword` and `application/vnd.ms-excel` (macro-capable) are on the allowlist.
- CSV downloads open in Excel. Consider CSV-injection guidance or `text/plain` on download.
- `[RequestSizeLimit(10 MiB)]` is hard-coded while `Storage:MaxFileSizeBytes` is configurable. The two can disagree, and multipart overhead means a file near 10 MiB is rejected by the request limit before the policy check runs.
- No malware scanning hook, which the T1-13 acceptance criterion implies ("no executable upload").
- `ResolveActorUserId` falls back to `0` instead of rejecting the request.

#### T-7 — Domain guard bypassed by a fabricated entity (Low, design)
The services build `Tenant.CreateCustomer(tenant.TenantId, "owner")` only to satisfy the `StoredDocument.Create(Tenant owner, …)` / glossary / link guard that "the owner is a customer". The guard therefore checks an object the caller just made up from claims, so it proves nothing. Pass a `tenantId` and enforce the rule in the application layer, or load the real `Tenant`.

#### T-8 — Incomplete against T1-13 acceptance criteria (Medium, scope)
Not present: mapping/quarantine of existing `uploads/` files (ETL), the A11Y file-input/list test, safe logging of upload events, and a reachable UI or permission grant for customers (H-3).

---

## 4. Prioritised remediation plan

| # | Action | Findings | Effort |
|---|---|---|---|
| 1 | Do not merge T1-13 until T-1, T-2, T-3 are resolved; add explicit tenant predicates and an owner decision on the glossary | T-1…T-3 | S–M |
| 2 | Move `UseLegacyRoutes` after authentication and add a pipeline-level test | H-1 | XS |
| 3 | Wire `AddDataProtection` to the configured key ring and application name | H-2 | S |
| 4 | Add security-stamp revalidation of the cookie principal | H-4 | S |
| 5 | Define a tenant-admin role / permission grants and add login-to-feature E2E tests | H-3 | M |
| 6 | Add rate limiting and constant-time login paths | M-1 | S |
| 7 | Require one independent review per PR; "delivered" requires E2E evidence | M-5 | XS |
| 8 | Fix Content-Disposition; make the document write atomic and audited; add retention | T-4, T-5 | S |
| 9 | Add `xmin` concurrency tokens; add CSP | M-3, M-4 | S |
| 10 | Add `.gitattributes`; consolidate docs/status | L-1, L-2 | XS |

---

## Verification & Blockers
- Commands and results:
  - `dotnet build BPlaboral.slnx -c Release` (working tree) — PASS (0 warnings, 0 errors)
  - `dotnet test BPlaboral.slnx --no-build -c Release --filter "Category!=Accessibility"` (working tree) — FAIL: Unit 108/108 passed; Web 93 passed / 6 failed / 1 skipped; Integration 19 passed / 6 failed / 50 skipped; TestHarness 23 passed / 1 failed
  - Same build + test on a clean `HEAD` (`b342cd5`) worktree — Unit 64/64, Web 92 passed / 1 skipped, Integration 21 passed / 50 skipped, TestHarness 23/24 (CRLF failure, L-1)
  - `gh pr view 33..36` — 0 reviews each; merged 3–6 minutes after creation by the author
- Unverified assumptions:
  - PostgreSQL integration tests were skipped locally (no `BPLABORAL_TEST_POSTGRES`); their behaviour is taken from CI configuration, not observed here.
  - H-1 was established by reading the pipeline order and the test. It was not reproduced against a running host.
  - T-4 relies on documented Kestrel behaviour for non-ASCII header values. It was not reproduced.
  - Accessibility and frontend-browser workflows were not executed.
- Open decision gates blocking completion:
  - D-06 interpretation for the glossary (T-3) needs an owner decision before T1-13 can merge.
  - D-08 (hosting, secret store, retention) blocks the final shape of H-2 and T-5.
