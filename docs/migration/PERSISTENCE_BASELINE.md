# Persistence Baseline — EF Core + PostgreSQL (T0-06a)

| Field | Value |
|---|---|
| Status | **Implemented and verified (2026-12-08)** — T0-06a infrastructure, T2-08 canonical valuation table and Slice 1 tenant foundation |
| Task | `T0-06a` and `T0-06b`; parent `T0-06` **Done** (2026-12-08) |
| Scope | EF Core 10.0.15 + Npgsql 10.0.4 baseline, typed options, DI wiring, migrations assembly, T2-08 canonical snapshot, Slice 1 `tenants`/`catalog_items`, `app_users`, company onboarding, profile/scale, department-scope and user-audit tables, tests |
| Out of scope | legacy table mapping, other business entities, relationships, repositories, ETL, imports, alternate formulas, production deployment |
| Governing documents | [`constitution.md`](../../constitution.md) §2/§4/§7/§9; [ADR 0002](../../docs/adr/0002-sdk-11-0-100-pin.md); [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md) §3; [`OBSERVABILITY_SPEC.md`](./OBSERVABILITY_SPEC.md) |

> **No secrets in this document.** Only configuration key names, commands, and placeholders. Connection strings are supplied externally and are never committed, logged, or echoed.

---

## 1. What the baseline provides

| Capability | Where |
|---|---|
| `DbContext` with the approved canonical valuation snapshot entity | `src/Bplaboral.Infrastructure/Persistence/BplaboralDbContext.cs` |
| Typed options (`ConnectionString`, `EnableDetailedErrors`, `MaxRetryCount`) | `src/Bplaboral.Infrastructure/Persistence/DatabaseOptions.cs` |
| Provider + migrations-assembly configuration in one place | `src/Bplaboral.Infrastructure/Persistence/PersistenceConfiguration.cs` |
| Design-time factory for `dotnet ef` (no web host, no credentials) | `src/Bplaboral.Infrastructure/Persistence/BplaboralDbContextFactory.cs` |
| Composition-root registration (conditional) | `src/Bplaboral.Web/Configuration/PersistenceServiceCollectionExtensions.cs` |
| Baseline + `AddValuationScoreSnapshots` + `AddTenantFoundation` + `AddIdentityTrial` + `AddCompanyOnboarding` + `AddCompanyProfileScales` + `AddDepartmentScope` + `AddUserAdministration` + `AddReferenceCatalogAdmin` + `AddValuationAndBands` + `AddAnnualBandParameters` migrations | `src/Bplaboral.Infrastructure/Migrations/` |
| Pinned EF tooling (`dotnet-ef` 10.0.15) | `.config/dotnet-tools.json` |
| Aspire injection of the documented key | `src/Bplaboral.AppHost/AppHost.cs` |

**Deliberately absent:** legacy table mappings, additional business entities, relationships, `IRepository<T>`, per-table repositories, CQRS/MediatR, ETL, grade derivation, and alternate formulas. Target tables are `valuation_score_snapshots`, `tenants`, `catalog_items`, `app_users`, `companies`, `company_sectors`, `company_product_services` and `company_matrices`, `company_salary_scales`, `company_salary_scale_bands` and `company_profile_audits`, `departments`, `user_department_access` and `user_management_audits`, `job_valuations`, `salary_band_parameters` and `compensation_period_inputs`, `legacy_month_codes`, `export_audits`, `imported_valuations`, `slice2_import_staging_rows` and `slice2_import_quarantine`; `catalog_items` has a normalized unique key for reference administration; `tenant_id_seq` allocates new customer ids while legacy tenant ids stay frozen; legacy schema remains unmapped and governed by the signed T0-03 dispositions.

---

## 2. Architecture

```text
Bplaboral.Web            (composition root, HTTP edge)
  └─ AddBplaboralPersistence(configuration)   ← decides *whether* to register
        │
        └─ Bplaboral.Infrastructure          (persistence internals)
              ├─ DatabaseOptions              typed configuration, no hosting dependency
              ├─ PersistenceConfiguration     provider, retries, migrations assembly
              ├─ BplaboralDbContext           canonical valuation snapshot model only
              └─ Migrations/                  schema source of truth (constitution §2)
```

