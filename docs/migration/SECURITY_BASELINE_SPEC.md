# Security and Identity Baseline Specification (T0-10 Preparation)

| Field | Value |
|---|---|
| Status | **Preparation — control specification only; no application code** |
| Date | 2026-12-05 |
| Scope | Target ASP.NET Core MVC/Identity security controls mapped to legacy findings SEC-01…SEC-12 |
| Related | `constitution.md:102-113`; `MIGRATION_PLAN.md` §2.10, §3.5, §6.4; `TASK_BACKLOG.md` T0-10 |
| Gate status | T0-10 remains **Blocked (D-07 for policy names)**; G-NET resolved (ADR 0002, SDK `11.0.100` / `net10.0`) |
| Changes authorised | None to source, schema, `.NET` projects, production data, or legacy evidence |

> **No secrets or PII.** This specification contains no passwords, password hashes, keys, tokens, connection strings, real people, real accounts, or production rows. Secret placeholders such as `[SECRET_REF:...]` are references, never values.

> **No policy inference.** D-06 (tenant `83`/`0`) and D-07 (22+8 permissions and trial/registration) remain open. Controls below are target security requirements; they do not decide those policies.

## 1. Purpose and non-goals

**Purpose:** define the target security baseline for the .NET application and show how each legacy finding is closed, mitigated, or explicitly deferred to an owner decision.

**Non-goals:**

- Not an implementation. No `.NET` project, middleware, policy, migration, or configuration file is created here.
- Not an authorization mapping. The 22+8 permission mapping is blocked by D-07; all 30 legacy flags remain preserved.
- Not a tenant policy. Shared catalog `83` and unassigned `0` behavior is blocked by D-06.
- Not a production deployment or secret-store selection. Hosting, retention, RPO/RTO, and secret-store choice are blocked by D-08.
- Not a claim that legacy behavior is safe or verified.

## 2. Security principles

1. **Server-side enforcement:** every route, action, query, export, upload, download, and background operation enforces authentication and authorization on the server. Menu hiding is not authorization.
2. **Deny by default:** unauthenticated users get no data; unknown/legacy permission flags do not grant access; new endpoints start closed.
3. **Least privilege:** users, services, CI jobs, and migration workers receive only the permissions required for their task.
4. **Fail closed:** missing/invalid security configuration stops startup or rejects the request rather than falling back to insecure defaults.
5. **Defense in depth:** tenant scope in application queries, EF filters as a safety net, resource-based authorization, and database constraints.
6. **No secret/PII exposure:** secrets come from approved secret storage; logs, errors, docs, fixtures, and telemetry are PII-safe.
7. **Secure defaults:** secure cookies, HTTPS/HSTS, antiforgery, validated input, output encoding, parameterized data access, rate limiting, and generic errors.
8. **Auditability:** security-relevant events are recorded in a structured audit trail that does not depend on legacy `auditoria`, `log_operaciones`, or `token`.

## 3. SEC-01…SEC-12 mapping

