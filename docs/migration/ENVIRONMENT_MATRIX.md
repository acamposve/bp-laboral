# Environment and Secret-Custody Matrix (T0-11 Preparation)

| Field | Value |
|---|---|
| Status | **Preparation — environment/secret specification only; no deployment** |
| Date | 2026-12-05 |
| Scope | Local (Aspire), CI, Staging, Production boundaries; configuration/secret categories; fail-closed startup; legacy bridge rotation/sunset |
| Related | `constitution.md:90`, `:100`, `:108-110`; `MIGRATION_PLAN.md` §3.5/§3.7; `TASK_BACKLOG.md` T0-11 |
| Gate status | T0-11 remains **Blocked (D-08 for production targets)**; G-NET resolved (ADR 0002, SDK `11.0.100` / `net10.0`) |
| Changes authorised | None to source, schema, `.NET` projects, production data, secret stores, or legacy evidence |

> **No secret values.** This document contains no passwords, keys, tokens, certificates, connection strings, or real endpoints. Secret categories are named; values are referenced only as placeholders such as `[SECRET_REF:...]` or `[ENV_VALUE:...]` and must be supplied by approved secret storage.

> **No production access.** Local and CI are the only environments this preparation authorises. Staging and Production are design targets; provisioning, data loading, and deployment require the gates in §8 and explicit owner approval.

## 1. Purpose and non-goals

**Purpose:** define environment boundaries, required configuration/secret categories, startup fail-closed behavior, and legacy-bridge key rotation/sunset so later implementation cannot silently use development defaults, shared credentials, or production data.

**Non-goals:**

- Not a deployment runbook or infrastructure-as-code implementation.
- Not a secret-store vendor selection; the secret-store choice (OPS-4) is a re-decision item, while OPS-1/6/7/10 are recorded by A-005 (2026-12-13).
- Not a production configuration; no real values are supplied.
- Not a data-migration or ETL plan; D-01 remains open.
- Not a tenant or permission policy; D-06/D-07 remain open.

## 2. Environment boundaries

| Environment | Purpose | Allowed data | Secret source | Network/access | Persistence/telemetry | Approval and prohibited uses |
|---|---|---|---|---|---|---|
| **Local (Aspire)** | Developer inner loop, AppHost orchestration, local PostgreSQL container | Synthetic fixtures only; no production rows; no uploaded legacy files | Developer user-secrets or process environment; never committed | Loopback only; no inbound public access | Ephemeral local containers; local logs/traces only | No production secrets; no production access; no shared team database; no cutover |
| **CI** | Build, format, analyzers, unit/integration/web/ETL/security tests | Synthetic fixtures and ephemeral test data only | CI secret store/injected ephemeral credentials; least privilege; no production secrets | Ephemeral runner network; no public ingress | Ephemeral PostgreSQL and artifacts; logs retained per CI policy | No production data; no deployment to production; no long-lived credentials; no manual approval bypass |
| **Staging** | Production-like verification, UAT, cutover rehearsal, migration/rollback drills | Synthetic or owner-approved sanitized data only; no unapproved production PII | Dedicated staging secret store; separate from production; least privilege | Restricted VPN/allow-list; authenticated operators; no public data | Persistent staging database with retention/backup; telemetry to staging sink | Requires D-01 and the production-load/cutover authorization; D-08 amended 2026-12-13 (A-005); no production writes; no shared production secrets; no live cutover |
| **Production** | Live service after approved cutover | Real data only under approved privacy/retention policy | Dedicated production secret store; least privilege; rotation; break-glass | Public ingress through approved edge; operator access via audited bastion/break-glass | Backups, retention, RPO/RTO, audit per D-08 | Requires all cutover gates; no developer direct DB access; no test/synthetic data; no unapproved dual writes |

### 2.1 Local (Aspire)

