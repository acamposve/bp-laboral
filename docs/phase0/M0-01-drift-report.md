# M0-01 — Source drift report: local copy vs production

**Date:** 2026-12-02 · **Status:** Complete for code/assets; page-level parity pending M0-02
**Evidence:** [`artifacts/phase0/m0-01-probe.json`](../../artifacts/phase0/m0-01-probe.json), [`artifacts/phase0/m0-01-snapshot-diff.json`](../../artifacts/phase0/m0-01-snapshot-diff.json)

## Method

1. Probed the live app at `https://bplaboral.free.nf` with a real headless Chromium (Playwright) — the host sits behind an InfinityFree JS challenge (`aes.js` + `__test` cookie), so plain `curl` receives an empty reply and would falsely report the app as down.
2. Hashed every file of the workspace copy and of all local archives, and diffed them.
3. Compared hashes of live-served static assets against the local files.

## Result 1 — all three local code artefacts are the same tree

| Artefact | Files | Verdict |
|---|---|---|
| `Legacy/app/` (working copy) | 332 (excl. `.git`) | baseline |
| `banckupFuente 01-05-24.rar` → extracted to `artifacts/snapshots/backup-2024-05-01/` | 332 | **byte-identical** to `Legacy/app` (0 differences) |
| `Legacy/app (2).zip` | 1,769 entries under `app/` | **CRC-identical** to the banckup archive on every entry |

So there is exactly **one code version** on hand. The `.rar` is not a second source despite its different name/date — `7z` identifies it as a ZIP (`Type = zip`, with 249 KB of data prefixed before the zip stream, which is why it would not open as RAR).

### Git metadata (informational)

```
HEAD d5076dc 2023-08-15 18:12:13 -0400  Merge branch 'main' of github.com/ceronale/sidecomsf
```

`git status` in `Legacy/app` fails with `fatal: unknown index entry format 0x2c000000` — the index inside the archived `.git` is corrupt. History (`git log`) is readable, but **do not rely on git to detect working-tree changes for this repo**; use the hash manifests produced here instead.

### 2026-12-05 re-check — safe, read-only

`Legacy/app` was not modified. `.git` was copied to a temporary directory and every command ran
against the copy with `GIT_OPTIONAL_LOCKS=0`, so the source index was never refreshed or rewritten.

- `.git/index` is 27,275 bytes with a valid-looking `DIRC` version-2 header and 251 entries, but
  its stored SHA-1 (`a51b8206…`) does not match the computed SHA-1 (`140d432a…`). `git ls-files`
  fails with `unknown index entry format 0x2c000000`; `git fsck` ends with
  `bad index file sha1 signature` / `fatal: index file corrupt`.
- The object store is also partially damaged: `git fsck --full` reports **26 corrupt loose
  objects** (inflate/checksum errors) and exits 128. `HEAD` (`d5076dc`), `git log`, and
  `git ls-tree -r HEAD` (251 entries) are readable; blobs among the 26 corrupt objects cannot be
  trusted.
- There is no `MERGE_HEAD`; a stale `.MERGE_MSG.swp` remains from an interrupted commit. The index
  is dated 2023-11-09, the HEAD commit 2023-08-15, the working files mostly November 2023, and
  `uploads/` April 2024.

**Classification: `Legacy/app` is a reference archive with an embedded, damaged repository — not
an active repository for this workspace.** The workspace root is not a git repository; the
`.gitignore` treats the archives as source evidence; the working tree is byte-identical to
`banckupFuente 01-05-24.rar` and `Legacy/app (2).zip` (Result 1 above); and the documents use hash
manifests rather than `git status`. The embedded remote is `https://github.com/ceronale/sidecomsf.git`;
if full history is needed, clone that remote separately and compare by hashes.

Do **not** run `git reset`, `git checkout`, `git gc`, `git prune`, `git update-index`, or any other
write inside `Legacy/app/.git`. That would destroy the only local copy of the history and its
damage evidence. The safe path is to leave it untouched, keep the hash manifests, and recover
history from the upstream remote or the archives if a later task needs it.

## Result 2 — live assets match the local copy

| Path | HTTP | Bytes | SHA-256 (live) | vs local |
|---|---:|---:|---|---|
| `/assets/css/style.css` | 200 | 220,889 | `0791dcf24a5b…` | **match** |
| `/assets/css/adminlte.min.css` | 200 | 1,659,766 | `06890ed54e48…` | **match** |
| `/assets/js/adminlte.min.js` | 200 | 46,369 | `bb6ca87a6d87…` | **match** |

The login page served in production (`/login/`, 68,449 bytes) also matches `Legacy/app/login/index.php`'s markup field-for-field (same form action, same `name="email"`/`name="password"`, same SweetAlert/Bootstrap script order, same `../registration` link). `/registration/` is live too (200, 9,974 bytes excluding shared assets).

## Result 3 — exposure probes on production

| Path | Result | Reading |
|---|---|---|
| `/.git/config` | connection reset | blocked at host level (InfinityFree blocks dot-directories). **Not proof of safety** — verify on any new host |
| `/.env` | connection reset | blocked at host level |
| `/layouts/dbconexion_pdo.php` | 200, 0 bytes | PHP executes the class definition and emits nothing — no source leak, **but the file still holds production credentials** |
| `/app%20(2).zip` | 404 | archive not web-served |
| `/` and `/login/` | 200 | app healthy behind the JS challenge |

## Conclusion

**No evidence of code drift.** The local copy is consistent with what production serves, and the plan's assumption that "the 2024-05-01 backup might be a newer snapshot" is false — it is the same bytes.

What is **still unverified** and requires production access (M0-02):

- Page-level parity for authenticated modules (needs credentials → M0-05 golden masters).
- Whether the production file tree contains files that never made it into the archives (e.g. `uploads/` additions after 2024-05-01).
- Whether the production database matches the 2024-04-26 dump — this remains the real drift risk, and it is **database-side, not code-side** (see [`docs/db/missing-tables.md`](../db/missing-tables.md)).

## Effect on the plan

| Item | Change |
|---|---|
| D1 (schema drift) | Narrowed to data/schema of the 41 kept tables; `token`/`log_operaciones` are dead code paths |
| R1 (production schema drifted) | Likelihood lowered from High to Medium; still gated by M0-02 |
| M0-02 | Still required, but its purpose is data freshness + `uploads/` inventory, not source recovery |

## Recommended actions

1. Keep the hash manifests (`m0-01-snapshot-diff.json`) as the reference if a later production tarball shows differences.
2. Stop treating `banckupFuente 01-05-24.rar` and `Legacy/app (2).zip` as independent backups — they are duplicates; one of the two 40 MB files can be archived off-repo.
3. Re-run this probe after any production deploy, with the same script, to detect asset-level drift cheaply.