| ID | Legacy finding and evidence | Target ASP.NET Core control | Required verification | Open decision / note |
|---|---|---|---|---|
| **SEC-01** | Passwords are reversibly encrypted with hardcoded key/IV constants, not hashed (`login/class.crud.php:4-6`, `:25-41`; duplicated across modules). Values not reproduced. | ASP.NET Core Identity with a supported password hasher for all new credentials. No reversible password column. A single isolated legacy-verification component in Infrastructure; key from secret storage; immediate rehash after successful verification; legacy component disabled by default and removed on approved sunset. | Synthetic legacy vector verifies once; successful login upgrades to Identity hash; no reversible storage; no secret/key in logs; bridge disabled unless explicit config; remaining-account metric. | Key custody/rotation: T0-11; account/trial policy: D-07; production secret store: D-08. |
| **SEC-02** | Login does not check `usuarios.status`; blocked users can authenticate (`login/class.crud.php:52-58`). | Identity `SignInManager` + explicit active-status check before sign-in; lockout and rate limiting; generic failure messages. Inactive/blocked users cannot obtain a session even with valid credentials. | Inactive user rejected; lockout after configured failures; no account enumeration; audit event recorded. | D-07 for trial/account lifecycle; D-08 for production policy values. |
| **SEC-03** | Session cookie lifetime 7200 s; no session ID regeneration; login does not rotate session (`layouts/session.php:2-8`). | Secure cookie authentication: `HttpOnly`, `Secure`, `SameSite`, explicit idle/absolute expiration; session ID/security stamp rotation on authentication and privilege change; logout invalidates the session; data-protection keys persisted outside the app process. | Session fixation test; cookie flags asserted; timeout/logout invalidation; key-ring persistence/restart test. | Cookie policy values may be tuned by environment; production requires HTTPS and D-08 hosting. |
| **SEC-04** | No CSRF token in legacy state-changing forms; mutations rely on the session cookie (`SEC-04`). | Global antiforgery validation for unsafe methods; Razor form tag helper tokens; AJAX header token; no state change on GET; SameSite cookies as defense in depth. | Missing/invalid token rejected; cross-site form blocked; GET mutation rejected; token validated server-side. | None for baseline; D-08 for edge/proxy cookie behavior. |
| **SEC-05** | Section/menu-level authorization; generic save endpoints use generic flags, allowing cross-category writes (`departamentos/save.php:2`; `cargos/save.php:2`; `cargos/savedescripcion.php:4`; `empresa/save.php:2`). | Endpoint/action policies with explicit policy names; resource-based authorization for each object; no menu-only checks; separate admin/workshop policies; default-deny fallback policy. | Matrix of every route/action × allow/deny; cross-category write rejected; missing grant yields 403/404; legacy 30 flags remain represented. | **D-07** for the 22+8 mapping and policy names; **D-06** for tenant/shared scope. |
| **SEC-06** | IDOR: department, user, and cargo update/delete accept object IDs without a tenant predicate (`departamentos/class.crud.php:110-160`; `usuarios/class.crud.php:212-248`; `cargos/class.crud.php:242-250`). | Tenant-scoped queries plus resource authorization; every object ID validated against the authenticated principal/tenant; cross-tenant IDs return 404/403 without existence leakage; no unscoped `Find(id)` path. | Cross-tenant read/update/delete/export tests; ID substitution tests; unauthorized IDs do not leak existence. | **D-06** for `83`/`0`; D-07 for permission combinations. |
| **SEC-07** | SQL injection surface: comma list concatenated into `IN (...)`, dynamic column names (`p_departamentos`; `edit_revison`), dynamic table/column concatenation (`cargos/class.crud.php:504-515`, `:1231-1268`; `matriz-resultados/class.crud.php:2486-2575`; `evaluacion_desempeno/class.crud.php:490-499`). | EF Core parameterization and LINQ; validated ID collections; allow-listed sort/column names mapped to typed expressions; no raw string concatenation; `FromSqlInterpolated`/parameters only where raw SQL is justified; database permissions least privilege. | Injection payload tests for IDs, filters, sort, and column-like inputs; no dynamic SQL string built from user input; query plan/parameter capture. | None; D-07 controls permission inputs, not SQL safety. |
| **SEC-08** | Uploads use client filename under the public web root with no size/type/name validation (`leyesdocumentos/class.crud.php:58-82`). | Store outside web root; randomized server-generated names; size/type/content validation; tenant ownership and authorization on download/delete; no client path/extension trust; storage abstraction; malware/scan hook where available; safe logging. | Path traversal, executable upload, oversized, wrong type, cross-tenant download/delete tests; stored path not web-accessible. | **D-06** for tenant/shared file rules; D-08 for storage/retention. |
| **SEC-09** | PDO exception messages echoed to the browser (`login/class.crud.php:135-137`; repeated across modules). | Central exception handling; generic ProblemDetails/error page; no stack traces, SQL, schema, or secret values in responses; correlation ID only; detailed diagnostics to protected logs. | 500/4xx responses contain no schema/exception/secret; logs contain correlation ID and redacted context. | None. |
| **SEC-10** | Registration grants all 29 boolean flags including `p_setup`; trial expiry is client-side only; `status` not enforced at login (`registration/class.crud.php:58-96`; `layouts/header.php:11-32`). | Server-side trial state machine; least-privilege default grants; email verification; status enforcement before sign-in; trial expiry enforced on every authorized request/server-side, not by client alert. | New account receives only approved defaults; expired trial rejected server-side; inactive account rejected; no `p_setup` default. | **D-07** blocks exact trial length, default permissions, verification, and conversion rules. |
| **SEC-11** | Import trusts client-supplied JSON/arrays; no schema validation, transaction, or per-row errors (`matriz-nomina/importar.php:7-22`; `matriz-nomina/class.crud.php:1075-1330`). | Server-side schema validation, size limits, per-row errors, staging/quarantine, explicit transaction per batch, idempotent rerun, no trust in client-computed totals; authenticated/authorized import endpoint. | Malformed/oversized/partial imports; per-row error report; rollback/restart; no partial company/department/job creation. | D-01 for import source; D-04/D-05 for formulas. |
| **SEC-12** | Audit is not trustworthy: `log_operaciones` absent; `auditoria` has 2,171 rows with no PHP writer; `token` table absent (`login/class.crud.php:165-178`). | Structured application audit events for security-relevant actions; append-only retention; actor/tenant/time/action/outcome; correlation ID; PII redaction. Do not recreate `log_operaciones` or `token` from old planning text. Use native Identity tokens only if a slice requires them. | Audit event tests for login, permission change, tenant change, export, upload/download, deletion; no PII in audit; tamper/retention policy. | D-08 for retention/immutability/hosting; D-07 for permission changes to audit. |

