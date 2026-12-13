# Observability and PII-Safe Logging Specification (T0-13 Preparation)

| Field | Value |
|---|---|
| Status | **Specification — implementation completed by T0-13b (2026-12-06); production telemetry retention/export policy remains an owner decision; D-08 hosting/RPO/RTO/backup retention amended 2026-12-13 (A-005)** |
| Date | 2026-12-05 |
| Scope | Structured logs, traces, metrics, correlation IDs, health/readiness endpoints, and PII/secret redaction |
| Related | `constitution.md:22`, `:110`, `:113`; `MIGRATION_PLAN.md` §3.7, §6.4; `TASK_BACKLOG.md` T0-13 |
| Gate status | G-NET resolved (ADR 0002, SDK `11.0.100` / `net10.0`); D-08 hosting/RPO/RTO/backup retention was amended on 2026-12-13 (A-005); production telemetry retention/export policy remains an owner decision. **A partial implementation was delivered on 2026-12-05 — see §12.1 for the measured gap between this specification and the code.** |
| Changes authorised | None to source, schema, `.NET` projects, production telemetry, or legacy evidence |

> **No PII or secrets.** This specification contains no real names, national IDs/documents, emails, salaries, payroll rows, tokens, keys, connection strings, or production telemetry. Field names below describe classes of data to suppress; they are not values.

> **D-08 hosting/RPO/RTO are decided (A-005, 2026-12-13).** Production telemetry exporter, retention, access control and sampling are not decided here. This document defines safe defaults and explicit placeholders only.

## 1. Purpose and non-goals

**Purpose:** define what the target application may log, trace, measure, and expose through health endpoints so HR/payroll/identity data is not leaked into operational telemetry, and so incidents can be diagnosed with correlation IDs rather than raw records.

**Non-goals:**

- Not an implementation of OpenTelemetry, logging providers, exporters, dashboards, or alerting.
- Not a production telemetry vendor or retention decision; that policy remains an owner decision (D-08 hosting/RPO/RTO are recorded by A-005).
- Not an audit specification; security audit is in `SECURITY_BASELINE_SPEC.md`.
- Not a data-retention or privacy-policy approval.
- Not a claim that legacy exceptions/logs are safe.

## 2. Principles

1. **Data minimization:** log event facts, counts, durations, and opaque references, not record contents.
2. **Allow-list fields:** only approved structured fields may be emitted; do not serialize whole DTOs, entities, query strings, headers, or request bodies.
3. **Redaction at the boundary:** scrub before the sink, not in dashboards or post-processing.
4. **Correlation without identity:** correlation/trace IDs never contain names, documents, emails, salaries, or tenant names.
5. **Health without disclosure:** liveness/readiness responses reveal only status categories, never schema, endpoints, secrets, or dependency credentials.
6. **Fail-safe:** if redaction cannot be applied, drop the field/event rather than emit raw data.
7. **Consistent environments:** local, CI, staging, and production use the same event schema and redaction rules; only sinks/retention differ.
8. **No hidden copies:** telemetry, crash dumps, and debug logs are in scope for PII/secrets review.

## 3. Telemetry signals

| Signal | Purpose | Required content | Explicitly prohibited |
|---|---|---|---|
| Structured logs | Explain discrete events and failures | UTC timestamp, level, event ID, message template, service, environment, correlation ID, trace/span IDs, outcome, duration, opaque refs | Names, documents, emails, salaries, row values, tokens, keys, connection strings, cookies, auth headers |
| Distributed traces | Show request/dependency flow and latency | W3C trace context, span name, duration, status, dependency type, opaque refs | SQL text/parameters, HTTP bodies, PII attributes, secrets |
| Metrics | Aggregate health/performance/business counts | HTTP/DB/auth/bridge/ETL/backup counts, durations, status classes, aggregate business counts | Per-person labels, names, emails, documents, salaries, high-cardinality PII |
| Health/readiness | Orchestrator/operator status | Liveness 200/503; readiness aggregate 200/503; category statuses | Schema, connection strings, endpoints, secrets, exception text, PII |
| Audit events | Security-relevant actions | Actor ref, tenant ref, action, outcome, time, correlation ID | Raw credentials, request bodies, PII values |

## 4. Correlation IDs and trace context

