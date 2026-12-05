# Missing tables: `token` and `log_operaciones`

Phase 0 / M0-03 · investigated 2026-12-02 · source: `Legacy/app`, dump `u790948797_sidecoms (2).sql` (generated 2024-04-26)

## Verdict

**Neither table is required by working code.** Both are artefacts of removed or broken features, so the "schema drift" risk recorded as D1/R1 in the plan is downgraded: there is no evidence that production needs tables the 2024 dump lacks.

| Table | Referenced from | Call sites | Status |
|---|---|---|---|
| `token` | `login/class.crud.php` (and a stray duplicate `login/assets/css/class.crud.php`) | **0** | Dead code path |
| `log_operaciones` | `login/class.crud.php` | 3 (logout, password change, and a commented-out login log) — **all fail** | Broken statement |

## `token`

Only three methods touch it, all in `login/class.crud.php`:

```php
public function gettoken($token)        // L196: SELECT * FROM token WHERE token=:token
public function token($length = 20)     // L216: generates random string, calls insert_token()
public function insert_token($token)    // L228: INSERT INTO token(token, status) VALUES ('…', 0)
```

`gettoken()`, `token()` and `insert_token()` have **no callers** anywhere in the tree (grep for `->token(`, `->gettoken(`, `->insert_token(` outside their own definitions returns nothing). The "forgot password" link in `login/index.php` is `href="#"` — the flow that would have used these tokens was never implemented.

Inferred DDL, **only if** a future password-reset feature wants to reuse it (not recommended — build it natively in Laravel):

```sql
CREATE TABLE token (
    id      bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    token   varchar(64)  NOT NULL,
    status  smallint     NOT NULL DEFAULT 0,
    created_at timestamptz DEFAULT now(),
    updated_at timestamptz DEFAULT now()
);
CREATE UNIQUE INDEX token_token_uq ON token (token);
```

Note: `insert_token()` interpolates the token directly into SQL (`VALUES ('" . $token . "', 0)`). Do not port this function as-is.

## `log_operaciones`

`log_operaciones()` is called on logout, on password change, and (commented out) on login. Every call throws, because the statement lists **4 columns but supplies 6 values**:

```php
$stmt2 = $this->conn->prepare("INSERT INTO  log_operaciones(operador, operacion, usuario_afectado, ip)
    VALUES ('" . $operador . "', '" . $operacion . "', '" . $id_usuario . "', '" . $ip . "',
            '" . $created_at . "', '" . $updated_at . "')");
```

→ `SQLSTATE[21S01]: Column count doesn't match value count` (MySQL error 1136). The exception is caught and `echo`ed, which is why it went unnoticed: the write silently fails and, in a debug-enabled response, leaks the error text to the browser.

Consequences for the migration:

1. **Do not port this method.** M6-06 replaces both this and the unused `auditoria` table with one audit log.
2. **There is no usable login/logout history** in the current database to migrate — expect the new audit table to start empty.
3. The existing `auditoria` table is never written by any code path either (grep `INSERT INTO auditoria` → 0 hits), so it is dead as well.

If a fresh production dump later shows `log_operaciones` with real rows, treat it as evidence of a *different* code version running in production and escalate — that would be the drift signal the plan worried about.

## What this changes in the plan

- **D1** ("schema drift — must reconcile against live DB first") narrows to: the 2024 dump may still differ from production in *data* and in *schema of kept tables*, but not because of these two tables.
- **M0-02 remains required** for data freshness and for verifying the 41 kept tables, not for table recovery.
- The Phase 1 table classification can proceed with **41 keep / 33 dead / 0 required-missing**.