- `Infrastructure` keeps **no** hosting/DI dependency outside EF Core itself; the decision to register is made by the composition root.
- `Application` and `Domain` are untouched: no EF Core, no Npgsql, no ASP.NET (`ArchitectureTests` still enforce this).
- No repository abstraction is introduced (`constitution.md` §2). Use cases will consume `BplaboralDbContext` directly when they exist.

---

## 3. Configuration

| Key | Required | Purpose |
|---|---|---|
| `ConnectionStrings:Default` | Only when persistence is used | PostgreSQL connection string (`ENVIRONMENT_MATRIX.md` §3) |
| `Database:MaxRetryCount` | No (default `3`) | Transient-failure retries; `0` disables retries |
| `Database:EnableDetailedErrors` | No (default `false`) | EF detailed errors; keep off outside local debugging |

Supply the connection string externally — never in a committed settings file:

```bash
# Local developer (user-secrets, preferred)
dotnet user-secrets --project src/Bplaboral.Web set "ConnectionStrings:Default" \
  "Host=127.0.0.1;Port=5432;Database=bplaboral_dev;Username=bplaboral;Password=<from-secret-store>"

# Or process environment
export ConnectionStrings__Default="Host=127.0.0.1;Port=5432;Database=bplaboral_dev;Username=bplaboral"
```

### 3.1 Two distinct states

| State | Behaviour | Rationale |
|---|---|---|
| Key absent or blank | The context is **not registered**. The application starts and serves `/alive` normally. Resolving `BplaboralDbContext` fails loudly in DI. | Fail-safe: no fake provider, no accidental connection. Web tests and ASP.NET-only work need no database. |
| Key present but malformed | The host **fails at startup** with an `OptionsValidationException` that never contains the value. A string that parses but names no host or no database is also rejected, so traffic cannot silently default to `localhost`. | Fail-closed on a broken setting; the message cannot leak the string. |

Enforcing *deployment* prerequisites (staging/production must have a database, key ring, storage, audit) is owned by `T0-11b` and is intentionally not implemented here.

### 3.2 Aspire

**Current behaviour — delivered and locally evidenced by `T0-05b`, 2026-12-06.** PostgreSQL is part of
the default local composition: `Aspire:UsePostgres` is `true` in the code default and explicitly in
`src/Bplaboral.AppHost/appsettings.json` and `appsettings.Development.json`. A local AppHost run started `postgres:18.6`; `/health` returned `200` `{"status":"ready"}` and `/alive` returned `200` `{"status":"alive"}`. The AppHost adds the
PostgreSQL resource and injects its connection string under the documented key:

```csharp
web.WithEnvironment("ConnectionStrings__Default", database).WaitFor(database);
```

`Aspire__UsePostgres=false` (environment variable) or `"UsePostgres": false` in the AppHost settings
runs the web application alone, without a database. So Aspire, `dotnet run`, and tests all read the
same key — no second connection-string name exists.

**Historical observation (2026-12-06 audit of T0-05/T0-06a), kept as evidence.** This file previously
said: *"The existing opt-in switch is unchanged: the AppHost adds PostgreSQL only when
`Aspire:UsePostgres=true`"*, with the key `false` by default, so the default local environment had no
database. That is superseded by `T0-05b`; the injection point above is unchanged and remains the only
one.

---

## 4. Migrations

Migrations live in `Bplaboral.Infrastructure` (`PersistenceConfiguration.MigrationsAssembly`), so the schema source of truth is independent of the web host (`constitution.md` §2).

```bash
dotnet tool restore                       # pins dotnet-ef 10.0.15
dotnet ef migrations list --no-connect --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure
dotnet ef migrations add <Name> --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure --output-dir Migrations
dotnet ef migrations script --idempotent --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure   # offline, no database needed
dotnet ef database update --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure                   # requires ConnectionStrings__Default
```

**Design-time behaviour without configuration (audit fix, 2026-12-06).** The design-time factory reads `ConnectionStrings__Default`. When it is absent it uses a deliberately **unconnectable** placeholder (`127.0.0.1:1`), so:

- metadata commands keep working offline (`migrations add`, `migrations script`, `migrations list --no-connect`);
- any command that would write to a database (`database update`, `database drop`) fails immediately with `Failed to connect to 127.0.0.1:1` instead of silently migrating whatever database answers on the default PostgreSQL port.