- Accept/propagate W3C `traceparent`/`tracestate`. If absent, generate a cryptographically random correlation ID.
- Return a non-sensitive correlation ID in error responses and support tickets; never return a trace payload containing PII.
- Correlation ID format: opaque UUID/URL-safe token; no user/tenant/name/document embedded.
- Propagate through HTTP, background work, ETL batches, file operations, and database calls.
- Include `correlation_id`, `trace_id`, `span_id` on every structured log and relevant span.
- Use `user_ref` and `tenant_ref` as opaque surrogate references, not emails/names/tenant names. Tenant `83`/`0` may be labelled as `shared_catalog`/`unassigned` only if D-06 permits; do not expose raw customer tenant names.
- Do not log IP addresses raw; if operationally necessary, truncate/hash or omit per D-08 privacy decision.

## 5. Structured log schema

Every event should use this shape (field names are illustrative; no values):

| Field | Type | Rule |
|---|---|---|
| `timestamp` | ISO-8601 UTC | fixed clock in tests; no local time ambiguity |
| `level` | enum | `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical` |
| `event_id` | string | stable event code, e.g. `auth.login.failed`; not a message |
| `message_template` | string | parameterized template; no interpolated values |
| `service` | string | service name |
| `service_version` | string | build/version, no secrets |
| `environment` | string | `Development`, `CI`, `Staging`, `Production` |
| `correlation_id` | string | opaque |
| `trace_id` / `span_id` | string | W3C identifiers |
| `tenant_ref` | string or null | opaque surrogate; no tenant name |
| `user_ref` | string or null | opaque surrogate; no email/name/document |
| `operation` | string | use case/route template, no raw path values |
| `outcome` | enum | `success`, `denied`, `invalid`, `not_found`, `conflict`, `unavailable`, `error` |
| `duration_ms` | number | measured, no payload |
| `count` | integer | aggregate counts only |
| `error_code` | string | stable code; no exception message |
| `dependency` | string | `postgres`, `storage`, `telemetry`, etc.; no endpoint/credential |

**Logging rules:**

- Use message templates with named properties; do not concatenate values into messages.
- Do not log request/response bodies, form fields, cookies, authorization headers, or full URLs with query strings.
- Do not log EF Core SQL parameters, command text with values, or `EnableSensitiveDataLogging`.
- Do not call `ToString()` on domain entities/DTOs that contain PII; use explicit safe projections.
- Sanitize newlines/control characters in externally supplied strings that are logged (e.g. event codes, error codes) to prevent log injection.
- Exceptions: log exception type, stable error code, and a sanitized stack trace to protected logs only; never log exception `Message` if it may include SQL/values; never log inner exception data without sanitization.
- Log levels: production defaults to `Information`/`Warning`/`Error`; `Debug`/`Trace` must not include PII and should be disabled by default outside local/CI.

## 6. PII and secret redaction matrix

| Data class | Examples | Rule |
|---|---|---|
| Person names | worker/user/contact names | Never log; use `user_ref`/`worker_ref` surrogate |
| National IDs / documents | cédula, DNI, passport, tax ID | Never log; use opaque `document_ref` or omit |
| Emails / phones / addresses | account or contact details | Never log; use `user_ref`; no email in event properties |
| Salaries / payroll | base, monthly, annual, factor, benefits, bonuses | Never log amounts or per-person rows; log aggregate counts/sums only if approved |
| Bank/payment data | account numbers, payment references | Never log; not in scope of observability |
| Passwords / hashes | credentials, legacy hashes | Never log; no hash values |
| Tokens/cookies/session IDs | auth cookies, bearer tokens, CSRF tokens | Never log; redact headers/cookies |
| Connection strings / endpoints with credentials | DB/storage/telemetry credentials | Never log; log only dependency category and status |
| Legacy bridge keys / IVs | bridge key material | Never log; never include in exceptions/metrics |
| Uploaded files | file names, paths, contents, metadata | Never log raw; use `file_ref`; no client filename |
| Free-text notes | HR notes, descriptions, comments | Treat as PII; do not log; use length/hash if needed |
| IP addresses | request source | Omit or truncate/hash per D-08 privacy decision; no raw in general logs |
| Tenant identifiers | tenant IDs/names | Use opaque `tenant_ref`; no tenant names; `83`/`0` special labels only per D-06 |

**Redaction enforcement:**

- Central redaction processor/enricher with an allow-list of fields; unknown fields are dropped.
- Header allow-list only (e.g. correlation ID, content type); never cookie/authorization.
- Query strings dropped or reduced to approved keys with values removed.
- Request-body logging disabled; if a body must be inspected for a security event, log a schema/hash only.
- EF Core sensitive-data logging disabled in every environment; SQL parameter capture only through redacted instrumentation.
- Exception sanitizer strips connection strings, keys, SQL, and PII patterns before logging.
- Crash dumps and debug artifacts are treated as sensitive; disabled in production unless an approved incident procedure exists (D-08).
- Telemetry sink access is least-privilege and audited; no third-party export without D-08 approval.

