# UI component inventory

Phase 0 / B0-23 · 2026-12-02 · draft, depends on the visual direction (B0-22) being approved
Stack: Blade + Livewire, **Tailwind v4** tokens, Vite. No CDN dependencies (the legacy app loads ~30).
Every component below exists because a legacy screen needs it; nothing is speculative.

## Tokens (define once, in `resources/css/app.css`)

| Token group | Values | Reason |
|---|---|---|
| Brand | BPlaboral navy + accent blue (from the current logo), neutral scale | continuity without copying the legacy layout |
| Semantic | success / warning / danger / info | matryoshka of SweetAlert2 usages today |
| Spacing / radius | 4 px scale, 6/10 px radius | forms are dense; large radii waste vertical space |
| Typography | 2 families max, 3 sizes for body contexts | dense tables + long forms |
| Breakpoints | sm 640 / md 768 / lg 1024 / xl 1280 | tablet support is a P2 requirement |
| Focus ring | 2 px offset ring, always visible | accessibility baseline (B0-36 axe checks) |

## Layout and navigation

| Component | Variants / states | Replaces |
|---|---|---|
| `AppShell` | sidebar + topbar; collapsed (tablet) | AdminLTE layout, `layouts/header.php` |
| `SideNav` | grouped (Setup / Cargos / Matrices / Admin), permission-aware, active state | `layouts/menu.php` (648 lines of inline conditions) |
| `TrackSwitch` | Administrative / Workshop, persistent indicator | the hidden `?ca=1/2` parameter |
| `PageHeader` | title, breadcrumb, primary action, info tooltip | ad-hoc card headers |
| `InfoPopover` | rich text help | the `info_tabla()` JS helper used on every page |

## Data display

| Component | Variants / states | Replaces |
|---|---|---|
| `DataTable` | sortable, paginated, column visibility, sticky header, empty/loading/error | DataTables 1.13 client-side |
| `DataTableToolbar` | Excel / PDF / Print / search / filters | DataTables buttons |
| `StatCard` | value, delta, caption, loading skeleton | scattered `<h1>` + totals |
| `ChartCard` | canvas + legend + export + no-data state | `grafica.js` fetch + canvas |
| `DiffBadge` | above / in-band / below | colour-coded spans in results pages |
| `ReadOnlyView` | print-optimised document | `view-links`, `view-glosario` |

## Forms

| Component | Variants / states | Replaces |
|---|---|---|
| `FormSection` | collapsible, completion indicator | 3,700-line single-form pages |
| `Field` | text, number, currency, date, select, multiselect, radio, toggle; help text; error; disabled | Bootstrap inputs |
| `CurrencyInput` | VES / USD suffix, thousands separator | `id_tipodivisa` + manual formatting |
| `ScoreInput` | 1–5 / points scale with live total | valuation factor selects |
| `CompetencyPicker` | searchable multi-select from catalog + tenant | giant `<select multiple>` |
| `DepartmentScopePicker` | ids list with "all visible" state | comma-separated `p_departamentos` |
| `FormActions` | Save / Save&next / Cancel; sticky on mobile | bottom-of-page buttons |
| `UnsavedChangesGuard` | confirm on navigate | none today (data loss) |
| `UploadField` | PDF/XLSX only, size shown, progress | `move_uploaded_file` with client filename |
| `Stepper` | 4-step onboarding | `insert-empresa` multiphase wizard |

## Feedback and dialogs

| Component | Variants / states | Replaces |
|---|---|---|
| `Toast` | success / error / info, auto-dismiss | SweetAlert2 `position: 'top-end'` calls |
| `ConfirmDialog` | destructive actions with typed confirmation for deletes | `Swal.fire` confirmations |
| `EmptyState` | icon, explanation, primary action | bare "no records" tables |
| `ErrorSummary` | field list + server message, no stack traces | `echo $e->getMessage()` |
| `TrialBanner` | days left / expired read-only | blocking Sweetalert in `header.php` |
| `Skeleton` | table / card / chart | blank screens while AJAX runs |

## Permission-aware primitives

| Component | Behaviour |
|---|---|
| `Can` (Blade directive) | hide an action when the flag is off; the server still authorises |
| `LockedHint` | explains *why* a section is invisible (avoids the silent dashboard redirect) |
| `PermissionGroup` | groups the 30 flags by module for the admin editor (B0-23 → Phase 6) |

## Accessibility and quality requirements (apply to every component)

- Keyboard operable; visible focus; no colour-only meaning (band status also uses text/icon).
- Labels bound to inputs; errors announced (`aria-describedby`, `role="alert"`).
- Tables: `<caption>` or `aria-label`, sortable headers as buttons with `aria-sort`.
- Contrast ≥ 4.5:1 for text, ≥ 3:1 for UI.
- RTL not required; Spanish-only strings extracted for future i18n.
- No layout shift on data load: skeletons reserve space.

## Build order (feeds Phase 2–4)

1. Tokens + `AppShell` + `SideNav` + `TrackSwitch` (Phase 2 shell)
2. `Field` family + `FormSection` + `FormActions` (unblocks cargos forms)
3. `DataTable` + toolbar + `EmptyState` (unblocks the 10 catalog modules)
4. `StatCard` + `ChartCard` (matrices)
5. Dialog/toast set (replaces all SweetAlert2 usage)
6. `PermissionGroup` (Phase 6 admin)