- Compose AppHost, Web, ServiceDefaults, and a local PostgreSQL resource.
- The **pinned SDK `11.0.100`** must be the SDK resolved by the `dotnet` command. Where it is installed user-locally under `$HOME/.dotnet`, put that directory first on `PATH` (`export PATH="$HOME/.dotnet:$PATH"`) and verify `dotnet --version` → `11.0.100`; the repository `global.json` is authoritative and must not be edited or downgraded. CI installs `11.0.x` explicitly (`.github/workflows/backend-quality.yml`).
- Use synthetic fixtures only (`SYNTHETIC_FIXTURES_SPEC.md`); never copy the 2024 dump or `uploads/`.
- Secrets come from developer user-secrets or process environment; `.env` files and committed appsettings values are prohibited.
- The legacy password bridge is **disabled by default**, even locally; enable only for a synthetic bridge test with a placeholder key reference.
- No production endpoints, no production database, no production storage account, no production telemetry key.

### 2.2 CI

- Ephemeral, reproducible, non-interactive. Integration tests use an ephemeral PostgreSQL service/container.
- CI secrets are injected by the CI secret store; no long-lived production credentials.
- Test data is synthetic (`SYNTHETIC_FIXTURES_SPEC.md`); no dump rows, names, documents, salaries, or keys.
- CI must run secret scanning, PII scanning, dependency audit, migration drift check, and security/tenancy tests.
- CI cannot deploy to production or access production secret stores.

### 2.3 Staging

- Production-like topology, but isolated credentials, network, database, storage, and telemetry.
- Data is synthetic or explicitly owner-approved sanitized data; D-01 governs any production-derived data.
- Used for UAT, migration rehearsal, backup/restore drill, and rollback exercise.
- No writes to production resources; no shared production keys; no developer direct database access.
- Access is restricted, logged, and time-bounded.

### 2.4 Production

- Only after D-01 and the production-load/cutover gates pass; D-08 was amended on 2026-12-13 (A-005). Real data is handled under approved privacy, retention, and access policies.
- Separate secret store, separate database, separate storage, separate telemetry sink; no cross-environment secret reuse.
- Least-privilege application identity; migrations run by a controlled job, not an interactive developer.
- Backups, restore drills, retention, RPO/RTO, audit retention, and rollback plans are defined by D-08.
- No synthetic/test data in production; no unapproved dual writes; one authoritative writer per resource (`MIGRATION_PLAN.md` §3.8.1).

## 3. Required configuration and secret categories

The following are **categories**, not values. Exact key names may change at implementation; the categories and fail-closed expectations must remain.

