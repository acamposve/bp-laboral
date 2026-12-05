#!/usr/bin/env bash
# Phase 0 / M0-02 — Capture the production source tree and database dump.
#
# BLOCKED: requires hosting/SSH/cPanel credentials that are not available in this
# session. This script is the executable runbook; run it from the operator's machine.
#
# Required environment:
#   BP_SSH_HOST      e.g. ssh.infinityfree.example  (or the cPanel server hostname)
#   BP_SSH_USER      SSH user
#   BP_REMOTE_APP    absolute path of the document root, e.g. /home/u790948797/htdocs
#   BP_DB_NAME, BP_DB_USER, BP_DB_PASS, BP_DB_HOST (optional, default localhost)
#
# Usage:
#   tools/phase0/fetch-production.sh --dry-run
#   tools/phase0/fetch-production.sh
#
# Writes to artifacts/phase0/production/<UTC timestamp>/ and NEVER overwrites an
# existing capture. Output is git-ignored.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
DEST="$ROOT/artifacts/phase0/production/$STAMP"
DRY_RUN=0

for arg in "$@"; do
  case "$arg" in
    --dry-run) DRY_RUN=1 ;;
    *) echo "unknown argument: $arg" >&2; exit 2 ;;
  esac
done

need() { [[ -n "${!1:-}" ]] || { echo "missing required env: $1" >&2; exit 3; }; }
need BP_SSH_HOST
need BP_SSH_USER
need BP_REMOTE_APP
need BP_DB_NAME
need BP_DB_USER
need BP_DB_PASS
BP_DB_HOST="${BP_DB_HOST:-localhost}"

echo "→ target : $BP_SSH_USER@$BP_SSH_HOST:$BP_REMOTE_APP"
echo "→ output : $DEST"

if [[ $DRY_RUN -eq 1 ]]; then
  cat <<'PLAN'
DRY RUN — would execute:
  1. rsync -az --delete-after (mirror) source tree, excluding uploads/ and .git/
  2. rsync -az uploads/ separately, with a file inventory
  3. mysqldump --single-transaction --routines --triggers --default-character-set=utf8mb4
  4. sha256 manifest of everything captured
  5. row-count + table-list report from the dump
PLAN
  exit 0
fi

[[ -e "$DEST" ]] && { echo "refusing to overwrite $DEST" >&2; exit 4; }
mkdir -p "$DEST"/{source,uploads,db}

echo "→ 1/5 mirroring source tree"
rsync -az --delete-after \
  --exclude 'uploads/' --exclude '.git/' \
  "$BP_SSH_USER@$BP_SSH_HOST:$BP_REMOTE_APP/" "$DEST/source/"

echo "→ 2/5 mirroring uploads/"
rsync -az "$BP_SSH_USER@$BP_SSH_HOST:$BP_REMOTE_APP/uploads/" "$DEST/uploads/"
find "$DEST/uploads" -type f -printf '%s\t%p\n' | sort -k2 > "$DEST/uploads-inventory.tsv"

echo "→ 3/5 dumping database"
ssh "$BP_SSH_USER@$BP_SSH_HOST" \
  "MYSQL_PWD='$BP_DB_PASS' mysqldump --single-transaction --routines --triggers \
     --default-character-set=utf8mb4 -h '$BP_DB_HOST' -u '$BP_DB_USER' '$BP_DB_NAME'" \
  > "$DEST/db/production.sql"

echo "→ 4/5 manifest"
( cd "$DEST" && find . -type f ! -name 'source.sha256' -print0 \
    | sort -z | xargs -0 sha256sum > source.sha256 )
echo "  $(wc -l < "$DEST/source.sha256") files hashed"

echo "→ 5/5 dump report"
{
  echo "# Tables in production dump ($STAMP)"
  grep -oE 'CREATE TABLE `[^`]+`' "$DEST/db/production.sql" | sed 's/CREATE TABLE `//;s/`//' | sort
} > "$DEST/db/tables.txt"
echo "  $(wc -l < "$DEST/db/tables.txt") tables"

echo
echo "DONE. Next:"
echo "  1. diff source/ against Legacy/app  (see docs/phase0/README.md → M0-01)"
echo "  2. run the table classification from docs/db/table-map.md against db/tables.txt"
echo "  3. store db/production.sql outside the repo if it contains personal data"