Export the variable before any command that touches a database.

### 4.1 Baseline and canonical score migration

`InitialInfrastructureBaseline` has empty `Up`/`Down` on purpose; `AddValuationScoreSnapshots` adds `valuation_score_snapshots`; `AddTenantFoundation` adds the Slice 1 `tenants` and `catalog_items` tables (bigint identity for catalog rows, legacy-preserved bigint tenant ids, bounded strings, `timestamptz`, explicit tenant kind); `AddIdentityTrial` adds `app_users` and the `tenant_id_seq` for new customer ids; `AddCompanyOnboarding` adds the company, sector/product link and default-matrix tables; `AddCompanyProfileScales` adds salary-scale headers/bands and the profile audit trail; `AddDepartmentScope` adds departments and tenant-consistent user grants; `AddUserAdministration` adds the user-management audit trail; `AddReferenceCatalogAdmin` adds `catalog_items.NormalizedName` and its unique index. The baseline journal remains EF Core's own table:

```sql
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);
```

The empty baseline established the Slice 0 schema; the canonical table and the Slice 1 tenant foundation are the first approved target tables. Applying, reverting, and reapplying all twenty-two migrations is verified against a real PostgreSQL server (§5). Automatic migration on startup is **not** enabled, and no production database update is authorised by this document (`D-08`).

### 4.2 Deployment script: use the idempotent form

Verified on 2026-12-06 against PostgreSQL 18:

| Script form | First run | Second run |
|---|---|---|
| `migrations script` (plain) | OK — creates the journal and inserts the history row | **FAILS** with `duplicate key value violates unique constraint "PK___EFMigrationsHistory"`. The plain form is **not** idempotent. |
| `migrations script --idempotent` | OK | OK — guarded by `DO $EF$ ... IF NOT EXISTS ... END $EF$` |

**Recommended procedure:** generate the deployment script with `--idempotent` so a retried or repeated execution is safe. `Idempotent_deployment_script_can_be_applied_twice` pins this behaviour so a regression cannot pass silently.

> **This is a property of the generated script, not an approved deployment policy.** Which environment receives which script, who executes it, how it is approved, and whether migrations run during a deploy window are all part of `D-08`, which remains **Open**. No operational approval is implied here.

---

## 5. Tests

| Suite | Location | Needs PostgreSQL |
|---|---|---|
| Model shape, provider, configuration validation | `tests/Bplaboral.IntegrationTests/Persistence/BplaboralDbContextModelTests.cs` | No |
| Composition root, fail-safe start, provider registration | `tests/Bplaboral.WebTests/PersistenceRegistrationTests.cs` | No |
| Apply / roll back / reapply / idempotent script / legacy-table exclusion | `tests/Bplaboral.IntegrationTests/Persistence/PostgresMigrationTests.cs` | **Yes** |
| Canonical/direct/incomplete provenance persistence | `tests/Bplaboral.IntegrationTests/Persistence/ValuationScorePersistenceTests.cs` | **Yes** |

> **CI executes PostgreSQL for real (T0-07a, 2026-12-06).** `.github/workflows/backend-quality.yml` provisions an ephemeral `postgres:18.6` service container with a `pg_isready` health check, exports `BPLABORAL_TEST_POSTGRES` for the job, and sets `BPLABORAL_REQUIRE_POSTGRES=1`. With that flag a missing or unreachable server **fails** the run instead of skipping, so the pipeline can never report green while the migration tests were skipped. Details in §5.2.

### 5.1 Running the PostgreSQL tests

The suite looks for the `BPLABORAL_TEST_POSTGRES` environment variable (an **admin** connection string). Each test creates a uniquely named database and drops it afterwards, so nothing existing is touched.

Without that variable the PostgreSQL tests are reported as **Skipped** — never as passed.

```bash
export BPLABORAL_TEST_POSTGRES="Host=127.0.0.1;Port=5432;Username=test_admin;Database=postgres"
dotnet test BPlaboral.slnx
```

Ephemeral server without touching an existing installation (Windows, PostgreSQL binaries required):