| Category | Example configuration keys (no values) | Secret? | Local | CI | Staging | Production | Fail-closed expectation |
|---|---|---|---|---|---|---|---|
| PostgreSQL connection | `ConnectionStrings:Default` | **Yes** | Required | Required | Required | Required | Missing/invalid: startup fails; no SQLite/in-memory fallback outside tests. **Wired in T0-06a:** a blank/absent value leaves persistence unregistered and the app running; a malformed value fails startup. Requiring the key in staging/production is `T0-11b`. |
| Data-protection key ring | `DataProtection:KeyRingPath`, `DataProtection:ApplicationName` | **Yes/protected** | Required | Required | Required | Required | Missing/unwritable: startup fails; keys never in source/logs |
| Authentication cookie | `Authentication:Cookie:Name`, `ExpireTimeSpan`, `SecurePolicy`, `SameSite` | No | Required | Required | Required | Required | Invalid/unsafe combination: startup fails; production requires Secure/HTTPS |
| Legacy password bridge | `LegacyBridge:Enabled`, `LegacyBridge:KeyReference`, `LegacyBridge:KeyVersion`, `LegacyBridge:SunsetDate` | **Key reference is secret** | Disabled by default | Disabled by default | Only if approved | Only if approved | Enabled without valid key reference/sunset: startup fails; disabled means no legacy login |
| Document storage | `Storage:Documents:Root`, `Storage:Documents:EncryptionKeyReference` | Path + **secret reference** | Required if uploads enabled | Required if uploads enabled | Required | Required | Missing/unwritable/outside approved path: startup fails; no web-root fallback |
| Telemetry export | `Telemetry:OtlpEndpoint`, `Telemetry:Headers` | Endpoint may be non-secret; headers **secret** | Optional | Required | Required | Required | Missing in staging/production: startup fails or approved local sink only; no PII |
| Audit sink/retention | `Audit:Sink`, `Audit:RetentionDays`, `Audit:WriteCredentialReference` | **Credential secret** | Required if audit enabled | Required | Required | Required | Missing/unwritable: startup fails; no silent drop |
| Email/verification (if enabled) | `Email:Smtp:Host`, `Email:Smtp:CredentialReference`, `Email:From` | **Credential secret** | Optional | Optional | Required if enabled | Required if enabled | Feature enabled without credentials: startup fails; never log bodies/recipients |
| Backup/restore | `Backup:Target`, `Backup:CredentialReference`, `Backup:Schedule` | **Credential secret** | n/a | n/a | Required | Required | Missing in staging/production: deployment blocked; restore drill required |
| Reverse proxy/forwarded headers | `ReverseProxy:Enabled`, `ReverseProxy:KnownProxies`, `ForwardedHeaders` | No | Optional | Optional | Required if proxied | Required if proxied | Proxied deployment without trusted proxy config: startup fails; no spoofed scheme/host |
| Allowed hosts / environment name | `AllowedHosts`, `ASPNETCORE_ENVIRONMENT` | No | Required | Required | Required | Required | Unknown environment/host: startup fails |
| Feature flags | `Features:LegacyPasswordBridge`, `Features:SharedCatalogMutations`, `Features:Registration` | No | Required | Required | Required | Required | Missing defaults to **false**; no accidental enablement |
| External integrations (if any) | `External:<Name>:Endpoint`, `External:<Name>:CredentialReference` | **Credential secret** | Optional | Optional | Required if enabled | Required if enabled | Enabled without endpoint/credential: startup fails; no fallback |
| Logging level/redaction | `Logging:LogLevel:*`, `Logging:Redaction:*` | No | Required | Required | Required | Required | Missing uses safe defaults; production never enables verbose request-body logging |

**Rules:**

- No category value is committed, documented, or printed. Use `[SECRET_REF:...]`, `[ENV_VALUE:...]` or an equivalent approved reference.
- Staging and production use different credentials and different secret stores. No production secret may be copied to local/CI/staging.
- Tests may use ephemeral generated values; they are not real credentials and are never reused outside the test process.
- Secret references are resolved at startup or by a secret provider; a reference that cannot be resolved is a startup failure, not a warning.

## 4. Startup fail-closed expectations

The application must validate configuration before serving traffic. A missing, invalid, or unsafe required setting stops startup with a **non-sensitive** error (no values, paths, keys, or connection details).

1. **Environment allowlist:** only `Development`, `CI`, `Staging`, `Production` (or an approved equivalent). Unknown environment names fail.
2. **Production safety:** production requires HTTPS, secure cookies, HSTS, no developer exception page, no detailed errors, no directory listing, and trusted proxy/forwarded-header configuration.
3. **Required secrets:** PostgreSQL connection, data-protection key ring, document-storage credential (if enabled), audit credential, telemetry credential (staging/production), backup credential (staging/production).
4. **Secret-store reachability:** if the configured secret provider is unavailable, startup fails rather than using cached/embedded defaults.
5. **Data-protection keys:** key ring must be readable/writable and persist across restarts. In-memory keys are local/test only.
6. **Database readiness:** connectivity and migration state are checked; schema drift is a deployment failure. Do not auto-create an unapproved schema in staging/production.
7. **Storage root:** must be outside the web root, writable, and approved for the environment. The app never falls back to a web-root folder.
8. **Audit sink:** if audit is required, its sink must be configured; no silent drop or fallback to a local text file in staging/production.
9. **Legacy bridge:** disabled by default. If enabled, it requires a resolvable key reference, a key version, and an owner-approved sunset date; otherwise startup fails. The bridge is never enabled in production without D-07/D-08 approval.
10. **Reverse proxy:** if enabled, only trusted proxies may set forwarded headers; otherwise the app fails closed rather than trusting arbitrary headers.
11. **Feature flags:** missing flags default to `false`; enabling a gated feature without its policy/gate is a startup/health failure.
12. **No insecure fallback:** no default admin password, no default encryption key, no development connection string in staging/production, no anonymous fallback tenant.

