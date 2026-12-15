# DigitalOcean Droplet Test Deployment Plan (Client Test Publication)

| Field | Value |
|---|---|
| Status | **Approved (A-008, 2026-12-15); deployment workflow implemented (2026-12-15) — code only, not executed. No deployment, no provisioning, no production action.** |
| Date | 2026-12-15 (A-008 amendment recorded 2026-12-15) |
| Scope | First client test publication of `Bplaboral.Web` (SPA + API, same-origin) on a single **DigitalOcean Droplet**, deployed from GitHub Actions |
| Explicitly out of scope | Production load, production cutover, any access to `Legacy/`, any real client data, any PII, any secrets in repo or CI logs |
| Governing documents | [`constitution.md`](../../constitution.md) (A-002, A-003, A-004, A-005, A-006, A-007 (superseded host), **A-008**; ADR 0003); [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md); [`TASK_BACKLOG.md`](./TASK_BACKLOG.md); [`CUTOVER_RUNBOOK.md`](./CUTOVER_RUNBOOK.md); [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md); [`BACKUP_ROLLBACK_SPEC.md`](./BACKUP_ROLLBACK_SPEC.md) |
| Related gates | **H-03 / G-EVID production-load/cutover authorization: OPEN — this plan does not close it and does not claim to** |
| Operator | Alex Campos Velazquez (on-call/break-glass for the test window, per A-005/A-008) |
| Authorised actions | Documentation + workflow code only. No live deployment, no provisioning, no production action. |

> **No production execution.** This document plans a **client test/staging publication** using strictly synthetic data (A-002). It is not a production deployment and does not authorize production load or cutover. The production-load/cutover authorization (H-03 / G-EVID) remains open and is untouched by this plan.

> **No PII or secrets.** This document contains no real rows, names, salaries, credentials, or connection strings. All examples are synthetic placeholders (A-002). No `Legacy/` access is required or performed.

---

## 1. Scope & Boundaries

### 1.1 What this is

A **single-tenant test publication** for client review:

- One **DigitalOcean Droplet** running `Bplaboral.Web` (net10.0) serving the built SPA **same-origin** (no Node in production).
- Local PostgreSQL on the same Droplet, dedicated test database.
- Deployed from GitHub Actions on explicit trigger only.
- **Synthetic data only** — the same synthetic fixtures used in CI (A-002), loaded via the existing seed tool (`tests/Bplaboral.SeedTool`).

### 1.2 What this is NOT

| This plan does NOT | Because |
|---|---|
| Authorize production load or cutover | H-03 / G-EVID production-load authorization remains open |
| Touch the A-005 production Droplet | The test Droplet is a separate, disposable instance |
| Touch `Legacy/` in any way | A-002: legacy tree is never versioned; no access authorized |
| Use real client data or PII | A-002: synthetic-only fixtures; no anonymization path |
| Put secrets in repo or CI logs | Constitution §9 rule 8; `ENVIRONMENT_MATRIX.md` §Secrets |
| Replace the production cutover runbook | `CUTOVER_RUNBOOK.md` remains the only cutover authority |
| Close any gate or claim slice acceptance | No gate is closed by a test publication |

### 1.3 Relationship to production

The test Droplet mirrors the **A-005 production shape** (single node, local PostgreSQL, no managed services) on a disposable instance with synthetic data, so the deployment mechanics (build → publish → migrate → health check) are rehearsed without touching the production droplet or the cutover runbook.

---

## 2. Governance

### 2.1 What A-005/A-007/A-008 cover

| Parameter | Value |
|---|---|
| Production host (A-005, unchanged) | Single DigitalOcean Droplet, USD 20/month all-inclusive ceiling, operator Alex Campos Velazquez |
| Test host (A-008, supersedes the A-007 Linode host) | **Single disposable DigitalOcean Droplet**, own small budget ceiling, torn down after the test window |
| Database (A-008) | Single-node local PostgreSQL on the same Droplet; no managed external DB |
| OPS-2/3/4 test stand-ins (A-007/A-008) | Local PostgreSQL (OPS-2), local filesystem document store (OPS-3), environment-based secrets + protected Data Protection key directory outside the app directory (OPS-4); production re-decisions remain open |
| Test window (A-008) | Fixed window, then teardown (Droplet destroyed, keys/secrets revoked) |
| Network (A-008) | Restricted access per `ENVIRONMENT_MATRIX.md` staging guidance (UFW/Cloud Firewall allow-list, not public) |
| Operator (A-008) | Alex Campos Velazquez |
| Data (A-002) | Strictly synthetic; zero PII, zero secrets in repo or CI logs, zero `Legacy/` access |

### 2.2 Explicitly open (untouched by this plan)

- **H-03 / G-EVID** production-load/cutover authorization.
- **Production OPS-2/3/4 re-decisions.**
- **T4-02** and **all slice acceptances** (T0-15/T3-16/T4-09/T5-12).

