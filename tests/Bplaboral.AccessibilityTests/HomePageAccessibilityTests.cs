using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using Microsoft.Playwright;

namespace Bplaboral.AccessibilityTests;

/// <summary>
/// Browser accessibility harness (T0-07). The web application is started by the CI workflow and
/// its base URL is supplied through <c>BPLABORAL_A11Y_BASE_URL</c>; omitted locally means skipped,
/// never falsely passed.
/// </summary>
[Trait("Category", "Accessibility")]
public sealed class HomePageAccessibilityTests
{
    private const string BaseUrlVariable = "BPLABORAL_A11Y_BASE_URL";

    [SkippableFact]
    public async Task PublicPrivacyPage_HasNoSeriousOrCriticalAxeViolations()
    {
        string? baseUrl = Environment.GetEnvironmentVariable(BaseUrlVariable);
        Skip.If(string.IsNullOrWhiteSpace(baseUrl), $"{BaseUrlVariable} is not configured.");

        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        IPage page = await browser.NewPageAsync();
        // F10 retired the Razor privacy page: the anonymous destination is the SPA route, which
        // the redirect map points /Home/Privacy at for old bookmarks.
        string pageUrl = baseUrl.TrimEnd('/') + "/app/privacidad";
        await page.GotoAsync(pageUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle
        });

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
            string.Join(
                Environment.NewLine,
                blocking.Select(violation =>
                    $"{violation.Id} ({violation.Impact}): {violation.Help} [{string.Join(", ", violation.Nodes.Select(node => node.Target))}]")));
    }
}