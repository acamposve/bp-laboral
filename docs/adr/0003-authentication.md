# ADR 0003 — Authentication migration and session policy

**Status:** Accepted · 2026-12-02

## Context

Passwords are reversible: `base64(openssl_encrypt(pwd, AES-256-CBC, sha256('SideComs*'), sha256('202020')[0:16]))` (`login/class.crud.php:25-33`). The key is a constant in source, committed three times. Login compares the encrypted value in SQL.

91 users exist (dump). Forcing a password reset would be a support burden and a churn risk; leaving the scheme in place keeps a critical weakness.

Sessions are 2 h (`ini_set` in `layouts/session.php`), never regenerated, and the trial check runs in `header.php` on every render.

## Decision

**Progressive rehash, no forced reset.**

1. Phase 2 ships `LegacyPasswordBridge`:
   - verify the submitted password against the stored AES ciphertext,
   - on success, immediately store `Hash::make($password)` and set `password_algo = 'bcrypt'`,
   - new logins never touch the legacy path.
2. Verification order: if `password_algo = 'bcrypt'` → `Hash::check`; else legacy verify then upgrade.
3. `LEGACY_PASSWORD_KEY` is an environment value, empty by default. When empty, legacy logins are rejected — this is the kill switch after the cutover window.
4. The legacy scheme is removed **only** after every active user has logged in once. Track via a scheduled report of `password_algo = 'legacy'` remaining; target: 90 days, then notify + reset those accounts.
5. Sessions: Laravel session guard, `SESSION_LIFETIME=120`, regenerate on login, `SameSite=Lax`, `HttpOnly`, `Secure` in production.
6. Password reset: implement natively (`password_reset_tokens` exists in the skeleton). Do not resurrect the abandoned `token` table.
7. Login throttling: 5 attempts per minute per email+IP, then backoff.
8. Trial expiry becomes `EnsureTrialActive` middleware, evaluated once per request, exempting `/logout`, `/up` and static assets.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Force everyone to reset at cutover | 91 accounts, a single operator, high support cost; the bridge achieves the same end state with zero tickets |
| Keep AES indefinitely | The key is in source; one leak decrypts every password |
| Re-encrypt the whole table at cutover | Requires the plaintext, which we do not have |
| Drop trial gating | Product decision (Q5) — behaviour must be preserved until decided |

## Consequences

- Two password formats coexist for up to 90 days; every auth path must handle both.
- `hash_equals`-style verification is required; the legacy decrypt must run constant-time enough for login (acceptable given bcrypt will replace it).
- The bridge is the only place that may read `LEGACY_PASSWORD_KEY`; a test asserts it is not referenced elsewhere.

## Enforcement

- Feature tests: legacy hash → login → row upgraded to bcrypt → second login uses bcrypt.
- Test that an empty `LEGACY_PASSWORD_KEY` refuses legacy logins.
- Phase 7 checklist includes "no `password_algo = 'legacy'` rows remain".
