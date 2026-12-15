# Linode Test Deployment Plan (Client Test Publication — Planning Only)

| Field | Value |
|---|---|
| Status | **Approved (A-007, 2026-12-15); deployment workflow implemented (2026-12-15) — code only, not executed. No deployment, no provisioning, no production action.** |
| Date | 2026-12-15 (A-007 amendment recorded 2026-12-15) |
| Scope | First client test publication of `Bplaboral.Web` (SPA + API, same-origin) on a single Linode instance, deployed from GitHub Actions |
| Explicitly out of scope | Production load, production cutover, any access to `Legacy/`, any real client data, any PII, any secrets in repo or CI logs |
| Governing documents | [`constitution.md`](../../constitution.md) (A-003, A-004, A-005, A-006, **A-007**; ADR 0003); [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md); [`TASK_BACKLOG.md`](./TASK_BACKLOG.md); [`CUTOVER_RUNBOOK.md`](./CUTOVER_RUNBOOK.md); [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md); [`BACKUP_ROLLBACK_SPEC.md`](./BACKUP_ROLLBACK_SPEC.md) |
| Related gates | **H-03 / G-EVID production-load/cutover authorization: OPEN — this plan does not close it and does not claim to** |
| Operator | Alex Campos Velazquez (on-call/break-glass for the test window, per A-005/A-007) |
| Authorised actions | Documentation only. No live deployment, no provisioning, no workflow/scripts written in this change. |

> **No production execution.** This document plans a **client test/staging publication** using strictly synthetic data (A-002). It is not a production deployment and does not authorize production load or cutover. The production-load/cutover authorization (H-03 / G-EVID clarification, A-005 §6) remains open and is untouched by this plan.

> **No PII or secrets.** This document contains no real rows, names, salaries, credentials, or connection strings. All examples are synthetic placeholders (A-002). No `Legacy/` access is required or performed.

---

## 1. Scope & Boundaries

### 1.1 What this is

A **single-tenant test publication** for client review:

- One Linode instance running `Bplaboral.Web` (net10.0) serving the built SPA **same-origin** (no Node in production).
- Local PostgreSQL on the same instance, dedicated test database.
- Deployed from GitHub Actions on explicit trigger only.
- **Synthetic data only** — the same synthetic fixtures used in CI (A-002), loaded via the existing seed tool (`tests/Bplaboral.SeedTool`).

### 1.2 What this is NOT

| This plan does NOT | Because |
|---|---|
| Authorize production load or cutover | H-03 / G-EVID production-load authorization remains open (A-005 §6) |
| Touch `Legacy/` in any way | A-002: legacy tree is never versioned; no access authorized |
| Use real client data or PII | A-002: synthetic-only fixtures; no anonymization path |
| Put secrets in repo or CI logs | Constitution §9 rule 8; `ENVIRONMENT_MATRIX.md` §Secrets |
| Replace the production cutover runbook | `CUTOVER_RUNBOOK.md` remains the only cutover authority |
| Close any gate or claim slice acceptance | No gate is closed by a test publication |

### 1.3 Relationship to the production runbook

The Linode test publication is a **predecessor rehearsal** for the D-08/OPS-1 production shape (single node, local PostgreSQL, no managed services). It exercises the same deployment mechanics (build → publish → migrate → health check) on a disposable instance with synthetic data, so lessons feed the cutover runbook without touching it.

---

## 2. Governance & Budget Reconciliation

### 2.1 What A-005 already covers

A-005 (2026-12-13) resolved, for **production**:

| Parameter | Approved value (A-005) |
|---|---|
| OPS-1 hosting | Single DigitalOcean droplet, no managed cluster or additional infrastructure |
| OPS-10 budget | **USD 20/month all-inclusive** ceiling |
| On-call / break-glass | Alex Campos Velazquez |
| OPS-6 RPO | 15 days (full backup every 15 days) |
| OPS-6 RTO/SLA | 4 hours |
| OPS-7 retention | 7-day full-backup retention, **no WAL/PITR** unless separately budgeted and contracted |

### 2.2 Owner decisions for Linode (approved 2026-12-15, A-007)

A-005 named **DigitalOcean** as the production host. A Linode test publication is a **different provider and a different environment class** (client test publication, not production). The owner approved the following parameters on 2026-12-15, recorded as amendment **A-007** in `constitution.md` §11:

