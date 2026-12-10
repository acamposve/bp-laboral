# Slice 1 closure evidence — 2026-12-10

Task: **T1-16 — Slice 1 acceptance review** (`docs/migration/TASK_BACKLOG.md`).
Scope audited: T1-01 … T1-15 as delivered through PRs #30–#39 on `main`.
All data in this review is synthetic or structural; no PII, secrets or production data.

## Exit criteria (MIGRATION_PLAN §4.2)

| # | Criterion | Status | Evidence |
|---|---|---|---|
| 1 | Company onboarding/profile/salary scales with tenant isolation | **Pass** | T1-03/T1-04; transactional onboarding, audited profile changes, band gap/overlap/salary validation; explicit `TenantId ==` predicates plus query filters |
| 2 | Identity/session: login, lockout, trial expiry server-side | **Pass** | T1-05/T1-06; PBKDF2 hashing, `SignInBlockReason` (LockedOut/TrialExpired/Inactive), 30-day trial (`AppUser.TrialDays`), fresh ticket on sign-in |
| 3 | Resource/action authorization, default deny, 30-flag mapping (A-003) | **Pass** | T1-07/T1-08; `PolicyCatalog` (25 policies, resource/action), `LegacyPermissionCatalog` (30 flags: 22 mapped / 8 superseded), `FallbackPolicy` requires authentication, `ExplicitPolicyMiddleware` rejects unnamed endpoints |
| 4 | Customer/reference tenancy (83/0/1) | **Pass** | T1-01/T1-02/T1-11/T1-12; reference tenants denied sign-in, shared rows owned by 83 read-only for customers, ETL quarantines 83/0/1 rows |
| 5 | Department access (`UserDepartmentAccess`) | **Pass** | T1-09; normalized relation, tenant-consistent composite FKs, legacy comma-list parser with quarantine |
| 6 | User administration with role ceilings and self-protection | **Pass** | T1-10; tenant-scoped list/create/update/deactivate, explicit password reset, audit trail |
| 7 | Shared catalogs and reference admin restricted to 83/0/1 | **Pass** | T1-11/T1-12; shared read-only for customers, reference CRUD platform-admin only |
| 8 | Glossary/links/documents/uploads hardened | **Pass** | T1-13; path-traversal-safe random stored names, size/type validation, RFC 5987 download names, actor-id validation, atomic replace with compensating file cleanup (this review) |
| 9 | Slice 1 screens in Spanish with WCAG 2.2 AA | **Pass** | T1-14; policy-derived navigation, antiforgery on all forms, axe scan zero serious/critical, skip link 44px target |
| 10 | Legacy routes redirect per T0-12 | **Pass** | `LegacyRouteCatalog` (99 route entries); canonical Slice 1 paths served by MVC screens |
| 11 | Synthetic ETL with explicit quarantine | **Pass** | T1-15; staged pipeline, 9 quarantine reasons, idempotent replay by SHA-256, PII-free reports |

## Verification results (2026-12-10)

- `dotnet build BPlaboral.slnx -warnaserror`: clean
- Unit tests: 115/115 · Integration (PostgreSQL 18): 81/81 · Web: 118/118 · Harness: 24/24
- Accessibility (axe, real browser, WCAG 2.2 AA): PASS
- `dotnet format --verify-no-changes`: pass
- `scan_secrets.py` / `scan_pii.py`: PASS

## Residual items (open, not blocking Slice 1 closure)

| Item | Status | Gate |
|---|---|---|
| T-3: glossary model vs D-06 interpretation | **Conciliated (2026-12-10)** — the owner reconciliation CSV (`table_reconciliation.owner.csv`, approved 2026-12-06) classifies `glosario` as a tenant-keyed table (`id_empresa` numeric key, no shared-catalog designation). The C# per-tenant glossary matches that approved disposition; the legacy "83 OR own" shared read is a legacy-screen inconsistency (the two legacy screens disagreed) and is not reproduced. Shared `83` catalogs remain limited to the catalog registry. | D-06 (resolved by owner CSV 2026-12-06) |
| T-5: document retention policy | Deferred — retention policy is D-08-gated. **Atomicity fixed (2026-12-10)**: replace commits new row + deactivation together; failed DB writes trigger compensating file deletion. | D-08 |
| T-6: upload validation | **Partially fixed (2026-12-10)**: size limit bound to `UploadPolicy.DefaultMaxFileSizeBytes`; magic-byte sniffing beyond declared type remains a deferred follow-up | — |
| Document mutation audit trail | Deferred — user/company changes are audited; document events proposed for Slice 2 | — |

## Gates NOT closed (require explicit owner authorization + evidence)

- **D-04** (benefit formulas) — untouched, still blocks benefits work.
- **D-05** — untouched.
- **D-08** (hosting, secret store, retention) — blocks final shape of hosting/retention; retention deferred.
- **G-EVID** — production data load remains blocked; ETL is staged synthetic only.

## Legacy writer ownership

Per MIGRATION_PLAN §4.2 and T0-12: the legacy PHP application remains the writer of record
until the owner signs the cutover; the C# side is read/verify only for Slice 1 data. Rollback
is possible: no legacy schema was modified; all new tables are additive (`legacy_*`, content,
audit tables) and the EF migrations apply/revert cleanly (verified by `PostgresMigrationTests`).
