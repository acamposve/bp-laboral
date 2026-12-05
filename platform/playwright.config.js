import { defineConfig, devices } from '@playwright/test';

/**
 * B0-36 — unauthenticated public baseline.
 *
 * The current Laravel skeleton exposes `/` and `/up` only; there is no login or
 * dashboard route yet. The webServer env overrides keep the public page free of
 * a database dependency so this baseline can run without credentials.
 */
export default defineConfig({
    testDir: './tests/Browser',
    fullyParallel: true,
    // TEMPORARY: local snapshots are generated on Linux/Chromium, while the
    // ubuntu-latest runner has a different font stack. CI ignores screenshot
    // bytes until CI-generated PNG baselines are committed; axe and responsive/
    // overflow assertions still run.
    ignoreSnapshots: Boolean(process.env.CI),
    forbidOnly: Boolean(process.env.CI),
    retries: process.env.CI ? 2 : 0,
    workers: process.env.CI ? 1 : undefined,
    reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
    use: {
        baseURL: process.env.PLAYWRIGHT_BASE_URL || 'http://127.0.0.1:8000',
        trace: 'retain-on-failure',
        screenshot: 'only-on-failure',
        colorScheme: 'light',
        reducedMotion: 'reduce',
    },
    expect: {
        toHaveScreenshot: {
            animations: 'disabled',
            maxDiffPixelRatio: 0.01,
        },
    },
    projects: [
        {
            name: 'chromium',
            use: { ...devices['Desktop Chrome'] },
        },
    ],
    webServer: process.env.PLAYWRIGHT_SKIP_WEBSERVER
        ? undefined
        : {
              command: process.env.PLAYWRIGHT_WEB_SERVER_COMMAND
                  || 'php artisan serve --host=127.0.0.1 --port=8000 --no-reload',
              url: 'http://127.0.0.1:8000',
              reuseExistingServer: !process.env.CI,
              timeout: 120_000,
              env: {
                  SESSION_DRIVER: 'array',
                  CACHE_STORE: 'array',
                  QUEUE_CONNECTION: 'sync',
              },
          },
});
