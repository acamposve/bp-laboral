# SQL injection and query-shape audit

Phase 0 / B0-15 · 2026-12-02 · source: `Legacy/app` (131 PHP files, 179 SQL statements)
Full machine-readable list: [`artifacts/phase0/sql-interpolation-audit.json`](../../artifacts/phase0/sql-interpolation-audit.json)

## Summary — this corrects an assumption in the plan

The plan's D10 said "many pages concatenate `$_GET`/`$_POST` into SQL" and Phase 4/5 estimates assumed a broad injection surface. The audit is more precise:

| Category | Count | Risk |
|---|---:|---|
| SQL strings that concatenate a **variable**, where the variable is **not** a superglobal | 93 | low–medium (brittle, mostly internal constants) |
| Direct `$_GET`/`$_POST`/`$_REQUEST` inside a SQL string | **0** | none |
| Variables derived from a superglobal used as a SQL **identifier** | 1 (`$columna`) | **high** |
| Tenant scoping by string concatenation of a session value | 9 | medium (design, not direct injection) |
| `save.php` endpoints with CSRF protection | 0 of 27 | medium |

So the code is *mostly* using PDO bindings for values — better than expected — but it composes **identifiers** (table and column names) from strings, and one of those strings is user input.

## V1 — Column-name injection in the performance review (`evaluacion_desempeno`)

`save.php:123` accepts an arbitrary column name:

```php
$columna = $_POST['columna'];
...
$crud->edit_revison($id, $columna, $fecha, $comentario);
```

and `class.crud.php:493` pastes it into the statement **before** preparing:

```php
$stmt = $this->conn->prepare("UPDATE tarea SET " . $columna . "_fecha = :fecha, " .
    $columna . "_comentario = :comentario WHERE id = :id");
```

There is **no whitelist** (`grep` for `in_array|switch|allowed` in that file → 0 hits). Two consequences:

1. **SQL injection** through the identifier position on an authenticated endpoint. The account only needs `p_setup`-level access.
2. Even without malicious input, a typo in `columna` produces a 500 with the raw SQL error echoed to the browser (information disclosure).

**Exploit conditions:** authenticated session + POST to `/evaluacion_desempeno/save.php` with `editRevision=1`. No CSRF token is required, so a malicious page can also trigger it on behalf of a logged-in user.

**Remediation:** whitelist the allowed values (`revision`, `autoevaluacion`, `supervisor`, …) when porting `tarea` updates in Phase 5, and delete the legacy path in Phase 7.

## V2 — Tenant scope composed by string concatenation

Nine queries build the tenant filter from the session row, e.g.:

```php
// leyesdocumentos/class.crud.php:28
"SELECT * FROM `documento` WHERE id_empresa = " . $user['id_empresa'] . " ORDER BY ..."
```

The value comes from the database, not the request, so this is not directly injectable. It is recorded because it is exactly the pattern the tenancy ADR (B0-40) must forbid in the new code: every query should be scoped by an Eloquent global scope or an explicit `where('id_empresa', $tenantId)`, never by string composition.

### The `id_empresa = 83` special case

Six files hardcode a shared tenant:

```
actividades/class.crud.php
cargos/class.crud.php
competencias/class.crud.php
evaluacion_desempeno/class.crud.php
glosario/class.crud.php
productos-servicios/class.crud.php

… WHERE id_empresa = 83 OR id_empresa = <current tenant>
```

Company `83` is a **globally shared catalog** (competencies, economic activities, glossary entries, product catalog) layered on top of the tenant's own rows. This is a domain rule, not a bug — but it is invisible in the schema and will be silently lost unless modelled explicitly. Treated as an open decision in the tenancy ADR (`docs/adr/0002-multi-tenancy.md`).

## V3 — Dynamic table names from internal constants (not exploitable today)

`cargos`, `matriz-nomina` and `matriz-desempeno` duplicate the same pattern:

```php
if ($categoria == 1) { $tabla = "valoracioncargosadmon"; $tabla2 = "descripcion_cargos_admin"; }
else                 { $tabla = "valoracioncargostaller";  $tabla2 = "descripcion_cargos_taller"; }
...
$stmt2 = $this->conn->prepare("INSERT INTO " . $tabla . " ...");
```

Safe as written, but it is the reason those classes are 1,400–3,000 lines long: each "environment" duplicates the whole flow. The port replaces the six pairs of tables with explicit relations (Phase 4), and the duplication disappears.

## CSRF

All 27 `save.php` files gate on the session but accept any POST origin. There is no token, no `SameSite` attribute, no origin check. Combined with V1, this raises the practical severity.

| Remediation | Where |
|---|---|
| Session cookie `SameSite=Lax`, CSRF tokens on all writes | Laravel default, Phase 2 |
| Delete `$_POST['columna']` entirely; use fixed named columns | Phase 5 (tarea updates) |
| Enforce tenant scoping in one place (global scope + test) | Phase 2, ADR 0002 |
| Ban string-composed SQL in review; PHPStan + a lint rule for `" . $` inside `DB::`/`prepare()` | Phase 1 CI |
| Stop echoing `PDOException::getMessage()` to users | Phase 1 (config) |

## What this changes in the plan

- Phase 4/5 estimates are **not** inflated by widespread SQLi cleanup; the port is safe by construction (bindings + whitelisted columns).
- One concrete fix (V1) should be tracked as its own item in Phase 5, not folded into a generic "add tests" task.
- `id_empresa = 83` must be modelled as a first-class concept (shared catalog), or it will be lost in the rewrite.