## 7. Tracing rules

- Instrument ASP.NET Core requests, outbound HTTP, EF Core/Npgsql, authentication, tenant resolution, use-case boundaries, ETL batches, file storage, and backup/restore operations.
- Span names use stable operation names/templates, not raw IDs or PII.
- Attributes: status code class, dependency type, operation, duration, outcome, opaque refs, aggregate counts.
- Never attach request/response bodies, SQL text/parameters, cookies, auth headers, file names, salaries, names, documents, or emails to spans.
- Sampling: head/tail sampling policy and retention are D-08; errors should be retained subject to privacy review. Sampling decisions must not include PII.
- Trace export endpoints/credentials come from secret storage; no endpoint or credential in source/logs/docs.

## 8. Metrics rules

| Metric family | Examples | Labels | Prohibited labels |
|---|---|---|---|
| HTTP | request count/duration, status class | route template, method, status class | raw URL, query, user/name/email |
| Authentication | login success/failure/lockout | outcome, reason code | email, username, IP, document |
| Authorization | denied requests | policy/area, outcome | user identity/PII |
| Database | command duration, pool utilization, errors | dependency, operation category | SQL text, parameters, tenant name |
| ETL | rows read/written/quarantined, batch duration | scenario/table category | row values, names, documents |
| Legacy bridge | verification attempts, rehash count, remaining accounts | outcome, version label | keys, credentials, user identity |
| Files | upload/download count/bytes/status | operation, status | filename, path, contents |
| Backup/restore | duration, success/failure, row counts/checksums | operation, environment | connection strings, file paths |

- Metrics must not use unbounded PII/high-cardinality labels. Tenant/user-level drill-down requires an approved privacy design (D-06/D-08); default to aggregates.
- Use consistent units (milliseconds, bytes, counts) and documented names.
- No salary/amount values as metric labels; aggregate sums only if approved and non-identifying.
- Dashboards/alerts must not include raw request payloads or PII.

## 9. Health and readiness endpoints

### 9.1 `/alive` (liveness)

- Returns `200` when the process is running and able to serve; `503` only for a fatal process state.
- **Must not** check database, storage, secrets, legacy bridge, or external dependencies.
- Minimal body, e.g. `{ "status": "alive" }`; no version, schema, environment secrets, or dependency details.
- No authentication required only if network-restricted; otherwise protect with infrastructure policy.
- No caching; no mutation; short timeout.

### 9.2 `/health` (readiness)

- Returns `200` only when required dependencies/configuration are ready; otherwise `503`.
- Checks may include PostgreSQL connectivity, data-protection key ring, secret provider, document storage, audit sink, and legacy bridge configuration **if enabled**.
- Response contains only aggregate status/category names: e.g. `database: "ready" | "not_ready"`, `storage: ...`; no endpoints, connection strings, hostnames, credentials, schema, exception text, or PII.
- No authentication only on internal/allow-listed networks; otherwise require operator authentication.
- No schema migration, data repair, or write side effects during health checks.
- No caching; bounded timeout; failures do not leak stack traces.
- A separate `/health/details` may return per-check status to authenticated operators on an internal network; it still exposes no secrets/PII and is not public.

### 9.3 Health rules

- Liveness must not restart the process because a dependency is down; readiness handles dependency failure.
- Health responses must be `no-store`; no PII; no correlation IDs containing PII.
- Health checks must not log connection strings or raw dependency errors; log category/outcome only.
- Do not expose `/health` publicly in production unless D-08 explicitly approves and network controls apply.

## 10. Retention, export, and access (D-08 open)

| Topic | Status | Constraint until D-08 |
|---|---|---|
| Telemetry backend/exporter | **Open (D-08)** | Local Aspire/OTLP or CI-only; no production exporter selected |
| Retention period | **Open (D-08)** | No production retention claim; local/CI ephemeral |
| Access control | **Open (D-08)** | Least-privilege placeholder; no broad access |
| Sampling | **Open (D-08)** | Safe defaults; errors retained subject to privacy review |
| PII processing in telemetry | Prohibited | No PII/secrets in any sink |
| Cross-border/third-party export | **Open (D-08)** | No external export authorised |
| Crash dumps/debug artifacts | **Open (D-08)** | Disabled in production unless approved |

## 11. Required verification for T0-13