---

## 3. Droplet & PostgreSQL Setup

### 3.1 Droplet requirements

| Item | Specification |
|---|---|
| Plan | Basic shared 4 GB / 2 vCPU (fits a small test ceiling; sized for .NET 10 + PostgreSQL + SPA static files) |
| OS | Ubuntu 24.04 LTS |
| Runtime | ASP.NET Core 10 runtime (no SDK on the server; publish from CI) |
| Database | PostgreSQL 18 (same major as the CI/test harness) |
| Node.js | **Not installed** — the SPA is built in CI and served by `Bplaboral.Web` as static files (same-origin), per ADR 0003 |
| Users | `deploy` (deployment user, key-only SSH), `bplaboral` (app service user, no login shell) |
| Sudoers | `deploy` has a **narrow passwordless sudo rule** limited to `systemctl restart bplaboral-web`, `systemctl stop bplaboral-web`, `systemctl disable bplaboral-web`, `systemctl enable bplaboral-web`, `systemctl daemon-reload`, and `tee /etc/systemd/system/bplaboral-web.service` (no general sudo, no shell as root) — required by the workflow's unit provisioning and `systemctl` calls |
| Service | `systemd` unit `bplaboral-web.service` running the published app |
| App directory | `/opt/bplaboral` with `releases/<ts>/` and a `current` symlink (atomic flip) |

### 3.2 PostgreSQL setup

- Local cluster on the same Droplet, listening on **localhost only** (no external interface).
- **Least-privilege DB users:** `bplaboral_migrator` (DDL rights, runs EF migrations) and `bplaboral_app` (DML-only, used by the app). Migrations run as migrator; the app runs as app user.
- `pg_hba.conf`: `scram-sha-256` over localhost only.
- **Backups:** for the short test window, a pre-deploy `pg_dump` before any destructive migration; full backup before teardown if the window's data is needed for evidence. 7-day retention mirroring OPS-7 is not required for a disposable test instance (A-008).
- **No production data ever.** The database is loaded exclusively with synthetic fixtures via the seed tool.

### 3.3 Firewall / SSH hardening