```powershell
initdb -D C:\temp\bplaboral-pg\data -U bplaboral_test --auth=trust --encoding=UTF8 --no-locale
Start-Process "C:\Program Files\PostgreSQL\18\bin\postgres.exe" `
  -ArgumentList '-D','C:\temp\bplaboral-pg\data','-p','55432','-h','127.0.0.1' -WindowStyle Hidden
$env:BPLABORAL_TEST_POSTGRES = 'Host=127.0.0.1;Port=55432;Username=bplaboral_test;Database=postgres'
dotnet test BPlaboral.slnx
pg_ctl -D C:\temp\bplaboral-pg\data stop -m fast    # then delete the directory
```

A container/CI service works the same way: point the variable at it. The remaining harness types (golden-master, ETL, security matrix, accessibility) are still owned by `T0-07`.

### 5.2 CI design (T0-07a)

| Element | Value | Why |
|---|---|---|
| Image | `postgres:18.6` | Explicit patch tag, never `latest`. It is the image the Aspire AppHost provisions, so CI and local composition agree. |
| Service | GitHub Actions `services.postgres`, published on `127.0.0.1:5432` for the job | Ephemeral container with no volume: destroying the runner destroys the data. |
| Health check | `pg_isready -U bplaboral_ci -d bplaboral_ci` (5 s interval, 12 retries, 10 s start period) | GitHub fails the job if the service never becomes healthy. |
| Preflight step | Waits up to 60 s for `127.0.0.1:5432` to accept a connection, using bash `/dev/tcp` only | Separates "service down" from "test logic" and needs no extra tool. |
| Credentials | **Fixed CI-only pair**: user `bplaboral_ci`, password `bplaboral_ci_ephemeral` | Literal values on purpose. The instance is a container that lives for one job, holds nothing of value, has no volume and is not reachable from outside the runner; it grants no access to any other system. Moving the pair to GitHub secrets would add indirection without protection. Never reuse it outside this throwaway service. |
| `BPLABORAL_TEST_POSTGRES` | Admin connection string for the job | Each test creates and drops its own uniquely named database. No shared or production database is ever touched. |
| `BPLABORAL_REQUIRE_POSTGRES` | `1` | A missing or unreachable server **fails** the run instead of skipping, so the pipeline cannot report a false green. |
| No-skip assertion | `dotnet test --logger trx` writes one TRX file per test project; `scripts/verify_trx_results.py` then inspects **all** of them | Fails when no TRX exists, when a TRX cannot be parsed, when a TRX holds no results, and when any result is `NotExecuted` (listing the skipped test names). Exit codes: 0 clean, 1 skipped results, 2 no TRX file, 3 unparsable or empty. It does not rely on a shell pipeline's exit status. |
| Steps preserved | locked restore, `dotnet format --verify-no-changes`, Debug and Release builds with `-warnaserror`, full `dotnet test` | Same gates as before, plus the database the integration tests need. |

Local development keeps the previous behaviour: without `BPLABORAL_TEST_POSTGRES` the PostgreSQL tests are reported as **Skipped**, so a workstation with no database is not blocked.

**Added by T0-05b.** `tests/Bplaboral.WebTests/ReadinessEndpointTests.cs` uses the same convention: the *reachable* readiness case is a `[SkippableFact]` that skips without `BPLABORAL_TEST_POSTGRES` and **fails** when `BPLABORAL_REQUIRE_POSTGRES=1`, so the no-skip assertion covers it too. When that change landed the suite reported **46 results** (UnitTests 5, IntegrationTests 22, WebTests 19); that figure is the historical count of that moment, not the current one. The readiness-probe consolidation that followed split `ReadinessProbeResourceTests` into three cases, so the current count is **50 results** (UnitTests 5, IntegrationTests 22, WebTests 23), observed with `dotnet test BPlaboral.slnx --logger trx`: the per-project totals are 5 / 22 / 23 and the three TRX files aggregate to 50 results (43 passed and 7 skipped on a machine without PostgreSQL; the skips are the six migration tests plus the reachable-readiness test). The 42-result figures recorded below remain the historical T0-07a observations and are not rewritten.

**One TRX file per project.** `dotnet test` runs each test project separately, so an explicit `LogFileName` would make later projects overwrite earlier ones and the assertion would only inspect the last project. The workflow therefore uses the default TRX naming and `scripts/verify_trx_results.py` aggregates every file (3 files, 42 results at the time of that verification). Verified 2026-12-06: the earlier `LogFileName=results.trx` form produced a single 22-result file. CI run [47644719395](https://github.com/acamposve/bp-laboral/actions/runs/47644719395) confirmed the script on `ubuntu-latest`: `Inspected 3 TRX file(s), 42 result(s): Passed=42.` followed by `No tests were skipped.`

**Verified in CI (2026-12-06).** PR #10, run [47642503531](https://github.com/acamposve/bp-laboral/actions/runs/47642503531): the preflight logged `PostgreSQL accepted a connection on attempt 1`, and the test step reported `Failed: 0, Passed: 5, Skipped: 0` (UnitTests), `Failed: 0, Passed: 22, Skipped: 0` (IntegrationTests — the six PostgreSQL cases executed) and `Failed: 0, Passed: 15, Skipped: 0` (WebTests). Total 42 executed, 0 skipped.

**No-skip assertion confirmed in CI (2026-12-06).** PR #11, run [47643571540](https://github.com/acamposve/bp-laboral/actions/runs/47643571540): the same counts, and the new step logged `No tests were skipped.` The run log also masks the connection string password (`Password=bplaboral_ci;***`), so the literal credential does not appear in published logs.

### 5.3 Guard behaviour of the six migration tests

Executed on 2026-12-06 by running the **real** `PostgresMigrationTests` class (`--filter FullyQualifiedName~PostgresMigrationTests`), not the guard method in isolation:

| Scenario | Variables | Result |
|---|---|---|
| A — local, no database | none | `Failed: 0, Passed: 0, Skipped: 6` |
| B — required, no database | `BPLABORAL_REQUIRE_POSTGRES=1` | `Failed: 6, Passed: 0, Skipped: 0` — message: `BPLABORAL_TEST_POSTGRES is not set while BPLABORAL_REQUIRE_POSTGRES=1 ... refusing to skip the test` |
| C — database available | both variables | `Failed: 0, Passed: 6, Skipped: 0` |
| D — configured but unreachable | `BPLABORAL_TEST_POSTGRES` pointing at a closed port | `Failed: 6, Passed: 0, Skipped: 0` — `Npgsql.NpgsqlException: Failed to connect to 127.0.0.1:59999` |

Each test calls `PostgresTestDatabase.EnsureAvailable()` exactly once; the decision lives in that single method (configured → continue, required and missing → throw, otherwise → skip). No test duplicates the logic.

**Audit note (2026-12-06).** A follow-up report claimed the tests still contained `Skip.IfNot(...)` before `EnsureAvailable()`, and that `backend-quality.yml` restored twice (locked and unlocked). Neither is present on `main` at `80bfba6`: the only `Skip.If` call in the solution is the single one inside `EnsureAvailable()`, and the workflow contains one restore, already `--locked-mode`. No code change was made for those two claims. The documentation of the credential *was* imprecise and is corrected above.


**What CI does not do:** no migration is applied to a shared or production database, no deployment is performed, and the golden-master/ETL/security/accessibility harnesses still do not exist (`T0-07` remains open for them).

---

## 6. Version compatibility

| Component | Version | Note |
|---|---|---|
| .NET target framework | `net10.0` | Unchanged — SDK 11 does **not** authorise a TFM move (`ADR 0002`) |
| .NET SDK | `11.0.100` | Pinned in `global.json` |
| Runtime | `10.0.15` | Installed shared framework |
| `Microsoft.EntityFrameworkCore` / `.Design` | `10.0.15` | Unchanged from the approved baseline |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.4` | Requires EF Core `[10.0.15, 11.0.0)` |
| `dotnet-ef` (local tool) | `10.0.15` | Now matches the runtime; the earlier global `10.0.3` produced a version-mismatch warning |
| `Xunit.SkippableFact` | `1.5.85` | Test-only; needed so unconfigured PostgreSQL tests report **Skipped** instead of a false pass |

