# ADR 0001 — Pin the .NET LTS SDK and Runtime

| Field | Value |
|---|---|
| Status | **Accepted — SDK version pin superseded by [ADR 0002](./0002-sdk-11-0-100-pin.md)** |
| Date | 2026-12-05 |
| Decision gate | **G-NET — resolved** |
| Related work | `T0-01`, `T0-02`; `constitution.md:6`, `:20`, `:24`; `MIGRATION_PLAN.md` §3.2/§6.2 |
| Supersedes | None |
| Superseded by | [ADR 0002](./0002-sdk-11-0-100-pin.md) — SDK `10.0.115` → `11.0.100`, 2026-12-06 |
| Implementation authorised | **Yes — Slice 0 scaffolding; business behavior remains governed by the open gates** |

> **Amendment notice (2026-12-06).** The product owner replaced the pinned SDK: **`11.0.100`** supersedes `10.0.115`, recorded in [ADR 0002](./0002-sdk-11-0-100-pin.md) and constitution amendment **A-001**. Everything else in this ADR remains in force: target framework `net10.0`, runtime `10.0.15`, `rollForward: latestPatch`, `allowPrerelease: false`, central package management, committed lock files, the exact package versions, and the upgrade rules in decision 7. The text below is preserved unedited as the record of the original decision.

## Context

The migration target is ASP.NET Core MVC with Razor, an Aspire-orchestrated modular monolith, PostgreSQL, EF Core, and the Npgsql provider. The constitution requires the exact .NET LTS SDK/runtime to be pinned in `global.json` and project configuration before implementation begins (`constitution.md:6`, `:20`).

The owner has now directed the migration to use **.NET 10 LTS**. The environment provides:

- SDK **10.0.115** (`/usr/lib64/dotnet/sdk/10.0.115`);
- runtime **10.0.15** (`Microsoft.AspNetCore.App` and `Microsoft.NETCore.App`);
- target framework **`net10.0`**.

The repository now contains `global.json`, `BPlaboral.slnx`, nine projects, central package management, and lock files. `T0-01` is complete; `T0-02` is complete after a zero-warning build and passing tests.

## Decision

1. **Pin the SDK exactly.** `global.json` uses `sdk.version = "10.0.115"`. It is not a range and was not inferred from a placeholder.
2. **Use `sdk.rollForward = "latestPatch"`** within the pinned .NET 10 feature band, with `allowPrerelease: false`. Servicing patches within the band are allowed; feature-band/major jumps are not.
3. **Pin the runtime separately.** `global.json` selects the SDK, not the application runtime. The project targets `net10.0` and the environment provides runtime **10.0.15**; framework-dependent runtime roll-forward is `LatestPatch`. The exact runtime is recorded in the owner decision table.
4. **Use Central Package Management.** `Directory.Packages.props` sets `ManagePackageVersionsCentrally=true`; all direct package versions are exact. No floating versions, open ranges, or preview packages.
5. **Commit lock files.** `RestorePackagesWithLockFile=true`; `packages.lock.json` is committed for every project. CI restores in locked mode when the CI environment requests it.
6. **Pin the baseline package families.** Direct versions: EF Core and EF Core Design `10.0.15`; Npgsql EF provider `10.0.4` (which requires EF Core `[10.0.15, 11.0.0)`); test packages as recorded in `Directory.Packages.props`.
7. **Require a new ADR for upgrades.**
   - Any change to the pinned SDK feature band, target framework, runtime major/minor, or EF Core/Npgsql/Aspire major/minor requires a **new ADR**.
   - Any target-framework change also requires a **constitution amendment** (`constitution.md:6`, `:20`).
   - SDK patch updates within the approved feature band require an **ADR amendment** with owner approval and full CI.
   - Package patch updates within an approved major/minor may proceed through a normal reviewed change with lock-file update, vulnerability scan, and full CI; they are recorded in the change log.
8. **Fail closed.** A build without the pinned SDK, a locked-restore failure, a floating package version, or an unapproved roll-forward must fail CI rather than silently selecting another SDK.