## 5. Secret custody and access

| Control | Requirement |
|---|---|
| Storage | Approved secret store per environment; encrypted at rest; access logged; no secrets in Git, images, build logs, prompts, docs, fixtures, or crash dumps |
| Access | Least privilege; separate identities for app, migrations, backup, telemetry; no shared human accounts; break-glass audited |
| Rotation | Defined owner and schedule per category; rotation tested; old value revoked after cutover; no downtime where required |
| Environment isolation | Separate secret stores and credentials for local/CI/staging/production; no production secrets in lower environments |
| Scanning | CI secret scan; repository history scan before first production deployment; alert on new secrets |
| Logging | Secret values and full connection strings never logged; redaction tests required |
| Incident | Compromised secret: revoke/rotate immediately, invalidate sessions/keys as applicable, preserve audit evidence, notify owner per policy |
| Deletion | Retired secret versions retained only per D-08 retention policy; deleted after approval |

## 6. Legacy bridge key rotation and sunset

### 6.1 Key model

- Keys are versioned with an opaque `kid`. The bridge reference is `[SECRET_REF:LEGACY_BRIDGE_KEY]` with an explicit `KeyVersion`.
- No key/IV is stored in source, appsettings, prompts, docs, logs, fixtures, or telemetry.
- The bridge is a single isolated component; no other component reads the legacy key.

### 6.2 Rotation procedure (proposed)

1. Add a new key version to secret storage; keep the previous version decrypt-only.
2. Configure the bridge to accept the new version for verification, with the old version available only for a bounded window.
3. On successful login, immediately rehash with Identity and clear the legacy marker.
4. Monitor remaining legacy accounts and rehash counts.
5. When the window closes, remove the old version; verify no legacy-only accounts remain or quarantine them.
6. Record rotation date, versions (not values), owner, and evidence.

### 6.3 Sunset requirements

- Owner-approved sunset date and account disposition (reset, contact, quarantine, or disable).
- Metrics: remaining legacy accounts, successful/failed verifications, rehash count, bridge-enabled state.
- The bridge is disabled before removal; removal is a code change with tests proving legacy credentials no longer authenticate.
- Bridge removal requires D-07 account/trial policy and D-08 production change approval.
- No new accounts may use legacy credentials; no fallback to reversible storage.

## 7. Environment promotion and approvals

| Transition | Preconditions | Approver |
|---|---|---|
| Local → CI | Synthetic fixtures pass; no secrets committed; build/test green | Engineering |
| CI → Staging | G-NET resolved (ADR 0002); D-01 data decision for any non-synthetic data; security baseline tests pass; staging secret store provisioned | Owner + engineering |
| Staging → Production | D-01/D-08 and all cutover gates; data parity; authorization/tenant tests; backup/restore and rollback drills; UAT; security review | Owner + operations/security |
| Secret rotation | New version stored; old version decrypt-only window; rollback plan | Secret owner + operations |
| Bridge sunset | Remaining accounts resolved/quarantined; owner date; tests; communication | Owner + security |

## 8. Open gates and unresolved policy

| Gate | Impact on this matrix | Status |
|---|---|---|
| **G-NET** | Pin exact `.NET` SDK/ADR before configuration/provider implementation | **Resolved — ADR 0002 (SDK `11.0.100`, target framework `net10.0`, runtime `10.0.15`)** |
| **D-01** | Staging data source and any production-derived data remain undefined | Open |
| **D-06** | Tenant `83`/`0` visibility and storage/file ownership rules | Open |
| **D-07** | Trial/account policy, permission mapping, bridge sunset account disposition | Open |
| **D-08** | Hosting, secret-store choice, retention, RPO/RTO, production topology | **Decided 2026-12-10; amended 2026-12-13 (A-005):** OPS-1/6/7/10 recorded (DigitalOcean, USD 20/month, RPO 15 days, RTO 4 h, 7-day retention); OPS-2/3/4 (DB, storage, secret store) require a re-decision |
| **G-EVID** | Missing table map/ADRs/reports affects data/storage scope | Open |
| **G-FRESH** | No fresh production dump; no production data in staging | Open |

