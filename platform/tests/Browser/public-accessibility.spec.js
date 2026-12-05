import { AxeBuilder } from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

const axeSummary = (violations) => violations
    .map((violation) => `${violation.id}: ${violation.help} (${violation.nodes.length} node(s))`)
    .join('\n');

async function blockExternalRequests(page) {
    const blocked = [];

    await page.route('**/*', (route) => {
        const url = route.request().url();
        const host = new URL(url).hostname;

        if (['127.0.0.1', 'localhost'].includes(host)) {
            return route.continue();
        }

        blocked.push(url);

        return route.abort();
    });

    return blocked;
}

test.describe('unauthenticated public shell', () => {
    test('welcome page has no WCAG 2 A/AA axe violations', async ({ page }) => {
        await blockExternalRequests(page);
        await page.goto('/');
        await page.waitForLoadState('networkidle');

        const results = await new AxeBuilder({ page })
            .withTags(['wcag2a', 'wcag2aa'])
            .analyze();

        expect(results.violations, axeSummary(results.violations)).toEqual([]);
    });

    test('external font requests are blocked, not fetched', async ({ page }) => {
        const blocked = await blockExternalRequests(page);
        await page.goto('/');
        await page.waitForLoadState('networkidle');

        expect(blocked.some((url) => url.includes('fonts.bunny.net'))).toBe(true);
    });

    test('welcome page visual baseline', async ({ page }) => {
        await blockExternalRequests(page);
        await page.goto('/');
        await page.waitForLoadState('networkidle');

        await expect(page).toHaveScreenshot('welcome.png', { fullPage: true });
    });
});