| # | Decision | Approved value (A-007, 2026-12-15) |
|---|---|---|
| L-1 | **Host authorization for the test publication** | Linode single instance for the client test publication only; production stays DigitalOcean per A-005 |
| L-2 | **Budget treatment** | Disposable test instance with its own small budget ceiling, torn down after the test window; distinct from the A-005 USD 20/month production ceiling |
| L-3 | **Database shape** | Single-node local PostgreSQL on the same Linode instance; no managed external DB |
| L-4 | **OPS-2/3/4 test-only stand-ins** | Local PostgreSQL (OPS-2 stand-in), local filesystem document store (OPS-3 stand-in), environment-based secrets + protected Data Protection key file outside the app directory (OPS-4 stand-in). Production OPS-2/3/4 re-decisions remain open and separate |
| L-5 | **Test window & teardown** | Fixed test window followed by teardown/cleanup (instance destroyed, keys/secrets revoked) |
| L-6 | **Network exposure** | Restricted network access per `ENVIRONMENT_MATRIX.md` staging guidance (allow-list, not public) |
| Operator | On-call/break-glass for the test window | Alex Campos Velazquez |

### 2.3 Governance step (completed)

Amendment **A-007** (2026-12-15) in `constitution.md` §11 records the owner's approval of L-1…L-6 and the operator, explicitly stating:

1. The Linode instance is a **test publication environment**, not production.
2. It uses **synthetic data only** (A-002) and grants no production authorization.
3. H-03 / G-EVID production-load/cutover authorization remains open.
4. OPS-2/3/4 re-decisions for production remain open and are not affected.
5. T4-02 and all slice acceptances remain open and are not affected.

With A-007 recorded, the plan parameters are approved; **execution (provisioning, workflow code, deployment) still requires the owner to initiate each step** and remains out of scope of documentation changes.

---

## 3. Linode Instance & PostgreSQL Setup

### 3.1 Instance requirements

| Item | Specification |
|---|---|
| Plan | Shared 4 GB / 2 vCPU (Nanode 4 GB class; fits USD 20/month ceiling; sized for .NET 10 + PostgreSQL + SPA static files) |
| OS | Ubuntu 24.04 LTS |
| Runtime | .NET 10 runtime (ASP.NET Core Runtime 10.0.x) — no SDK on the server; publish from CI |
| Database | PostgreSQL 18.6 (same major as CI/test harness) |
| Node.js | **Not installed** — the SPA is built in CI and served by `Bplaboral.Web` as static files (same-origin), per ADR 0003 / D-09 |
| Users | `deploy` (deployment user, key-only SSH), `bplaboral` (app service user, no login shell) |
| Service | `systemd` unit `bplaboral-web.service` running the published app |

### 3.2 PostgreSQL setup

- Dedicated cluster or instance-local cluster on the same host, listening on **localhost only** (no external interface).
- **Least-privilege DB user:** application user owns only the `bplaboral` database; no superuser, no `CREATEROLE`, no cross-database access. Migrations run with this user (it owns the schema).
- **Separate migration vs. runtime users (proposed):** a `bplaboral_migrator` user with DDL rights and a `bplaboral_app` user with DML-only rights; EF migrations run as migrator, the app runs as app user. (Owner to confirm in the approval checklist.)
- `pg_hba.conf`: `scram-sha-256` over localhost socket/TCP only.
- **Backups:** `pg_dump` full backup nightly to local disk + offloaded off-instance (e.g., object storage) if budget allows; 7-day retention mirroring OPS-7. For a short test window, a pre-test-window full backup + teardown is acceptable (owner decision L-5).
- **No production data ever.** The database is loaded exclusively with synthetic fixtures via the seed tool.

### 3.3 Firewall / SSH hardening

- **Firewall (ufw or Linode Cloud Firewall):** allow 22 (SSH) from owner IP(s) only, 80/443 public; **block 5432 externally** (PostgreSQL localhost-only anyway).
- **SSH:** key-only authentication (`PasswordAuthentication no`, `PermitRootLogin no`), owner + CI deploy key only.
- **Automatic security updates:** unattended-upgrades for security patches.
- **fail2ban** for SSH brute-force protection.
- **TLS:** Let's Encrypt certificate via a test subdomain (e.g., `test.<client-domain>`), HTTP→HTTPS redirect; renewal automated (certbot timer).