Until these close, this matrix authorises **local and CI preparation only**. It does not authorise staging/production provisioning, secret creation, data loading, or deployment.

## 9. Implementation boundary

This specification creates no `.NET` solution, project, configuration file, secret, database, storage bucket, pipeline, or infrastructure. T0-11 remains **Blocked (D-08 for production targets)**; G-NET is resolved by ADR 0002 and no longer blocks it.

### 9.1 Implementation state (audited 2026-12-06; current after T0-06a and T0-05b)

**This section separates what the repository does now from what the audit observed.** Rows that
`T0-05b` changed are marked as delivered, and the superseded observation is quoted under *Historical
observations* so the original evidence is preserved rather than deleted.

**Current state.** `T0-05b` is implemented and locally evidenced (2026-12-06); this document records behaviour, not approval.

| Area | Current state | Remaining gap, and its owner |
|---|---|---|
| §2.1 — local composition includes a PostgreSQL resource | **Delivered and locally evidenced by `T0-05b`.** `src/Bplaboral.AppHost/AppHost.cs` registers PostgreSQL when `Aspire:UsePostgres` is true, and that key is `true` both in code and in `appsettings.json` / `appsettings.Development.json`; the Aspire connection string is injected under the documented `ConnectionStrings__Default` key instead of a resource-derived one (T0-06a). `Aspire__UsePostgres=false` runs the web application alone. Verified: the AppHost started `postgres:18.6` and the web resource answered `/health` with `200 {"status":"ready"}` | The container path was verified **non-interactively**; the dashboard session and an AppHost restart were not exercised. Recorded as a residual risk of T0-05b, not as a gap in the composition |
| §4.6 — database readiness: connectivity **and migration state** | **Connectivity delivered by `T0-05b`:** `/health` reports the PostgreSQL dependency (registered only when `ConnectionStrings:Default` is configured) and data-protection key-ring usability; `/alive` stays dependency-free; codes and keys are in §9.2. **Migration state and schema drift are NOT checked** | Schema drift is a deployment concern owned by D-08 and T0-14, outside T0-05b |
| §3/§4 — fail-closed startup on missing or unsafe configuration | **Delivered by `T0-11b` for the local/CI-safe subset and deployed-environment guards.** `ConnectionStrings:Default` remains conditionally registered locally (T0-06a); in Staging/Production the host requires a usable connection string, absolute data-protection key-ring path, absolute document-storage root, audit sink, telemetry endpoint, HTTPS guard, secure cookie policy, and no enabled `Features:*` flag. Failures use constant codes only and never include values. Local/Development remains runnable without external services. | Hosting, retention and RPO are recorded by A-005 (2026-12-13); the secret-store choice (OPS-4) is a re-decision item, and no store or value was chosen by T0-11b |
| §3 — every listed configuration category is present and validated | **Unchanged by `T0-05b`.** Only `ConnectionStrings:Default`, `Database:MaxRetryCount`, `Database:EnableDetailedErrors` and `Health:PostgresProbeTimeoutSeconds` exist. The rest (`DataProtection:*`, `Authentication:Cookie:*`, `LegacyBridge:*`, `Storage:*`, `Telemetry:*`, `Audit:*`, `Backup:*`, `ReverseProxy:*`, `Features:*`) is unimplemented | `T0-11` remains Blocked on D-08 for everything except the database connection |

**Historical observations (2026-12-06 audit), kept as evidence.** Each entry states whether it is
superseded; nothing is deleted.

- §2.1 — **superseded by `T0-05b`.** The audit recorded that "`AppHost.cs` registers PostgreSQL only
  when `Aspire:UsePostgres=true` (still `false` by default)" and that "the default local environment
  has **no database**; the container path has not been exercised (T0-06a tests used a disposable
  local PostgreSQL server). `T0-05b` closes this." Current fact: the default is on and the container
  path was exercised non-interactively — first row above.
