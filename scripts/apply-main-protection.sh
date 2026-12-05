#!/usr/bin/env bash
# Apply classic branch protection to main for acamposve/bp-laboral.
#
# Requires an authenticated GitHub CLI:
#   gh auth login
#   scripts/apply-main-protection.sh
#
# The required checks are the exact `jobs.<id>.name` values in
# .github/workflows/ci.yml. `enforce_admins: false` leaves the repository owner
# (acamposve) as the only bypass actor; force pushes and deletions are blocked.
set -euo pipefail

REPO="${1:-acamposve/bp-laboral}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if ! command -v gh >/dev/null 2>&1; then
    echo "gh CLI is required but was not found." >&2
    exit 2
fi

if ! gh auth status >/dev/null 2>&1; then
    echo "gh is not authenticated. Run 'gh auth login' first." >&2
    exit 2
fi

echo "Applying main protection to ${REPO}..."
gh api \
    --method PUT \
    -H "Accept: application/vnd.github+json" \
    "repos/${REPO}/branches/main/protection" \
    --input "${ROOT}/scripts/main-branch-protection.json"

echo
echo "Verified protection:"
gh api -H "Accept: application/vnd.github+json" \
    "repos/${REPO}/branches/main/protection" \
    --jq '{required_status_checks: .required_status_checks.contexts, strict: .required_status_checks.strict, enforce_admins: .enforce_admins.enabled, pull_request: .required_pull_request_reviews, force_pushes: .allow_force_pushes.enabled, deletions: .allow_deletions.enabled}'