### 3.4 Secrets & Data Protection keys

- **No secrets in repo or CI logs** (constitution §9 rule 8). All secrets live in:
  - **GitHub Actions secrets/environment** (repository or environment-scoped): SSH private key (deploy key), DB password, OTLP endpoint headers if used.
  - **Server-side:** systemd environment file (`/etc/bplaboral/bplaboral.env`, root-owned, 600) sourced by the service; never committed.
- **Data Protection keys (ASP.NET Core):** persisted to a protected directory **outside the app directory** (e.g., `/var/lib/bplaboral/keys`, owned by the service user, 700), so sessions survive restarts and keys are not readable via the app. This is the OPS-4 stand-in for the test publication; the production OPS-4 re-decision remains open.
- **Connection string:** provided via the environment file, never in appsettings.json committed values.

---

## 4. GitHub Actions Workflow Design

### 4.1 Trigger control

- **`workflow_dispatch` only** (manual trigger from an explicit branch/ref input). No push-triggered deploys to the test instance.
- Optional `environment` GitHub Environments protection: require owner approval as a reviewer before the job runs (defense in depth on top of `workflow_dispatch`).
- The workflow ref input must be restricted to `main` (or a release tag) — never deploy an arbitrary branch.

### 4.2 Authentication to the instance

- **SSH key authentication only** (no passwords). A dedicated **deploy keypair** generated for CI:
  - **Public key** on the Linode `deploy` user's `authorized_keys`.
  - **Private key** in a **GitHub Environment secret** (e.g., `LINODE_DEPLOY_SSH_KEY`), environment-scoped, not a repository-wide secret.
  - `known_hosts` pinned in the secret `LINODE_DEPLOY_KNOWN_HOSTS` to prevent MITM.
  - Restrict the key on the server via `command=` / `from=` restrictions in `authorized_keys` if feasible.
- No cloud API tokens on the server; CI talks to the instance only over SSH.

### 4.3 Build & publish steps

1. **Frontend build** (CI runner): `npm ci`, `npm run generate:api` (verify no drift), `npx tsc --noEmit`, `npx vitest run`, `npx vite build` → `frontend/dist`.
2. **Backend publish** (CI runner): `dotnet publish src/Bplaboral.Web -c Release -o publish/` with the SPA output copied into `wwwroot` (same-origin serving; verify the publish process already integrates the SPA — confirm during implementation).
3. **Artifact:** single self-contained or framework-dependent publish output + `wwwroot` with the SPA.
4. **Transfer:** `rsync`/`scp` over SSH to `/opt/bplaboral/app` (staging directory first, then atomic symlink flip).

### 4.4 EF Core migration handling