## 4. Control requirements by area

### 4.1 Identity and password handling

- New credentials use ASP.NET Core Identity's supported password hasher. Password policy values are configuration, not hardcoded, and are validated at startup.
- Legacy verification is a single, isolated Infrastructure component. It must:
  1. accept only legacy-formatted credentials;
  2. source its key from approved secret storage via `[SECRET_REF:LEGACY_BRIDGE_KEY]`;
  3. be disabled unless explicitly enabled;
  4. upgrade to an Identity hash immediately after successful verification;
  5. increment a rehash/remaining-account metric;
  6. reject on missing/invalid key rather than falling back.
- No source file, configuration file, log, prompt, doc, or test fixture contains a real key, IV, password, hash, or token.
- The legacy bridge is removed on an owner-approved sunset date. No new accounts may use the legacy format.

### 4.2 Session and cookie controls

- Authentication cookies: `HttpOnly`, `Secure`, `SameSite`, explicit name, path, idle/absolute expiration, no sliding without limit.
- Rotate session/security stamp on login, logout, password change, role/permission change, and tenant change.
- Logout invalidates the server-side session/security stamp, not just the browser cookie.
- Data-protection keys persist outside the application directory and are shared only across the intended deployment ring.
- No session identifier in URLs, logs, or telemetry.

### 4.3 Authorization and tenant enforcement

- Use endpoint routing with explicit authorization policies and a default-deny fallback.
- Every tenant-owned query/write includes the authenticated tenant; EF global filters are defense in depth, not the sole control.
- Resource-based authorization covers object IDs, exports, uploads, downloads, and background jobs.
- Department access is a normalized relation, not a comma string. It is additional to tenant authorization.
- **D-06:** shared catalog `83` and unassigned `0` are exceptional kinds. Until the owner decides visibility/mutation/quarantine rules, the target must default to read-only for shared rows and deny unassigned data in customer flows.
- **D-07:** all 30 `p_*` columns are preserved; the target policy names, defaults, and 22+8 partition are not inferred here. Unknown flags deny; the policy catalog must be explicit.

### 4.4 Input, output, and data access

- Validate all input server-side using strongly typed models; reject unknown/invalid values; never trust client IDs, amounts, scores, tenant IDs, or permission flags.
- Encode output contextually; Razor encodes by default; explicit HTML/JS/URL encoding where needed; no raw SQL/HTML concatenation from user input.
- Use EF Core parameterization; allow-list dynamic sort/column names through typed mappings; no string-built `IN (...)`.
- Apply request size limits, JSON depth limits, and import row limits.
- Return generic validation errors; do not echo database/provider messages.

### 4.5 Files and exports

- Files live outside the web root, with randomized server names and tenant ownership metadata.
- Validate size, declared type, and content; do not trust the client filename or extension.
- Authorize download/delete per object and tenant; stream with safe content disposition.
- Exports are tenant-scoped, permissioned, audited, and minimized; no secrets in file metadata.
- Legacy `/uploads/` is not served by the target. Migration of legacy files requires D-01/D-06 and a sanitization/retention decision.