---

## 7. Security and observability rules applied

- No credential, key, or connection string exists in source, settings, or docs; configuration comes from user-secrets/environment.
- `EnableSensitiveDataLogging` is never enabled; EF parameter values are not logged.
- `EnableDetailedErrors` defaults to `false`; detailed errors are opt-in for local debugging only.
- The options validator never echoes the connection string in its failure message (asserted by test).
- `BplaboralDbContext` resolution happens per scope; no long-lived connection is held by the scaffold.

---

## 8. Known limitations and risks

1. **Slice 1 tenant/identity/company foundation exists** (`tenants`, `catalog_items`, `app_users`, `companies`); legacy table mapping remains per-slice and signed dispositions are in `table_reconciliation.owner.csv`.
2. **No startup readiness check for PostgreSQL.** `/health` still runs a single `self` check; dependency-aware readiness is `T0-05b`.
3. **No fail-closed deployment validation.** A production host without a connection string would start; `T0-11b` closes this.
4. **No production migration policy.** Applying migrations in staging/production needs `D-08` plus an approved operational procedure.
5. **Conventions from `MIGRATION_PLAN.md` §3.3** are approved and exercised by `AddTenantFoundation` (bigint identities, bounded strings, `timestamptz`, explicit tenant kinds). `T0-06b` is closed administratively; legacy mappings remain per-slice.
6. **`Xunit.SkippableFact` supports xunit 2.x.** When `T0-07` migrates to xunit v3, use the built-in `Assert.Skip` and drop the package.
7. **`/health` reports `ready` with a configured but unreachable database.** Verified on 2026-12-06 by starting the app with an unreachable connection string: `/alive` and `/health` both returned 200. Dependency-aware readiness is `T0-05b`; until then `/health` must not be used as a database readiness signal.
8. **`MaxRetryCount` lower bound is enforced only in the web composition root.** A negative value passed directly to `PersistenceConfiguration.UseBplaboralNpgsql` is not rejected by the provider builder; the application path validates it at startup.

