using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using Microsoft.Playwright;

namespace Bplaboral.AccessibilityTests;

/// <summary>
/// Authenticated Slice 2 axe fixture. It runs only when a synthetic tenant/base URL and
/// credentials are supplied; without them it skips, never falsely passes. Credentials come from
/// environment variables and are never committed.
/// </summary>
[Trait("Category", "Accessibility")]
public sealed class AuthenticatedSlice2AccessibilityTests
{
    private const string BaseUrlVariable = "BPLABORAL_A11Y_AUTH_BASE_URL";
    private const string EmailVariable = "BPLABORAL_A11Y_AUTH_EMAIL";
    private const string PasswordVariable = "BPLABORAL_A11Y_AUTH_PASSWORD";
    private const string PathVariable = "BPLABORAL_A11Y_AUTH_PATH";

    [SkippableFact]
    public async Task Authenticated_slice2_page_has_no_serious_or_critical_axe_violations()
    {
        string? baseUrl = Environment.GetEnvironmentVariable(BaseUrlVariable);
        string? email = Environment.GetEnvironmentVariable(EmailVariable);
        string? syntheticCredential = Environment.GetEnvironmentVariable(PasswordVariable);
        Skip.If(string.IsNullOrWhiteSpace(baseUrl), $"{BaseUrlVariable} is not configured.");
        Skip.If(string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(syntheticCredential),
            "Synthetic accessibility credentials are not configured.");

        // A-004/UI-6: the Slice 2 module screens are React routes under /app; the old Razor
        // route now answers a permanent redirect, so the fixture scans the React screen directly.
        string path = Environment.GetEnvironmentVariable(PathVariable) ?? "/app/valoracion";
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        IPage page = await browser.NewPageAsync();
        await page.GotoAsync(baseUrl.TrimEnd('/') + "/cuenta/iniciar-sesion", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.FillAsync("input[name='Email']", email);
        await page.FillAsync("input[name='Password']", syntheticCredential);
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync(
            url => !url.Contains("/cuenta/iniciar-sesion", StringComparison.OrdinalIgnoreCase),
            new PageWaitForURLOptions { Timeout = 15_000 });
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        await page.GotoAsync(baseUrl.TrimEnd('/') + path, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

        AxeResult results = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions
            {
                Type = "tag",
                Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"]
            }
        });
        AxeResultItem[] blocking = results.Violations
            .Where(violation => violation.Impact is "serious" or "critical")
            .ToArray();
        Assert.True(
            blocking.Length == 0,
            string.Join(Environment.NewLine, blocking.Select(violation =>
                $"{violation.Id} ({violation.Impact}): {violation.Help} [{string.Join(", ", violation.Nodes.Select(node => node.Target))}]")));
    }
}