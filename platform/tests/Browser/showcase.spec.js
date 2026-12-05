import { AxeBuilder } from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

const BREAKPOINTS = [
    { name: 'desktop', width: 1440, height: 900 },
    { name: 'tablet', width: 834, height: 1112 },
    { name: 'mobile', width: 390, height: 844 },
];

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

test('component showcase has no WCAG 2 A/AA axe violations', async ({ page }) => {
    await blockExternalRequests(page);
    const response = await page.goto('/showcase');

    expect(response?.status()).toBe(200);
    await expect(page.getByRole('heading', { name: 'Component showcase', level: 1 })).toBeVisible();

    const results = await new AxeBuilder({ page })
        .withTags(['wcag2a', 'wcag2aa'])
        .analyze();

    expect(results.violations, axeSummary(results.violations)).toEqual([]);
});

for (const breakpoint of BREAKPOINTS) {
    test(`component showcase works at ${breakpoint.name}`, async ({ page }) => {
        const blocked = await blockExternalRequests(page);
        await page.setViewportSize({ width: breakpoint.width, height: breakpoint.height });

        const response = await page.goto('/showcase');
        expect(response?.status()).toBe(200);

        await expect(page.getByRole('heading', { name: 'Buttons & actions' })).toBeVisible();
        await expect(page.getByRole('heading', { name: 'Form fields' })).toBeVisible();
        await expect(page.getByRole('heading', { name: 'Table & states' })).toBeVisible();
        await expect(page.getByRole('dialog', { name: 'Confirm status change' })).toBeVisible();

        const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
        expect(overflow).toBeLessThanOrEqual(1);

        // The showcase does not load the external font used by the welcome page.
        expect(blocked.filter((url) => url.includes('fonts.bunny.net'))).toEqual([]);

        await expect(page).toHaveScreenshot(`showcase-${breakpoint.name}.png`, { fullPage: true });
    });
}