- §3/§4 and §3 — **still current.** Both observations were accurate at audit time and remain so; see
  the last two rows above.

These deviations are **not** authorised changes to this matrix. Fail-closed validation of the
remaining categories belongs to `T0-11b`; the PostgreSQL-by-default composition and the readiness
contract are **delivered by `T0-05b`** (§9.2). Neither statement changes the scope of `T0-11b`,
`T0-14` or D-08.

### 9.2 Liveness and readiness contract (T0-05b)

Two endpoints answer two different questions. Neither returns configuration, host, schema, key, or
credential detail: the body carries a status token only.

| Endpoint | Question | Checks | Status codes |
|---|---|---|---|
| `/alive` | Is the process up? | none — dependency-free by construction | `200` always, while the process answers |
| `/health` | Can this process serve traffic? | every registered check: `self`, `data-protection`, and `postgres` when the database is configured | `200` only when **all** checks are healthy; `503` for degraded or unhealthy |

**PostgreSQL probe (audit finding A-1).** The probe owns its entire operation: it opens one
short-lived `NpgsqlConnection` built from `ConnectionStrings:Default` with `Pooling=false` and
`Timeout = min(configured, budget)`, awaits the open to completion, and disposes it. It does **not**
resolve the scoped `DbContext`. An earlier version bounded a `DbContext` connect with `WaitAsync`,
which limits the caller and not the operation: Npgsql derives its timeout from the connection string
and does not abort an in-flight connect when the token fires, so the scope was disposed while the
open was still running — leaving an abandoned operation to complete against a disposed context and,
with pooling enabled, a live connector that could return to the pool afterwards. Measured before the
change: a 5 s token against an unresponsive address still took the provider's 15 s. After the change
the same address fails at the 5 s budget, exactly one connection is opened per probe, and every one
is closed by the client (stress-tested with six consecutive probes against a server that accepts and
never answers).

Configuration used by these endpoints:

| Key / variable | Environment | Meaning |
|---|---|---|
| `Aspire:UsePostgres` (`Aspire__UsePostgres`) | local | `true` by default: the AppHost includes PostgreSQL. `false` runs the web application alone |
| `ConnectionStrings:Default` (`ConnectionStrings__Default`) | local, CI | PostgreSQL connection string. Absent or blank ⇒ no database dependency, so readiness reports only the key ring. **Requiring** it in an environment is `T0-11b`'s job, not readiness |
| `Health:PostgresProbeTimeoutSeconds` | local, CI | Probe budget in seconds; default `5`, accepted range `1`–`60`. It becomes the connection's socket timeout, so the answer is bounded by it. The health-check registration timeout is this value plus 2 s and exists only as an outer guard. It is not raised to hide a slow dependency |
| `Health:ExposeReadiness` | non-Development | `/health` is mapped in `Development` or when this is `true`. `/alive` is always mapped |
| `BPLABORAL_TEST_POSTGRES` / `BPLABORAL_REQUIRE_POSTGRES` | CI, local tests | Real server for the readiness and persistence tests; the require flag turns a missing server into a failed run instead of a skip |

A dependency check that fails reports a constant token (`postgres_unavailable`,
`data_protection_unavailable`) in the health report and **not** in the HTTP body; the exception is
deliberately not attached, so connection strings, hosts, ports, and key paths do not reach the
response or the log.

## 10. Evidence

- `constitution.md:90` (credentials in approved secret storage), `:100` (no production writes without authorization), `:108-110` (legacy bridge, rotation, secret handling), `:142-147` (writer ownership/cutover).
- `MIGRATION_PLAN.md` §3.5 identity model, §3.7 CI/CD and environments, §3.8.1 writer/cutover ownership, §6.4 allowed progress.
- `TASK_BACKLOG.md` T0-10 (security baseline), T0-11 (this matrix), T1-05 (bridge), T1-15 (ETL).
- `SECURITY_BASELINE_SPEC.md` for control-level mapping.