### 4.6 Errors, logging, and audit

- Global exception handler returns a generic error/ProblemDetails payload with a correlation ID; no stack traces, SQL, schema, or secret values.
- Logs redact names, documents, emails, salaries, tokens, keys, connection strings, and request bodies containing sensitive fields.
- Security-relevant events (login success/failure, lockout, permission change, tenant change, export, upload/download, deletion, bridge use) are audited with actor, tenant, time, action, outcome, correlation ID.
- Do not recreate `log_operaciones` or legacy `token`; do not trust `auditoria` rows as a security audit trail.

### 4.7 Browser and transport controls

- HTTPS redirect/HSTS outside local development; secure cookies; no mixed content.
- CSP, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `X-Frame-Options`/`frame-ancestors`, and a restrictive permissions policy.
- Antiforgery on all unsafe methods; SameSite cookies; no state-changing GET.
- Login throttling/rate limiting; account lockout; generic authentication errors.
- No developer exception page, detailed errors, or directory listing outside local development.

## 5. Legacy password bridge protocol (proposed, gated)

1. **Detect:** credential record is explicitly marked as legacy (format/version), not guessed from length.
2. **Verify:** only the isolated bridge verifies with the key referenced by `[SECRET_REF:LEGACY_BRIDGE_KEY]`; missing key or disabled bridge fails closed.
3. **Upgrade:** on success, hash with Identity immediately, store the new hash, clear the legacy marker, update the security stamp.
4. **Rotate:** keys are versioned (`kid`); old keys are decrypt-only during a bounded rotation window; retire after all accounts are rehashed or sunset.
5. **Measure:** remaining legacy accounts, verification attempts, rehash count, failures, bridge enabled/disabled state.
6. **Sunset:** owner-approved date; remove the bridge; legacy credentials no longer authenticate.
7. **No secrets:** no key/IV/password/hash in code, prompts, logs, docs, fixtures, or telemetry.

## 6. Open decisions that block final policy

| Decision | What remains open | Security baseline behavior until resolved |
|---|---|---|
| **D-06** tenant `83`/`0` | Shared catalog visibility/mutation; unassigned data classification/quarantine; login/tenant eligibility | Shared rows read-only; `0` denied in customer flows; no `83` login as ordinary tenant; tests assert denial/quarantine |
| **D-07** 22+8 permissions and trial | Exact policy names, 22 enforced flags, 8 other flags, trial length/default grants/verification | All 30 columns preserved; default deny; no `p_setup` default; trial policy not implemented beyond disabled scaffolding |
| **D-08** hosting/retention | Secret store, key custody, audit retention, RPO/RTO, production topology | Local/CI only; no production secrets or deployment; audit retention placeholder |

## 7. Verification and acceptance expectations for T0-10

T0-10 is not complete until the following are executed and recorded:

- Domain tests for password/bridge decision logic with synthetic vectors and a fake clock.
- PostgreSQL tests for user status, security stamp, tenant constraints, and audit persistence.
- Web tests for login/logout, inactive user, lockout, session rotation, cookie flags, antiforgery, open redirect, security headers, and generic errors.
- Security/tenancy matrix for cross-tenant reads/writes/exports/uploads/background work.
- Secret/PII scans over code, config, logs, fixtures, and generated artifacts.
- A documented bridge-key rotation and sunset drill using placeholder references only (no real keys).

## 8. Implementation boundary

This specification creates no `.NET` solution, project, middleware, policy, schema, migration, configuration file, or fixture. It does not change T0-10 status. T0-10 remains **Blocked (D-07 for policy names)** until the relevant gate decisions are recorded; G-NET is resolved by ADR 0002 and no longer blocks it.

## 9. Evidence

- `MIGRATION_PLAN.md` §2.10 SEC-01…SEC-12, §3.5 identity model, §6.4 allowed progress.
- `constitution.md:102-113` (tenancy/identity/security), `:137` (state checks/results), `:159` (stop before production/credential actions).
- `TASK_BACKLOG.md` T0-10, T1-05 (identity bridge), T1-09 (department scope), T1-10 (user administration), T1-13 (uploads).
- Legacy evidence as cited in §3; no legacy secret values are reproduced.