- Synthetic PII/secret injection test: names, documents, emails, salaries, tokens, connection strings, bridge-key references, cookies, file names; assert none appear in logs/traces/metrics/health.
- Correlation ID/trace propagation across HTTP, background, ETL, and database calls.
- Health tests: `/alive` independent of DB; `/health` 503 when a required dependency is down; no secrets/schema in bodies.
- EF Core logging test: sensitive-data logging off; no SQL parameters.
- Exception test: provider exception with a synthetic connection string is sanitized.
- Metrics cardinality/PII test: no user/name/email/salary labels.
- Log-injection test: newlines/control characters in external codes are sanitized.
- Telemetry access/retention review is blocked by D-08.

## 12. Implementation boundary

This specification does not require this document to create a `.NET` solution, project, logger, exporter, health check, dashboard, or schema. The delivered baseline is narrower than §5/§6/§8 require; §12.1 records exactly what exists and what does not.

### 12.1 Historical implementation drift (audited 2026-12-06; resolved by T0-13b)

| Requirement in this specification | State in the repository | Evidence |
|---|---|---|
| Structured log schema (~18 fields incl. `service`, `environment`, `trace_id`, `span_id`, `operation`, `outcome`, `duration_ms`, `error_code`, `dependency`) | **Partial** — JSON console logger emits `timestamp`, `level`, `category`, `event_id` (numeric, not a stable code), `message`, `exception_type`, `exception_message`, `correlation_id` | `src/Bplaboral.ServiceDefaults/RedactingConsoleLoggerProvider.cs` |
| Redaction driven by an allow-list of fields | **Not implemented** — denylist of 5 regex patterns (email, connection-string secrets, bearer token, sensitive field names, control characters) with a timeout | `src/Bplaboral.ServiceDefaults/PiiRedaction.cs`; `tests/Bplaboral.UnitTests/PiiRedactionTests.cs` |
| Never log exception `Message` when it may contain SQL/values | **Not implemented** — `exception_message` is written | `RedactingConsoleLoggerProvider.cs` |
| `/alive` independent of dependencies, no-store, no detail | **Implemented and tested** | `Extensions.cs`; `tests/Bplaboral.WebTests/HealthEndpointTests.cs` |
| `/health` readiness with real dependencies (PostgreSQL, key ring, storage, audit, bridge) | **Not implemented** — single `self` check; endpoint mapped only in Development or with `Health:ExposeReadiness=true`; the 503 test injects a synthetic failing check | `Extensions.cs`; `HealthEndpointTests.cs` |
| Correlation/trace propagation (`traceparent`) | **Partial** — `X-Correlation-ID` validated/echoed and stored in `AsyncLocal`; no explicit `traceparent` handling; OTel instrumentation is registered | `CorrelationIdMiddleware.cs`; `CorrelationContext.cs`; `Extensions.cs` |
| Metrics for auth/ETL/backup flows | **Not implemented** — only ASP.NET Core, HTTP client, and runtime instrumentation | `Extensions.cs` |
| §11 verification list | **Partial** — health/correlation/redaction tests exist; no PII-injection test across traces/metrics, no EF Core logging test, no exception-sanitization test, no metrics cardinality test | `tests/Bplaboral.*` |

**Status implication (historical).** T0-13 recorded the delivered baseline; T0-13b closed the gaps above on 2026-12-06. Production exporter/retention/access choices remain D-08.

### 12.2 T0-13b implementation (2026-12-06)

- Logs use an explicit allow-list schema (`SafeTelemetrySchema.LogFields`); `SafeLogContext` only accepts typed operation/outcome/duration/count/error/dependency fields.
- `event_id` is a stable string code; numeric `EventId.Id` is not emitted.
- Exception `Message` is never emitted; only `exception_type` and a sanitized `error_code`.
- W3C `traceparent`/`tracestate` is parsed by `W3CTraceContextMiddleware` when the host has not already started an Activity; invalid headers are ignored. Correlation remains validated/echoed.
- Metric labels are limited to `route`, `method`, `status_class`, `outcome`, `dependency`, `operation`; identity/PII labels are rejected by policy.
- EF Core sensitive-data logging is asserted off; tests cover allow-list fields, trace/span IDs, log injection, exception-message omission, and metric-label denial.
- `/health` still returns only aggregate status. Production exporter/retention/access remain D-08.

## 13. Evidence

- `constitution.md:22` (Aspire health/telemetry defaults), `:110` (non-sensitive errors), `:113` (no PII in logs/artifacts).
- `MIGRATION_PLAN.md` §2.10 (security findings), §3.7 (CI/environments), §6.4 (allowed progress).
- `TASK_BACKLOG.md` T0-13, T0-10 (security baseline), T0-11 (environment/secret matrix).
- `SECURITY_BASELINE_SPEC.md` for error/audit/redaction controls; `ENVIRONMENT_MATRIX.md` for environment boundaries.