- **Cloud Firewall + UFW:** allow 22 (SSH) from owner IP(s) only, 80/443 public (or allow-list per L-6/A-008); **block 5432 externally** (PostgreSQL is localhost-only anyway).
- **SSH:** key-only authentication (`PasswordAuthentication no`, `PermitRootLogin no`), owner + CI deploy key only. The CI SSH config pins `User deploy` explicitly for the `bplaboral-test` alias (never the CI runner's local username) and validates the private key format before connecting.
- **Automatic security updates:** unattended-upgrades for security patches.
- **fail2ban** for SSH brute-force protection.
- **TLS:** Let's Encrypt certificate via a test subdomain, HTTP→HTTPS redirect; renewal automated (certbot timer).
- **Local TLS listener (current test Droplet, no domain):** a loopback-only reverse proxy listens on `https://127.0.0.1:8443` with a self-signed certificate, forwards to Kestrel `http://127.0.0.1:5080`, and adds `X-Forwarded-Proto: https`. The app trusts `X-Forwarded-*` only from loopback proxy addresses (single hop; no trusted networks), so `Request.IsHttps` is true for this listener without trusting arbitrary clients. The listener is provisioned on the Droplet by the operator; the workflow only probes it. The public Let's Encrypt/domain path above remains the target once a domain is configured.

### 3.4 Secrets & Data Protection keys

- **No secrets in repo or CI logs** (constitution §9 rule 8). All secrets live in:
  - **GitHub Actions Environment `do-test`**: `DO_DEPLOY_SSH_KEY` (private deploy key), `DO_DEPLOY_KNOWN_HOSTS` (pinned host key), `DO_TEST_HOST` (`user@host`), `BPLABORAL_TEST_DB_CONNECTION` (test DB connection string), `BPLABORAL_TEST_AUTH_EMAIL` / `BPLABORAL_TEST_AUTH_PASSWORD` (synthetic probe account).
  - **Server-side:** systemd environment file (`/etc/bplaboral/bplaboral.env`, root-owned, 600) sourced by the service; never committed.
- **Data Protection keys:** persisted to `/var/lib/bplaboral/keys` (owned by the service user, 700), outside the app directory, so sessions survive restarts and keys are not readable via the app. This is the OPS-4 stand-in; the production OPS-4 re-decision remains open.
- **Connection string:** provided via the environment file, never in committed appsettings.

### 3.5 systemd unit `bplaboral-web.service`

Provisioned idempotently by the workflow (deploy action): if `/etc/systemd/system/bplaboral-web.service` is missing or differs from the expected definition, it is written via `sudo tee`, followed by `sudo systemctl daemon-reload` and `sudo systemctl enable bplaboral-web`. Exact unit template (no secrets — paths only):

```ini
[Unit]
Description=Bplaboral.Web (client test publication, A-008)
After=network.target

[Service]
User=bplaboral
WorkingDirectory=/opt/bplaboral/current
EnvironmentFile=/etc/bplaboral/bplaboral.env
ExecStart=/usr/bin/dotnet /opt/bplaboral/current/Bplaboral.Web.dll
Environment=ASPNETCORE_URLS=http://127.0.0.1:5080
Restart=on-failure
RestartSec=5

[Install]
WantedBy=multi-user.target
```

Required keys in the operator-managed `/etc/bplaboral/bplaboral.env` (root-owned, 600; synthetic placeholders only — real values are provisioned once by the owner, never committed):

- `ConnectionStrings__Default` — PostgreSQL connection string for the app user (`bplaboral_app`, DML-only per §3.2).
- `ASPNETCORE_ENVIRONMENT` — e.g. `Staging`.

The workflow's "Ensure bplaboral-web systemd unit" step writes this exact definition when missing or out of sync, then runs `daemon-reload` and `enable` before the release activation restarts the service.

---

## 4. GitHub Actions Workflow Design

Implemented in `.github/workflows/do-droplet-test-deploy.yml`:

- **Trigger:** `workflow_dispatch` only (no push/schedule). Inputs: `ref` (guarded to `main` / `v*` tags) and `action` (`deploy` / `rollback` / `teardown`). Concurrency group prevents parallel deployments.
- **Environment:** `do-test` (all credentials environment-scoped).
- **Build (deploy action only):** Vite SPA build → `dotnet publish` (the `CopySpaToWebRoot` MSBuild target copies `frontend/dist` into `wwwroot/app`; the workflow verifies `wwwroot/app/index.html` exists in the publish output) → migration drift check → SeedTool publish.
- **Deploy:** rsync to `/opt/bplaboral/releases/<ts>` → explicit `dotnet ef database update` against the test DB → synthetic seed via `Bplaboral.SeedTool seed-a11y` (A-002) → atomic symlink flip with previous-release retention → `/alive` health check → smoke checks (SPA shell, CSP header, authenticated probe over loopback HTTPS: `GET /api/v1/auth/csrf` for the antiforgery cookie + `X-CSRF-TOKEN`, then `POST /api/v1/auth/sign-in` with an explicit `Cookie` header and `X-CSRF-TOKEN`, asserting HTTP 200; `CookieSecurePolicy=Always` is never weakened).
- **Rollback:** symlink flip back to the previous release + service restart.
- **Teardown:** stop/disable service + manual destruction checklist (Droplet destroy, key/secret revocation, DNS removal).

**Authenticated probe transport note (2026-12-15).** Kestrel still listens only on plain loopback HTTP (`http://127.0.0.1:5080`). The test Droplet exposes the loopback-only TLS listener on `https://127.0.0.1:8443` described in §3.3, which forwards to Kestrel with `X-Forwarded-Proto: https`; the app trusts forwarded headers only from loopback proxy addresses. The authenticated probe targets `https://127.0.0.1:8443` and uses `curl -k` only for that self-signed loopback certificate. It captures the `GET /api/v1/auth/csrf` response headers and body, extracts the antiforgery cookie `name=value` from `Set-Cookie` (`__Host-bplaboral.af` in Staging, `bplaboral.af` in Development) and the request token from the JSON `token` field, then sends them as explicit `Cookie` and `X-CSRF-TOKEN` headers on the sign-in POST. `CookieSecurePolicy=Always` and `[ValidateAntiForgeryToken]` remain unchanged.

### 4.1 Confirmed implementation details (plan items 8–9, carried from the A-007 workflow)

- **SPA publish integration:** `frontend/dist` → `wwwroot/app/` via the `CopySpaToWebRoot` MSBuild target; verified in the workflow's publish step.
- **Migration entrypoint:** `dotnet ef database update --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure --connection <cs>` (the CI pattern), run as an explicit workflow step before activation. Because PostgreSQL is localhost-only on the Droplet, the workflow opens a temporary SSH tunnel (`127.0.0.1:15432` → remote `127.0.0.1:5432`, `ExitOnForwardFailure=yes`) and retargets the connection string's host/port to the tunnel endpoint locally; the tunnel is torn down via a `trap` when the step ends, and the connection string (credentials included) is never echoed or logged. The SeedTool step uses the same tunnel pattern.
- **Synthetic probe account:** `Bplaboral.SeedTool seed-a11y` seeds the synthetic account from GitHub Environment secrets `BPLABORAL_TEST_AUTH_EMAIL` / `BPLABORAL_TEST_AUTH_PASSWORD` (masked, never printed or committed); the smoke check signs in via `POST /api/v1/auth/sign-in` and asserts HTTP 200.

---

## 4.6 Rollback / cleanup steps for test sessions

- **Rollback = redeploy previous release:** keep the previous release directory; symlink flip back + service restart + health check. No database rollback for additive migrations; destructive migrations need a pre-deploy `pg_dump` (operator decision).
- **Cleanup for test sessions:** after the test window, destroy the Droplet (or snapshot + destroy). Revoke the deploy key, rotate the DB password, delete the GitHub Environment secrets.
- **Session teardown checklist:** Droplet destroyed or stopped; deploy key revoked; secrets deleted; DNS record removed; test data (synthetic) discarded with the Droplet.

---

## 5. Owner Approval Checklist

**All items approved (A-007 host-independent parameters carried over per A-008; items 8–9 confirmed during the workflow implementation, 2026-12-15).**

| # | Decision | Status |
|---|---|---|
| 1 | Approve test-publication host | **Approved (A-008)** — single disposable DigitalOcean Droplet; production stays the A-005 droplet |
| 2 | Budget treatment | **Approved (A-008)** — disposable instance with its own small ceiling, torn down after the test window; distinct from the A-005 production ceiling |
| 3 | Local PostgreSQL on the same node | **Approved (A-008)** — single-node local PostgreSQL; no managed DB |
| 4 | OPS-2/3/4 stand-ins for the test publication | **Approved (A-008)** — local DB / local filesystem / env secrets + protected key directory; production re-decisions remain open |
| 5 | Test window & teardown | **Approved (A-008)** — fixed window, then destroy + revoke |
| 6 | Network exposure | **Approved (A-008)** — restricted access per ENVIRONMENT_MATRIX staging guidance |
| 7 | Approve the amendment text | **Approved (A-008, 2026-12-15)** — recorded in `constitution.md` §11 |
| 8 | Confirm migration entrypoint & SPA publish integration | **Confirmed (2026-12-15)** — SPA publish: `frontend/dist` → `wwwroot/app/` via the `CopySpaToWebRoot` MSBuild target, verified in the workflow's publish step; migrations: `dotnet ef database update --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure --connection <cs>` (the CI pattern), run as an explicit workflow step before activation |
| 9 | Confirm synthetic test account for the authenticated probe | **Confirmed (2026-12-15)** — `Bplaboral.SeedTool seed-a11y` seeds the synthetic account from GitHub Environment secrets `BPLABORAL_TEST_AUTH_EMAIL` / `BPLABORAL_TEST_AUTH_PASSWORD` (masked, never printed or committed); the smoke check signs in via `POST /api/v1/auth/sign-in` and asserts HTTP 200 |
| 10 | Name the operator for the test window | **Approved (A-008)** — Alex Campos Velazquez |

---

## 5. What this plan does NOT do

- Does not deploy anything, provision anything, or touch production, `Legacy/`, or any real data.
- Does not close H-03, G-EVID, production OPS-2/3/4, T4-02, or any slice acceptance.
- Does not claim any slice acceptance or production authorization.
- The workflow (`.github/workflows/do-droplet-test-deploy.yml`) is **code only**: it runs exclusively on manual `workflow_dispatch` against the `do-test` GitHub Environment and cannot deploy anywhere until the owner provisions the Droplet and configures the environment secrets.

---

## 6. Next steps

1. ~~Owner approves the test-publication parameters.~~ **Done (A-007 → A-008, 2026-12-15).**
2. ~~Write the GitHub Actions workflow.~~ **Done (2026-12-15): `.github/workflows/do-droplet-test-deploy.yml`** — `workflow_dispatch`-only, `do-test` environment, ref guard (main / v* tags), build + drift check + publish, SSH deploy-key transfer, explicit EF migration step, synthetic seed, health/CSP/authenticated-probe smoke checks, `rollback`/`teardown` actions, and a run summary.
3. Owner provisions the test Droplet (Ubuntu 24.04, .NET 10 runtime, PostgreSQL 18, systemd unit, UFW/Cloud Firewall + SSH hardening, `/etc/bplaboral/bplaboral.env`, `/var/lib/bplaboral/keys`) and configures the `do-test` GitHub Environment secrets: `DO_DEPLOY_SSH_KEY`, `DO_DEPLOY_KNOWN_HOSTS`, `DO_TEST_HOST`, `BPLABORAL_TEST_DB_CONNECTION`, `BPLABORAL_TEST_AUTH_EMAIL`, `BPLABORAL_TEST_AUTH_PASSWORD` (all synthetic-only values).
4. First deployment from `workflow_dispatch` (action `deploy`), health checks green, client test window opens.
5. Teardown: `workflow_dispatch` with action `teardown`, then destroy the Droplet and revoke keys/secrets per §4.6.

---

*End of plan. No deployment, provisioning, or production action was taken; the workflow is code only and has never run.*
