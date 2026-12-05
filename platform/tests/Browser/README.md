# Browser baseline — B0-36

**Status: B0-36 partial; B0-37 showcase complete.** The Playwright + axe-core tooling runs against
the current public Laravel pages. There is no `/login` or `/dashboard` route yet, so the
login/dashboard baseline required by the B0-36 acceptance cannot be recorded until authentication
lands (Phase 2).

## Current coverage

| Surface | Route | Coverage |
|---|---|---|
| Public welcome page | `/` | axe WCAG 2 A/AA scan + full-page visual snapshot |
| Component showcase | `/showcase` | axe WCAG 2 A/AA scan + desktop/tablet/mobile visual snapshots |
| Health endpoint | `/up` | not a page; not captured |
| Login / dashboard | `/login`, `/dashboard` | routes do not exist in the current skeleton |

`npm run test:browser` builds the Vite assets first, so the page uses the compiled CSS in CI.
The test blocks external requests (the page links to `fonts.bunny.net`) so the visual snapshot is
deterministic and credential-free. The web server is started by Playwright with
`SESSION_DRIVER=array` and `CACHE_STORE=array`, so it does not need PostgreSQL.

## Commands

```bash
cd platform

# Run the baseline (Playwright starts `php artisan serve` itself).
npm run test:browser

# Regenerate the committed visual baseline after an intentional UI change.
npm run test:browser:update
```

If a server is already running on `http://127.0.0.1:8000`, set
`PLAYWRIGHT_SKIP_WEBSERVER=1` to reuse it. `PLAYWRIGHT_BASE_URL` overrides the base URL, and `PLAYWRIGHT_WEB_SERVER_COMMAND` overrides the
webServer command (useful when the app runs in a container).

## Files

- `playwright.config.js` — Chromium project, visual diff tolerance, webServer bootstrap.
- `tests/Browser/public-accessibility.spec.js` — public shell axe/visual/font-block tests.
- `tests/Browser/showcase.spec.js` — showcase axe and three-breakpoint visual tests.
- `tests/Browser/*-snapshots/*.png` — committed visual baselines.

## Known limitations

- Only Chromium and the default desktop viewport are configured.
- The axe scan checks `wcag2a` + `wcag2aa`; it does not yet run best-practice rules or mobile.
- A visual snapshot is environment-sensitive. It is generated on Linux/Chromium; if local
  screenshots differ, inspect the diff rather than blindly updating. CI sets `ignoreSnapshots` because
  the GitHub runner's font stack differs; axe, route, and overflow checks still run in CI.
- The showcase table scrolls horizontally on mobile; the test asserts page-level overflow is absent,
  not that all four columns fit at 390 px.
- No CI step installs Node/Playwright yet. B0-36 remains partial until the login/dashboard routes
  exist and the baseline is wired into CI.