### `global.json` (created)

```json
{
  "sdk": {
    "version": "10.0.115",
    "rollForward": "latestPatch",
    "allowPrerelease": false
  }
}
```

## Consequences

- **Positive:** reproducible local/CI builds on .NET 10 LTS; one recorded SDK/runtime baseline; central package versions; lock files; no accidental preview/major drift; upgrades require evidence and approval.
- **Negative:** patch adoption requires an ADR amendment; framework upgrades are deliberate and may require constitution amendment.
- **Completed:** `global.json`, solution/projects, central package management, lock files, zero-warning build, passing tests.
- **Still governed by open gates:** D-01 table dispositions/schema/ETL, D-02/D-03 score/grade, D-04/D-05 formulas, D-06/D-07 tenant/permission policy, and D-08 production hosting/retention/cutover. Scaffolding does not resolve these.
- **Not changed:** legacy source, SQL dump, table dispositions, tenant policy, permissions, and formulas remain untouched or unresolved.

## Alternatives considered

| Alternative | Why it is not accepted |
|---|---|
| Use the latest LTS without pinning | Reintroduces drift and violates the constitution’s exact-pin requirement. |
| Pin a preview/non-LTS release | The constitution requires LTS; previews are not approved for a migration baseline. |
| Use a floating `latestFeature`/`latestMinor` policy | Allows an unreviewed framework change; conflicts with the deliberate-upgrade rule. |
| Pin only in CI, not locally | Local and CI builds can diverge; reproducibility is lost. |
| Create solution/projects first and pin later | Would have violated G-NET and the constitution’s ordering; the pin is now recorded before further implementation. |

## Owner decision record

| Field | Value |
|---|---|
| Exact LTS SDK version | **10.0.115** |
| Exact runtime version | **10.0.15** (ASP.NET Core and .NET runtime) |
| Target framework | **`net10.0`** |
| Roll-forward policy | **`latestPatch`** |
| `allowPrerelease` | **`false`** |
| Central package management approved | **Yes** |
| Lock-file policy approved | **Yes** |
| Owner name | Product owner (decision recorded in this session) |
| Owner decision date | 2026-12-05 |
| ADR status | **Accepted** |

## Evidence

- `dotnet --info` — SDK 10.0.115; runtime 10.0.15; `global.json` detected.
- `global.json` — exact SDK pin, `latestPatch`, `allowPrerelease: false`.
- `BPlaboral.slnx` — solution with Domain, Application, Infrastructure, Web, AppHost, ServiceDefaults, UnitTests, IntegrationTests, and WebTests projects.
- `Directory.Packages.props` — central exact versions for EF Core, Npgsql, and test packages.
- `Directory.Build.props` — nullable, implicit usings, warnings-as-errors, deterministic builds, lock-file restore.
- `dotnet restore BPlaboral.slnx --locked-mode` — PASS.
- `dotnet build BPlaboral.slnx -warnaserror --no-restore` — PASS, 0 warnings, 0 errors.
- `dotnet build BPlaboral.slnx -c Release -warnaserror --no-restore` — PASS, 0 warnings, 0 errors.
- `dotnet test BPlaboral.slnx -warnaserror --no-restore` — PASS, 16 tests passed, 0 failed.
- `dotnet format BPlaboral.slnx --verify-no-changes --no-restore` — PASS.
- `constitution.md:6`, `:20`, `:24`, `:25-39`, `:42`, `:137`, `:192`.
- `docs/migration/MIGRATION_PLAN.md` §3.2, §6.2, §6.4.
- `docs/migration/TASK_BACKLOG.md` T0-01 and T0-02.

## Compliance and non-goals

- **No PII/secrets:** this ADR contains no credentials, connection strings, personal records, or real data.
- **No table disposition:** no table is dropped, merged, archived, or assigned a keep/owner-confirmation/dead disposition.
- **No business rules:** no score/grade/formula/tenant/permission policy is approved here.
- **No production action:** no production access, deployment, credential use, or cutover is authorised.
