# GitHub workflows

## CI (`ci.yml`)

Runs on `pull_request` and `push` to `main`.

| Job name | Purpose |
|---|---|
| `Backend quality & tests` | Composer install, PHP 8.4 setup, PostgreSQL 16 migration, Pint, PHPStan level 8, Pest (Feature + Unit + Architecture) |
| `Frontend build & browser checks` | Composer/PHP setup for `artisan serve`, npm ci, Vite build, Playwright + axe checks |

The job `name` values are the required status-check contexts for `main` branch protection.

## Release validation (`release-validation.yml`)

Manual `workflow_dispatch` only. It runs the same quality gates plus the browser baseline, but it
does **not** deploy and does **not** require production secrets. A future deploy workflow should be
separate, use a protected `production` environment, and be explicitly gated so unconfigured secrets
cannot fail PR checks.

## Main branch protection

Apply classic branch protection after the first push:

```bash
scripts/apply-main-protection.sh
```

The script uses `scripts/main-branch-protection.json` and requires an authenticated `gh` CLI.
Required checks are exactly:

- `Backend quality & tests`
- `Frontend build & browser checks`

The payload requires pull requests, blocks force pushes and deletions, and leaves
`enforce_admins: false` so the repository owner (`acamposve`) is the only bypass actor.

## Live protection

`acamposve/bp-laboral` is **public**, and classic protection on `main` is live:

- required checks: `Backend quality & tests`, `Frontend build & browser checks`
- strict up-to-date branches
- PR required (0 approvals; conversation resolution required)
- force pushes and deletions blocked
- `enforce_admins: false` → owner/admin bypass

Classic protection has no per-user bypass list; `acamposve` is the sole collaborator/admin.
GitHub Free previously blocked protection/rulesets on the private repository, which is why the
repository was made public after the secret/history audit.
