# B0-38 — UI baseline metrics (local)

**Generated:** 2026-12-05T11:42:41.522Z · **Lighthouse:** 13.7.0 · **Base:** http://127.0.0.1:8000

Local, credential-free baseline against the current public routes. External font requests are blocked.
Raw Lighthouse JSON lives under `artifacts/phase0/b0-38/` and is not committed. Scores vary with host load.

| Route | Form factor | Performance | Accessibility | Best practices | SEO | LCP (ms) | CLS | TBT (ms) | FCP (ms) | Speed Index (ms) |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` | mobile | 99 | 100 | 100 | 91 | 1682.55 | 0 | 21.5 | 1682.55 | 1896.48 |
| `/` | desktop | 100 | 100 | 100 | 91 | 476.11 | 0 | 0 | 476.11 | 664.03 |
| `/showcase` | mobile | 99 | 100 | 100 | 91 | 785.12 | 0 | 125.5 | 785.12 | 785.12 |
| `/showcase` | desktop | 100 | 100 | 100 | 91 | 236.73 | 0 | 0 | 236.73 | 298.61 |

## Reproduce

```bash
# with the app running on http://127.0.0.1:8000
node tools/phase0/lighthouse-baseline.mjs
```

