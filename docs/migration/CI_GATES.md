# CI Gates and Retention (T0-09)

| Field | Value |
|---|---|
| Status | **Implemented and verified in hosted CI (2026-12-06)**; required-check names verified against branch protection |
| Date | 2026-12-06 |
| Scope | Pull-request quality, security, dependency, migration, test-result retention, and merge-blocking checks |
| Related | `MIGRATION_PLAN.md` §3.7; `TASK_BACKLOG.md` T0-07/T0-09; `.github/workflows/backend-quality.yml`; `.github/workflows/frontend-browser.yml` |
| Gates | No data/business decision is closed; D-01–D-08 remain as recorded in the plan |

> **No secret values or PII are reproduced here.** Commands name configuration keys and scanner rules only.

## 1. Required checks

`main` branch protection requires these exact status contexts:

| Required context | Workflow / job | What it proves |
|---|---|---|
| `Backend quality & tests` | `.github/workflows/backend-quality.yml` / `quality` | Builds, formatting, PostgreSQL-backed tests, scanners, dependency audit, migration drift, and no-skip assertion |
| `Frontend build & browser checks` | `.github/workflows/frontend-browser.yml` / `browser` | Release build, liveness, Playwright + axe, and web tests |

The job names are part of the branch protection contract. Do not rename them without updating repository protection first.

Verified on 2026-12-06 with:

```bash
gh api repos/acamposve/bp-laboral/branches/main/protection
```

The response listed both contexts in `required_status_checks.contexts` and had `strict: true`.

Hosted evidence: backend run `47702533286` (72/72, 0 skipped; scanners, vulnerability audit, drift, artifacts) and frontend run `47702533227` (axe 1/1; web 22 passed/1 skip). Both artifacts expire 2026-12-20.

## 2. Backend job sequence

1. Locked restore with `CI=true`.
2. Scanner and evidence-tool unit tests: `python3 scripts/test_scanners.py` and
   `python3 scripts/test_reconcile_evidence.py`.
3. Secret scan: `python3 scripts/scan_secrets.py`.
4. PII scan: `python3 scripts/scan_pii.py`.
5. Signed table dispositions: `python3 scripts/check_table_dispositions.py`.
6. Dependency vulnerability audit:
   `dotnet list BPlaboral.slnx package --vulnerable --include-transitive --format json`,
   followed by `python3 scripts/check_vulnerabilities.py`.
7. Migration drift: `dotnet tool restore`, then
   `dotnet ef migrations has-pending-model-changes --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure`.
8. `dotnet format --verify-no-changes`.
9. Debug and Release builds with `-warnaserror`.
10. Release tests with an ephemeral `postgres:18.6` service and
   `BPLABORAL_REQUIRE_POSTGRES=1`.
11. `python3 scripts/verify_trx_results.py TestResults`; any skipped test fails the job.
12. Artifact upload runs with `if: always()` so failures retain the evidence.

## 3. Frontend job sequence

1. Locked restore.
2. Release solution build.
3. Start the web app on loopback.
4. Verify `/alive`.
5. Install Playwright Chromium matching `Microsoft.Playwright` `1.65.2`.
6. Run the axe accessibility test with `BPLABORAL_A11Y_BASE_URL`.
7. Run web tests.
8. Upload TRX results with `if: always()`.

## 4. Retention

Both workflows upload results with `actions/upload-artifact@v4` and
`retention-days: 14`. The backend artifact includes `TestResults` and
`artifacts/` (scanner logs, vulnerability JSON, migration-drift log). The
frontend artifact includes `TestResults`.

Artifact retention is evidence retention, not a production audit policy. D-08
still owns production logging, telemetry, and retention decisions.

## 5. Local reproduction

```bash
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"

dotnet restore BPlaboral.slnx --locked-mode
python3 scripts/test_scanners.py
python3 scripts/scan_secrets.py
python3 scripts/scan_pii.py
dotnet list BPlaboral.slnx package --vulnerable --include-transitive --format json > /tmp/vulnerabilities.json
python3 scripts/check_vulnerabilities.py /tmp/vulnerabilities.json
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/Bplaboral.Infrastructure --startup-project src/Bplaboral.Infrastructure
dotnet format BPlaboral.slnx --verify-no-changes --no-restore
dotnet build BPlaboral.slnx -warnaserror
```

The PostgreSQL test procedure and the Playwright/axe procedure are documented in
`PERSISTENCE_BASELINE.md` and the accessibility project respectively.
