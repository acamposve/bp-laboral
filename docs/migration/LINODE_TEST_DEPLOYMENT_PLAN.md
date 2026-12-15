# Linode Test Deployment Plan (Client Test Publication — Planning Only)

| Field | Value |
|---|---|
| Status | **Draft — planning only. No deployment, no provisioning, no workflow code, no production action.** |
| Date | 2026-12-15 |
| Scope | First client test publication of `Bplaboral.Web` (SPA + API, same-origin) on a single Linode instance, deployed from GitHub Actions |
| Explicitly out of scope | Production load, production cutover, any access to `Legacy/`, any real client data, any PII, any secrets in repo or CI logs |
| Governing documents | [`constitution.md`](../../constitution.md) (A-003, A-004, A-005, A-006; ADR 0003); [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md); [`TASK_BACKLOG.md`](./TASK_BACKLOG.md); [`CUTOVER_RUNBOOK.md`](./CUTOVER_RUNBOOK.md); [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md); [`BACKUP_ROLLBACK_SPEC.md`](./BACKUP_ROLLBACK_SPEC.md) |
| Related gates | **H-03 / G-EVID production-load/cutover authorization: OPEN — this plan does not close it and does not claim to** |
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

### 2.2 What needs an owner decision for Linode

A-005 named **DigitalOcean** as the production host. A Linode test publication is a **different provider and a different environment class** (client test publication, not production). Under the binding rule (constitution §12 preamble: nothing `Proposed`/`Open` is binding until `Approved <date>`), the following need explicit owner decisions **before** any provisioning or workflow code is written:

| # | Decision needed | Options | Default if approved as proposed |
|---|---|---|---|
| L-1 | **Host authorization for the test publication** | (a) Linode single instance for test publication only, production stays DigitalOcean per A-005; (b) switch the test publication to DigitalOcean to match OPS-1 exactly | (a) |
| L-2 | **Budget treatment** | (a) Test publication inside the USD 20/month all-inclusive ceiling (shared with production droplet budget); (b) separate small ceiling for the test instance, torn down after the test window | (b) — disposable instance, torn down after the client test window |
| L-3 | **Single-node local PostgreSQL for the test publication** | (a) Local PostgreSQL on the same Linode (matches OPS-1 shape, no managed DB); (b) external managed DB | (a) — consistent with A-005's "no managed cluster or additional infrastructure" |
| L-4 | **OPS-2/3/4 re-decision scope** | OPS-2 (database), OPS-3 (document storage), OPS-4 (secrets/Data Protection keys) are superseded in effect and require re-decision **before production**. For the test publication only, propose: local PostgreSQL (OPS-2 stand-in), local filesystem document store (OPS-3 stand-in), environment-based secrets + protected Data Protection key file outside the app directory (OPS-4 stand-in) | As proposed; production re-decision remains open and separate |
| L-5 | **Test window & teardown** | Fixed test window (e.g., 2 weeks), then instance destroyed; or keep-alive at reduced cost | Fixed window + teardown |
| L-6 | **Public exposure** | (a) Public internet with app-level auth only; (b) IP allow-list / VPN-style restriction per `ENVIRONMENT_MATRIX.md` staging row | (b) — matches ENVIRONMENT_MATRIX staging row (restricted allow-list) |

### 2.3 Governance step required

A short **§11 amendment (A-007)** to `constitution.md` recording the owner's approval of L-1…L-6, explicitly stating:

1. The Linode instance is a **test publication environment**, not production.
2. It uses **synthetic data only** (A-002) and grants no production authorization.
3. H-03 / G-EVID production-load/cutover authorization remains open.
4. OPS-2/3/4 re-decisions for production remain open and are not affected.

Without that amendment, this plan stays a draft and no provisioning/workflow work proceeds (constitution §12 binding rule).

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

### 6. Rollback / cleanup steps for test sessions

- **Rollback = redeploy previous release:** keep the previous release directory; symlink flip back + service restart + health check. No database rollback for additive migrations; destructive migrations would need a pre-deploy `pg_dump` (owner decision).
- **Cleanup for test sessions:** after the test window (L-5), destroy the instance (or snapshot + destroy). Revoke the deploy key, rotate the DB password, delete the GitHub Environment secrets.
- **Session teardown checklist:** instance destroyed or stopped; deploy key revoked; secrets deleted; DNS record removed; test data (synthetic) discarded with the instance.

---

## 5. Owner Approval Checklist

**Nothing in this plan is executed until every item below is answered by the owner.** Per constitution §12 binding rule, none of this is binding until approved in a §11 amendment.

| # | Decision | Options / default |
|---|---|---|
| 1 | Approve Linode as test-publication host (L-1) | Default: yes, test publication only; production stays DigitalOcean per A-005 |
| 2 | Budget treatment (L-2) | Default: disposable instance inside the USD 20/month ceiling, torn down after the test window |
| 3 | Local PostgreSQL on the same node (L-3) | Default: yes — matches OPS-1 shape; no managed DB |
| 4 | OPS-2/3/4 stand-ins for the test publication (L-4) | Default: local DB / local filesystem / env secrets + protected key file |
| 5 | Test window & teardown (L-5) | Default: fixed window (e.g., 2 weeks), then destroy + revoke |
| 6 | Network exposure (L-6) | Default: IP allow-list per ENVIRONMENT_MATRIX staging row |
| 7 | Approve the A-007 amendment text | Required before any provisioning or workflow code |
| 8 | Confirm migration entrypoint & SPA publish integration | Confirm during implementation (§4.4, §4.3) |
| 9 | Confirm synthetic test account for the authenticated probe | Synthetic-only values, stored as Environment secrets |
| 10 | Name the operator for the test window | Default: Alex Campos Velazquez (A-005 on-call) |

---

## 6. What this plan does NOT do

- Does not deploy anything, provision anything, or write any workflow/script code.
- Does not touch production, `Legacy/`, or any real data.
- Does not close H-03, G-EVID, OPS-2/3/4, or any slice acceptance.
- Does not update `TASK_BACKLOG.md` or `PROGRESS_DASHBOARD.html` with any completion claim — the backlog/dashboard are updated only when the owner approves the A-007 amendment and the work is actually delivered.

---

## 7. Next steps (after owner approval)

1. Owner approves L-1…L-6 and the A-007 amendment text.
2. Write the GitHub Actions workflow + provisioning scripts (separate PR, reviewed).
3. Provision the Linode instance (owner executes or approves each step).
4. First deployment from `workflow_dispatch`, health checks green, client test window opens.
5. Teardown per §6 cleanup checklist at window end.

---

*End of plan. No commands were executed for this document beyond repository reads; no deployment, provisioning, or production action was taken.*
