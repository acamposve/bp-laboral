# Persistence Baseline — EF Core + PostgreSQL (T0-06a)

| Field | Value |
|---|---|
| Status | **Implemented and verified (2026-12-06)** — infrastructure only; no business schema |
| Task | `T0-06a` (child of `T0-06`); `T0-06b` remains **Blocked (D-01)** |
| Scope | EF Core 10.0.15 + Npgsql 10.0.4 baseline, typed options, DI wiring, migrations assembly, empty baseline migration, tests |
| Out of scope | business entities, legacy tables, relationships, repositories, ETL, imports, module logic, D-01/D-06/D-07 decisions |
| Governing documents | [`constitution.md`](../../constitution.md) §2/§4/§7/§9; [ADR 0002](../../docs/adr/0002-sdk-11-0-100-pin.md); [`ENVIRONMENT_MATRIX.md`](./ENVIRONMENT_MATRIX.md) §3; [`OBSERVABILITY_SPEC.md`](./OBSERVABILITY_SPEC.md) |

> **No secrets in this document.** Only configuration key names, commands, and placeholders. Connection strings are supplied externally and are never committed, logged, or echoed.

---

## 1. What the baseline provides

| Capability | Where |
|---|---|
| `DbContext` with no business entity sets | `src/Bplaboral.Infrastructure/Persistence/BplaboralDbContext.cs` |
| Typed options (`ConnectionString`, `EnableDetailedErrors`, `MaxRetryCount`) | `src/Bplaboral.Infrastructure/Persistence/DatabaseOptions.cs` |
| Provider + migrations-assembly configuration in one place | `src/Bplaboral.Infrastructure/Persistence/PersistenceConfiguration.cs` |
| Design-time factory for `dotnet ef` (no web host, no credentials) | `src/Bplaboral.Infrastructure/Persistence/BplaboralDbContextFactory.cs` |
| Composition-root registration (conditional) | `src/Bplaboral.Web/Configuration/PersistenceServiceCollectionExtensions.cs` |
| Empty baseline migration | `src/Bplaboral.Infrastructure/Migrations/` |
| Pinned EF tooling (`dotnet-ef` 10.0.15) | `.config/dotnet-tools.json` |
| Aspire injection of the documented key | `src/Bplaboral.AppHost/AppHost.cs` |

**Deliberately absent:** `DbSet`s, entity configurations, relationships, `IRepository<T>`, per-table repositories, CQRS/MediatR, business tables, ETL, and any legacy-derived mapping. Business schema arrives only with `T0-06b`, after each table has a signed disposition (`D-01`).

---

## 2. Architecture

```text
Bplaboral.Web            (composition root, HTTP edge)
  └─ AddBplaboralPersistence(configuration)   ← decides *whether* to register
        │
        └─ Bplaboral.Infrastructure          (persistence internals)
              ├─ DatabaseOptions              typed configuration, no hosting dependency
              ├─ PersistenceConfiguration     provider, retries, migrations assembly
              ├─ BplaboralDbContext           empty model by design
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

The existing opt-in switch is unchanged: the AppHost adds PostgreSQL only when `Aspire:UsePostgres=true`. When enabled, the connection string is injected under the documented key:

```csharp
web.WithEnvironment("ConnectionStrings__Default", database).WaitFor(database);
```

So Aspire, `dotnet run`, and tests all read the same key — no second connection-string name exists.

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

### 4.1 The empty baseline migration

`InitialInfrastructureBaseline` has empty `Up`/`Down` on purpose: it establishes the migration ledger without creating a single business table. The only object it produces is EF Core's own journal:

```sql
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);
```

This is what the Slice 0 exit criterion calls an "empty baseline schema". Applying and reverting it is verified against a real PostgreSQL server (§5). Automatic migration on startup is **not** enabled, and no production database update is authorised by this document (`D-08`).

### 4.2 Deployment script: use the idempotent form

Verified on 2026-12-06 against PostgreSQL 18:

| Script form | First run | Second run |
|---|---|---|
| `migrations script` (plain) | OK — creates the journal and inserts the history row | **FAILS**: `duplicate key value violates unique constraint "PK___EFMigrationsHistory"` |
| `migrations script --idempotent` | OK | OK — guarded by `DO $EF$ ... IF NOT EXISTS ... END $EF$` |

**Deployment must therefore use `--idempotent`** (or guarantee a single run). `Idempotent_deployment_script_can_be_applied_twice` pins this behaviour so a regression cannot pass silently.

---

## 5. Tests

| Suite | Location | Needs PostgreSQL |
|---|---|---|
| Model shape, provider, configuration validation | `tests/Bplaboral.IntegrationTests/Persistence/BplaboralDbContextModelTests.cs` | No |
| Composition root, fail-safe start, provider registration | `tests/Bplaboral.WebTests/PersistenceRegistrationTests.cs` | No |
| Apply / roll back / reapply / idempotent script / no business tables | `tests/Bplaboral.IntegrationTests/Persistence/PostgresMigrationTests.cs` | **Yes** |

> **CI gap (recorded, not fixed here).** `.github/workflows/backend-quality.yml` runs `dotnet test` without a PostgreSQL service and without `BPLABORAL_TEST_POSTGRES`, so the six PostgreSQL cases are **skipped** in CI. A green pipeline therefore does not prove migration application. Provisioning the database service belongs to `T0-07` (test harness); until then the PostgreSQL results come only from a run that exports the variable.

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

A container/CI service works the same way: point the variable at it. `T0-07` owns the permanent test harness (including Testcontainers) for all seven test types.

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

1. **No business schema.** Expected: `T0-06b` is gated by `D-01` (74 signed table dispositions).
2. **No startup readiness check for PostgreSQL.** `/health` still runs a single `self` check; dependency-aware readiness is `T0-05b`.
3. **No fail-closed deployment validation.** A production host without a connection string would start; `T0-11b` closes this.
4. **No production migration policy.** Applying migrations in staging/production needs `D-08` plus an approved operational procedure.
5. **Conventions from `MIGRATION_PLAN.md` §3.3** (naming, `numeric` precision, `timestamptz`, collation, identity strategy) are still *proposed, subject to owner approval*. They cannot be exercised without business schema, so `T0-06a` only fixes the ones already decided: provider, key name, migrations assembly, sensitive-data logging off.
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
| A-8 | Observation | CI runs the suite without PostgreSQL, so the migration tests skip there. Out of `T0-06a` scope (harness is `T0-07`). | Documented in §5; no code change. |