---

## 9. Audit follow-ups (2026-12-06)

PR #7 was reviewed independently after it was merged. Findings inside `T0-06a` scope were fixed in a follow-up change; the rest are recorded as risks in §8.

| ID | Severity | Finding | Fix |
|---|---|---|---|
| A-1 | P2 | The hosted web test set no environment isolation: with `ConnectionStrings__Default` exported in the shell or CI runner, `Web_starts_and_answers_alive_without_a_connection_string` failed (and a green pipeline could turn red on an unrelated machine setting). | The test now clears the variable for its duration and restores it afterwards; verified green with the variable both absent and present. |
| A-2 | P2 | The design-time factory fell back to `127.0.0.1:5432/bplaboral_designtime`, so `dotnet ef database update` without configuration could create and migrate an unintended database on a trust-authenticated server. | The placeholder is now unconnectable (`127.0.0.1:1`); metadata commands still work offline and `database update` fails fast. Verified. |
| A-3 | P2 | The plain migration script is not idempotent (second run fails on the history primary key) and the deployment form was undocumented. | §4.2 documents `--idempotent` as required; `Idempotent_deployment_script_can_be_applied_twice` pins it against a real server. |
| A-4 | P3 | Connection-string validation accepted strings without `Host`/`Database` (e.g. `Username=u`), which parse and silently default to `localhost`. | `IsUsableConnectionString` now requires host and database; theory cases added. |
| A-5 | P3 | `Migrations_are_owned_by_the_infrastructure_assembly` was tautological (it compared an assembly to itself). | It now loads the configured assembly and asserts it contains the concrete baseline migration. |
| A-6 | P3 | The rollback test used a vacuous `Assert.All(tables, …)` that also passes with zero tables. | Asserts the exact table set (`__EFMigrationsHistory` remains, drained). |
| A-7 | P3 | No test covered reapply-after-rollback, nor the idempotent deployment script. | `Baseline_migration_can_be_reapplied_after_a_rollback` and the idempotent-script test added. |
| A-8 | Observation | CI runs the suite without PostgreSQL, so the migration tests skip there. Out of `T0-06a` scope (harness is `T0-07`). | Documented in §5; tracked in `TASK_BACKLOG.md` T0-07. No code change. |
| A-9 | Observation | `/health` answers `ready` with a configured but unreachable database. Out of `T0-06a` scope (readiness is `T0-05b`). | Documented in §8.7; tracked in `TASK_BACKLOG.md` T0-05b. No code change. |
| A-10 | Observation | CI workflows merged with PR #7 were not part of the declared T0-06a scope, and `frontend-browser.yml` runs a .NET web-startup smoke check rather than frontend or browser checks. | Recorded; tracked in `TASK_BACKLOG.md` T0-09. Workflow files left untouched (changing them would advance T0-09). |

