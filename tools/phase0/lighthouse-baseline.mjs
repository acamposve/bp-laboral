#!/usr/bin/env node
// B0-38 — record a small, reproducible Lighthouse baseline for the public routes.
//
// Usage (with the app already running on http://127.0.0.1:8000):
//   node tools/phase0/lighthouse-baseline.mjs
//
// Raw Lighthouse JSON is written to artifacts/phase0/b0-38/ (git-ignored).
// The committed summary is docs/phase0/b0-38-ui-baseline.{json,md}.
import { spawnSync } from 'node:child_process';
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from 'playwright';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(HERE, '../..');
const PLATFORM = path.join(ROOT, 'platform');
const RAW_DIR = path.join(ROOT, 'artifacts/phase0/b0-38');
const DOC_JSON = path.join(ROOT, 'docs/phase0/b0-38-ui-baseline.json');
const DOC_MD = path.join(ROOT, 'docs/phase0/b0-38-ui-baseline.md');
const BASE = process.env.BP_BASE_URL || 'http://127.0.0.1:8000';
const LIGHTHOUSE = path.join(PLATFORM, 'node_modules/.bin/lighthouse');

const ROUTES = [
    { name: 'home', path: '/' },
    { name: 'showcase', path: '/showcase' },
];

const DEVICES = [
    { name: 'mobile', args: [] },
    { name: 'desktop', args: ['--preset=desktop'] },
];

const METRICS = {
    first_contentful_paint_ms: 'first-contentful-paint',
    largest_contentful_paint_ms: 'largest-contentful-paint',
    total_blocking_time_ms: 'total-blocking-time',
    cumulative_layout_shift: 'cumulative-layout-shift',
    speed_index_ms: 'speed-index',
    time_to_interactive_ms: 'interactive',
};

function metricValue(report, auditId) {
    const value = report.audits?.[auditId]?.numericValue;
    return typeof value === 'number' ? Math.round(value * 100) / 100 : null;
}

function categoryScores(report) {
    return Object.fromEntries(
        Object.entries(report.categories).map(([key, category]) => [
            key,
            category.score === null ? null : Math.round(category.score * 100),
        ]),
    );
}

async function main() {
    await fs.mkdir(RAW_DIR, { recursive: true });
    const chromePath = chromium.executablePath();
    const generatedAt = new Date().toISOString();
    const runs = [];

    for (const route of ROUTES) {
        for (const device of DEVICES) {
            const url = `${BASE}${route.path}`;
            const rawFile = path.join(RAW_DIR, `${route.name}-${device.name}.json`);
            const args = [
                url,
                '--quiet',
                '--output=json',
                `--output-path=${rawFile}`,
                '--only-categories=performance,accessibility,best-practices,seo',
                '--chrome-flags=--headless --no-sandbox --disable-dev-shm-usage',
                '--blocked-url-patterns=https://fonts.bunny.net/*',
                '--disable-full-page-screenshot',
                ...device.args,
            ];

            console.log(`Lighthouse ${device.name.padEnd(7)} ${url}`);
            const result = spawnSync(LIGHTHOUSE, args, {
                cwd: PLATFORM,
                env: { ...process.env, CHROME_PATH: chromePath },
                encoding: 'utf8',
                timeout: 180_000,
            });

            if (result.status !== 0) {
                throw new Error(`Lighthouse failed for ${url} (${device.name}): ${(result.stderr || result.stdout || '').trim()}`);
            }

            const report = JSON.parse(await fs.readFile(rawFile, 'utf8'));
            const metrics = Object.fromEntries(
                Object.entries(METRICS).map(([key, auditId]) => [key, metricValue(report, auditId)]),
            );

            runs.push({
                route: route.path,
                form_factor: device.name,
                url,
                categories: categoryScores(report),
                metrics,
                raw_report: path.relative(ROOT, rawFile),
            });
        }
    }

    const summary = {
        generated_at: generatedAt,
        lighthouse_version: JSON.parse(await fs.readFile(path.join(PLATFORM, 'node_modules/lighthouse/package.json'), 'utf8')).version,
        chrome_path: 'Playwright-managed Chromium',
        base_url: BASE,
        blocked_urls: ['https://fonts.bunny.net/*'],
        runs,
        note: 'Local Lighthouse baseline; raw JSON is under artifacts/ and is git-ignored. Scores vary with host load.',
    };
    await fs.writeFile(DOC_JSON, `${JSON.stringify(summary, null, 2)}\n`);

    const lines = [
        '# B0-38 — UI baseline metrics (local)',
        '',
        `**Generated:** ${generatedAt} · **Lighthouse:** ${summary.lighthouse_version} · **Base:** ${BASE}`,
        '',
        'Local, credential-free baseline against the current public routes. External font requests are blocked.',
        'Raw Lighthouse JSON lives under `artifacts/phase0/b0-38/` and is not committed. Scores vary with host load.',
        '',
        '| Route | Form factor | Performance | Accessibility | Best practices | SEO | LCP (ms) | CLS | TBT (ms) | FCP (ms) | Speed Index (ms) |',
        '|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|',
    ];
    for (const run of runs) {
        lines.push(
            `| \`${run.route}\` | ${run.form_factor} | ${run.categories.performance ?? '—'} | ${run.categories.accessibility ?? '—'} | ${run.categories['best-practices'] ?? '—'} | ${run.categories.seo ?? '—'} | ${run.metrics.largest_contentful_paint_ms ?? '—'} | ${run.metrics.cumulative_layout_shift ?? '—'} | ${run.metrics.total_blocking_time_ms ?? '—'} | ${run.metrics.first_contentful_paint_ms ?? '—'} | ${run.metrics.speed_index_ms ?? '—'} |`,
        );
    }
    lines.push('', '## Reproduce', '', '```bash', '# with the app running on http://127.0.0.1:8000', 'node tools/phase0/lighthouse-baseline.mjs', '```', '');
    await fs.writeFile(DOC_MD, `${lines.join('\n')}\n`);

    console.log(`wrote ${path.relative(ROOT, DOC_JSON)} and ${path.relative(ROOT, DOC_MD)}`);
}

await main().catch((error) => {
    console.error(error instanceof Error ? error.message : String(error));
    process.exitCode = 1;
});
