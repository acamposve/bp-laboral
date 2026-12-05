# ADR 0001 — Application architecture and boundaries

**Status:** Accepted · 2026-12-02 · Deciders: engineering (solo) · Supersedes: none

## Context

The legacy app is 30 folders of procedural PHP with a `crud` class per module, 179 SQL statements mixed into page markup, and no boundaries at all: a page file both computes and renders. The rewrite must not repeat that, but it also must not swing to the other extreme (one repository per table, DTOs everywhere) — the team is one developer and the domain is well understood.

Concrete pain to solve:
- `cargos`, `matriz-nomina` and `matriz-desempeno` each re-implement the same valuation flow against two table pairs (adm/taller) — see `docs/phase0/sql-injection-audit.md` V3.
- Matrix arithmetic (bands, percentiles, indicators) is embedded in 650–3,000-line page scripts and cannot be tested.
- Permission checks are an `if` in `layouts/session.php` that reads `$seccion` from an untyped global.

## Decision

Use four pragmatic layers, matching the layout already sketched in `docs/migration-backlog.md`:

```
app/
├── Domain/           pure PHP, no Laravel, no Eloquent, no HTTP
│   ├── Valuation/    administrative + workshop scoring
│   ├── SalaryBands/  band computation
│   ├── Percentiles/  percentile buckets
│   ├── Benefits/     benefit cost/presupuesto comparison
│   └── Performance/  evaluation aggregation
├── Application/      use cases, orchestration, transactions
├── Infrastructure/   Eloquent models, persistence, imports/exports
└── Http/             controllers, form requests, middleware, policies
```

**Dependency rule:** `Domain` depends on nothing; `Application` may depend on `Domain`; `Infrastructure` and `Http` may depend on both. No `Domain` class may reference `Illuminate\*`, `Eloquent`, `Http`, or framework helpers.

**No repository abstraction by default.** Eloquent models live in `Infrastructure/Persistence` and are used directly by `Application` and `Http`. Introduce an interface only when a real second implementation exists (e.g. an import source), not per table.

**No domain services that are just query wrappers.** A service exists when it owns a calculation or an invariant — `SalaryBandService`, `PercentileService`, `ValuationService` — not to hide `Model::find()`.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Hexagonal / ports-and-adapters everywhere | 74 tables, one developer: the indirection cost exceeds the benefit and slows the port |
| Repository per aggregate | Eloquent already isolates; wrappers would duplicate 36 models for no second implementation |
| Keep logic in controllers | Repeats the legacy failure — matrix math must be unit-testable without HTTP |
| Full modular monolith with separate service providers per module | Adds wiring for a single deployable; revisit only if a second team appears |

## Consequences

- Domain services are testable without a database → golden-master tests (Phase 5) can compare numbers directly with legacy outputs.
- A feature must be expressible as: policy → request → use case → domain service → model. If it needs a fifth concept, the ADR is revisited.
- The `cargos` adm/taller duplication collapses into one strategy with a `Category` enum; table selection becomes model configuration, not string concatenation.

## Enforcement

- PHPStan level 8 with `paths: app/` (already configured in `platform/phpstan.neon`).
- A boundary test (planned B0-46) asserts no file under `app/Domain` contains `Illuminate`, `Eloquent`, `request()`, or `DB::`.
- Code review rule: any `" . $` inside a query builder call is rejected (see audit V3).
