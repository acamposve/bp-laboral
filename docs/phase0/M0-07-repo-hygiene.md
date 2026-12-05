# M0-07 — Repo hygiene and secret management

**Date:** 2026-12-02 · **Status:** Partial — local hygiene done, credential rotation blocked on hosting access

## What is exposed today

| # | Finding | Where | Severity |
|---|---|---|---|
| H1 | Production DB credentials in source: host, database, user and password are hardcoded | `Legacy/app/layouts/dbconexion_pdo.php:4-7` | Critical |
| H2 | Same credentials exist in three places: on-disk `Legacy/app`, `Legacy/app (2).zip`, `banckupFuente 01-05-24.rar` | workspace | Critical |
| H3 | `.git` (6.4 MB, full history) sits inside the application root | `Legacy/app/.git` | Medium (host currently blocks dot-paths) |
| H4 | Application error messages are echoed to the browser (`echo $e->getMessage()`, `error_reporting()` with warnings enabled) | `layouts/session.php`, every `class.crud.php` | Medium (information disclosure) |
| H5 | No root git repository, so `.gitignore` did not exist and 100 MB of archives are untracked by any policy | workspace root | Low |
| H6 | Legacy `.git` is damaged: index checksum invalid (`unknown index entry format 0x2c000000`), 26 corrupt loose objects, `git fsck` aborts | `Legacy/app/.git` | Low |

The password itself is intentionally **not** reproduced in any document. It is readable in the file and in the two archives; treat all three as compromised.

## What was done in this session

- Added [`.gitignore`](../../.gitignore) covering `.env*`, `artifacts/`, `fixtures/`, archives (`Legacy/*.zip`, `*.rar`, `*.sql`), Laravel build output and `vendor/`.
- Confirmed production currently blocks `/.git/config`, `/.env` and appending archives (`/app%20(2).zip` → 404) — see [M0-01 report](M0-01-drift-report.md).
- **Did not delete** `Legacy/app/.git` or the archives: they are the only history and the only backups that exist, and deleting evidence before the production capture (M0-02) is complete would be unrecoverable.
- Added `LEGACY_PASSWORD_KEY=` placeholder to `platform/.env.example` so the future AES→bcrypt bridge is configured through the environment, never a constant in code.

## Blocked — requires hosting credentials

These cannot be executed from this workspace; they need the InfinityFree/cPanel or SSH session:

1. **Rotate the database user.** Create a new MySQL user with the same grants, update the app config, then drop the old user. Order matters: update config first, verify login, then revoke.
2. **Take the credentials out of code.** Until Phase 1 replaces this file, at minimum move it to a non-served path (`/home/u790948797/include/db.php`) and `require` it by absolute path. The Laravel port removes the problem entirely (`.env` + secret store).
3. **Remove `.git` from the web root** (or confirm the host blocks it — today it does, but that is a host accident, not a control).
4. **Disable `display_errors`** in production `php.ini` and ensure exceptions are logged, not printed. This also stops `log_operaciones`' broken INSERT from leaking SQLSTATE text to users.
5. **Rotate the AES `SECRET_KEY`/`SECRET_IV`.** Because passwords are reversible (not hashed), assume the whole user table is decryptable if the code ever leaks. The only real fix is the Phase 2 `LegacyPasswordBridge` + forced rehash-on-login; until then, key rotation requires a controlled password reset campaign.

## Hardening snippet for the legacy host (apply before the new stack exists)

Put this in `Legacy/app/.htaccess` **above** the existing rewrite rules, then verify login and a PDF download still work:

```apache
# Block dotfiles ( .git, .env, .htaccess backups ) except ACME challenges
RewriteRule "(^|/)\.(?!well-known/)" - [F]

# Block archives and dumps that must never be served
<FilesMatch "\.(zip|rar|sql|bak|old|log|md|lock)$">
    Require all denied
</FilesMatch>
```

Note: `.htaccess` protection is not a substitute for moving files out of the document root.

## Checklist for the operator

- [ ] Fresh credentials generated and stored in a password manager
- [ ] `dbconexion_pdo.php` updated (temporarily) → new credentials verified by logging in
- [ ] Old DB user dropped
- [ ] `.htaccess` hardening applied, login + one PDF verified
- [ ] `display_errors=Off` in production
- [ ] `.git` removed from the served tree (keep a copy outside)
- [ ] Confirm `/.git/config` and `/.env` return 403/404 **and** that no archive is downloadable
- [ ] Record the rotation date in this document
