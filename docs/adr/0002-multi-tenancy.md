# ADR 0002 — Multi-tenancy

**Status:** Accepted (RLS decision deferred until Phase 2) · 2026-12-02

## Context

Every business row in the legacy schema carries `id_empresa`, but tenancy is enforced by string concatenation in ad-hoc queries (`docs/phase0/sql-injection-audit.md` V2). A company with no `id_empresa` is sent to the onboarding wizard (`login/index.php:37-43`), so the tenant is also the account boundary.

Two behaviours must be preserved deliberately:

1. **Shared catalog.** Six modules add `OR id_empresa = 83` to make a global catalog visible to every tenant:
   `actividades`, `cargos`, `competencias`, `evaluacion_desempeno`, `glosario`, `productos-servicios`.
   Company 83 is not a customer; it is the platform's reference data.
2. **Department-scoped permissions.** `permisos.p_departamentos` is a comma-separated list used inside `IN (...)`; a user sees only departments in that list, on top of tenant scope.

There is also data that is *not* tenant-scoped: `paises`, `tipo_*` lookup tables, `menu*`, `periodos`.

## Decision

**Single PostgreSQL database, `id_empresa` discriminator, no schema-per-tenant.**

- `TenantContext` singleton resolves `auth()->user()->id_empresa`; middleware rejects requests where it is null (except onboarding).
- A `BelongsToEmpresa` global scope applies to every model with a tenant column **and** an explicit `where('id_empresa', …)` is required in raw queries. The scope is a safety net, not the primary mechanism.
- Shared catalog is modelled explicitly:
  - `empresas.is_catalog = true` (or a dedicated `catalog_companies` concept) for company 83,
  - a `visibleToTenant(tenant)` scope that unions catalog rows and tenant rows,
  - no `OR id_empresa = 83` literal anywhere.
- Department scoping becomes a relation (`departamento_permissions` or a JSON array validated as `integer[]`) — never SQL text.
- Lookups (`paises`, `tipo_*`) stay global and are excluded from the tenant scope by name.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Schema-per-tenant | 91 companies × 36 tables; migrations and connection pooling explode for no isolation requirement |
| Database-per-tenant | Same, plus backup/restore complexity |
| PostgreSQL Row-Level Security now | Promising, but RLS policy bugs are silent and the team has no RLS experience; adopt after Phase 5 if isolation incidents justify it (recorded as an investigation item) |
| Application-only filtering without a global scope | One forgotten `where` leaks another company's payroll; the legacy proves this failure mode |

## Consequences

- A cross-tenant leakage test is mandatory per model: seed tenants A and B, authenticate as A, assert zero rows from B.
- Company 83 must be seeded as catalog data in every environment; tests need it as a fixture.
- Reports/aggregations must state whether they include catalog rows.

## Enforcement

- CI test that iterates every model implementing `BelongsToEmpresa` and asserts the scope is active.
- Review rule: `id_empresa` may appear in `where()` only via `TenantContext`/scope, never as a string literal or concatenation.