- Migrations run **on the test DB** as the migrator user, from the published app bundle: `dotnet Bplaboral.Web.dll --migrate` (or a dedicated migration entrypoint — confirm the app's existing migration path during implementation).
- **Migration drift check:** the workflow fails if the model has pending changes (`dotnet ef migrations has-pending-model-changes` in CI before publish).
- **No auto-migration at app startup in the test environment** unless the app already does this — confirm during implementation; prefer explicit migration step in the workflow for auditability.

### 4.5 Health check verification

- After service restart: poll `/health` (or the app's readiness endpoint) until 200, with timeout.
- Verify the SPA loads (HTTP 200 on `/` and one SPA route), one authenticated API probe with a **synthetic** test account (credentials from GitHub Environment secrets, synthetic-only values).
- Verify CSP headers present (per A-006: `style-src 'self' 'unsafe-inline'` for Emotion; all other directives same-origin).

### 4.6 Rollback / cleanup steps for test sessions

- **Rollback = redeploy previous release:** keep the previous release directory; symlink flip back + service restart + health check. No database rollback for additive migrations; destructive migrations would need a pre-deploy `pg_dump` (owner decision).
- **Cleanup for test sessions:** after the test window (L-5), destroy the instance (or snapshot + destroy). Revoke the deploy key, rotate the DB password, delete the GitHub Environment secrets.
- **Session teardown checklist:** instance destroyed or stopped; deploy key revoked; secrets deleted; DNS record removed; test data (synthetic) discarded with the instance.

---

## 5. Owner Approval Checklist

**Items 1–7 and 10 were approved by the owner on 2026-12-15 (A-007).** Items 8–9 were confirmed
during the workflow implementation (2026-12-15, `feat/linode-test-deploy-workflow`).

| # | Decision | Status |
|---|---|---|
| 1 | Approve Linode as test-publication host (L-1) | **Approved (A-007, 2026-12-15)** — test publication only; production stays DigitalOcean per A-005 |
| 2 | Budget treatment (L-2) | **Approved (A-007)** — disposable instance with its own small ceiling, torn down after the test window; distinct from the A-005 production ceiling |
| 3 | Local PostgreSQL on the same node (L-3) | **Approved (A-007)** — single-node local PostgreSQL; no managed DB |
| 4 | OPS-2/3/4 stand-ins for the test publication (L-4) | **Approved (A-007)** — local DB / local filesystem / env secrets + protected key file; production re-decisions remain open |
| 5 | Test window & teardown (L-5) | **Approved (A-007)** — fixed window, then destroy + revoke |
| 6 | Network exposure (L-6) | **Approved (A-007)** — restricted access per ENVIRONMENT_MATRIX staging guidance |
| 7 | Approve the A-007 amendment text | **Approved (A-007, 2026-12-15)** — recorded in `constitution.md` §11 |
| 8 | Confirm migration entrypoint & SPA publish integration | **Confirmed (2026-12-15)** — SPA publish: `frontend/dist` → `wwwroot/app/` via the `CopySpaToWebRoot` MSBuild target, verified in the workflow's publish step; migrations: `dotnet ef database update --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure --connection <cs>` (the CI pattern), run as an explicit workflow step before activation |
| 9 | Confirm synthetic test account for the authenticated probe | **Confirmed (2026-12-15)** — `Bplaboral.SeedTool seed-a11y` seeds the synthetic account from GitHub Environment secrets `BPLABORAL_TEST_AUTH_EMAIL` / `BPLABORAL_TEST_AUTH_PASSWORD` (masked, never printed or committed); the smoke check signs in via `POST /api/v1/auth/sign-in` and asserts HTTP 200 |
| 10 | Name the operator for the test window | **Approved (A-007)** — Alex Campos Velazquez |

---

## 6. What this plan does NOT do

- Does not deploy anything, provision anything, or touch production, `Legacy/`, or any real data.
- Does not close H-03, G-EVID, production OPS-2/3/4, T4-02, or any slice acceptance.
- Does not claim any slice acceptance or production authorization.
- The workflow (`.github/workflows/linode-test-deploy.yml`) is **code only**: it runs exclusively
  on manual `workflow_dispatch` against the `linode-test` GitHub Environment and cannot deploy
  anywhere until the owner provisions the instance and configures the environment secrets.

---

## 7. Next steps (after A-007)

1. ~~Owner approves L-1…L-6 and the A-007 amendment text.~~ **Done (A-007, 2026-12-15).**
2. ~~Write the GitHub Actions workflow.~~ **Done (2026-12-15): `.github/workflows/linode-test-deploy.yml`** — `workflow_dispatch`-only, `linode-test` environment, ref guard (main / v* tags), build + drift check + publish, SSH deploy-key transfer, explicit EF migration step, synthetic seed, health/CSP/authenticated-probe smoke checks, `rollback`/`teardown` actions, and a run summary.
3. Owner provisions the Linode instance (Ubuntu 24.04, .NET 10 runtime, PostgreSQL 18, systemd unit, ufw/SSH hardening, `/etc/bplaboral/bplaboral.env`, Data Protection key directory) and configures the `linode-test` GitHub Environment secrets: `LINODE_DEPLOY_SSH_KEY`, `LINODE_DEPLOY_KNOWN_HOSTS`, `LINODE_TEST_HOST`, `BPLABORAL_TEST_DB_CONNECTION`, `BPLABORAL_TEST_AUTH_EMAIL`, `BPLABORAL_TEST_AUTH_PASSWORD` (all synthetic-only values).
4. First deployment from `workflow_dispatch` (action `deploy`), health checks green, client test window opens.
5. Teardown: `workflow_dispatch` with action `teardown`, then destroy the instance and revoke keys/secrets per §4.6.

---

*End of plan. No commands were executed for this document beyond repository reads; no deployment, provisioning, or production action was taken.*