---

## 10. Final validation of the audit corrections (2026-12-06, PR #8)

Validation of the A-1…A-7 corrections before requesting approval. Two further hardening changes were made; nothing else.

### 10.1 A-1 — test isolation

| Question | Finding |
|---|---|
| Does xUnit run these tests in parallel? | Yes. There is no `xunit.runner.json`, so the defaults apply: each test class is its own collection and collections run in parallel. |
| Does any other test use `ConnectionStrings__Default`? | No. `PersistenceRegistrationTests` is the only user; the PostgreSQL suite uses the separate `BPLABORAL_TEST_POSTGRES` variable in a different assembly (different test process). |
| Can the temporary mutation race? | Yes, in principle. `Environment.SetEnvironmentVariable` is process-global, so while the variable is cleared or restored, a host built by `HealthEndpointTests`/`WebSmokeTests`/`RouteInventoryTests` can observe either state. No current assertion depends on it, but it is unsynchronised shared state. **Real risk judged low but unnecessary.** |
| Does `finally` guarantee restoration? | Yes for normal and thrown paths. It cannot protect against a process crash, which is acceptable for a test process. |
| More robust alternative? | Yes: keep the host-level assertion but remove the race. |

**Change applied:** a `EnvironmentMutationCollection` with `DisableParallelization = true` in both test projects, and the two mutating classes (`PersistenceRegistrationTests`, `BplaboralDbContextModelTests`) assigned to it. xUnit runs non-parallel collections in its sequential pass, so no other collection can observe the temporary value. A `WebApplicationFactory.ConfigureAppConfiguration` override was tried first and **rejected**: the composition root reads the process environment, so the override did not change the outcome (verified twice).

**Stability:** `PersistenceRegistrationTests` executed 10× with the variable absent and 10× with it present — 20/20 green, 0 failures. `IntegrationTests` executed 5× against PostgreSQL 18 — 5/5 green (20/20 cases each).

### 10.2 A-2 — design-time safety

Evaluated alternatives to `127.0.0.1:1`:

| Alternative | Verdict |
|---|---|
| Require the environment variable for every `dotnet ef` command | Rejected: breaks the verified requirement that metadata commands work offline without configuration. |
| `Host=design-time.invalid` (RFC 6761) | Rejected as a *replacement*: a resolver with search domains or a wildcard could still return an address, and the default port 5432 could reach a real server. |
| Loopback + privileged port + short timeout + TLS required | **Adopted.** Cannot leave the machine, nothing legitimately listens on port 1, fails in ≤1 s, carries no credential, and rejects any listener that is not TLS-capable. |

**Change applied:** `SSL Mode=Require` added to the placeholder, and `Design_time_placeholder_cannot_reach_a_database` pins host, port, timeout, absence of a password, and `SslMode.Require` through the public factory API.

Verified command matrix (no configuration): `migrations list --no-connect` ✔, `migrations script` ✔, `migrations script --idempotent` ✔, `database update` fails against `127.0.0.1:1` ✔, and no database was created on the test server by the failed run ✔. With explicit configuration: `database update` applies, `__EFMigrationsHistory` holds one row, rollback to `0` works ✔.

### 10.3 A-3 — idempotency

- Plain script: documented as **not idempotent** (§4.2), with the observed duplicate-key failure.
- Idempotent script: applied twice successfully (§4.2 row and `Idempotent_deployment_script_can_be_applied_twice`).
- Recommended procedure identified: generate with `--idempotent`.
- **No approved deployment policy is claimed:** §4.2 states explicitly that environment, approvals and timing belong to `D-08`, which stays Open.

### 10.4 Traceability

A-8 → `T0-07` (CI PostgreSQL service), A-9 → `T0-05b` (dependency-aware readiness), A-10 → `T0-09` (CI workflows; `frontend-browser.yml` purpose/scope). Recorded in `TASK_BACKLOG.md`; those tasks were **not** advanced.
