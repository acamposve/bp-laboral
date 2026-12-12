using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using Microsoft.Playwright;

namespace Bplaboral.AccessibilityTests;

/// <summary>
/// Authenticated axe fixture. It runs only when a synthetic tenant/base URL and credentials are
/// supplied; without them it skips, never falsely passes. Credentials come from environment
/// variables and are never committed.
/// </summary>
/// <remarks>
/// F5: the scanned route list now covers every authenticated React screen that has a data
/// projection — the Slice 2 valuation screen plus the account, company, administration and
/// catalog sections that were still Razor-only. A single violation on any of them fails the test,
/// so an unauthenticated or partially scanned run cannot pass. <c>BPLABORAL_A11Y_AUTH_PATH</c>
/// still overrides the list (comma or semicolon separated) for a focused local run.
/// </remarks>
[Trait("Category", "Accessibility")]
public sealed class AuthenticatedSlice2AccessibilityTests
{
    private const string BaseUrlVariable = "BPLABORAL_A11Y_AUTH_BASE_URL";
    private const string EmailVariable = "BPLABORAL_A11Y_AUTH_EMAIL";
    private const string PasswordVariable = "BPLABORAL_A11Y_AUTH_PASSWORD";
    private const string PathVariable = "BPLABORAL_A11Y_AUTH_PATH";

    /// <summary>Authenticated React routes scanned by default, one per shipped data screen.</summary>
    private static readonly string[] DefaultPaths =
    [
        "/app/valoracion",
        "/app/estructura",
        "/app/bandas",
        "/app/resultados",
        "/app/operaciones",
        "/app/beneficios",
        "/app/desempeno",
        "/app/cuenta",
        "/app/empresa",
        "/app/empresa/onboarding",
        "/app/administracion",
        "/app/catalogos",
        "/app/documentos",
        "/app/importaciones",
    ];

    [SkippableFact]
    public async Task Authenticated_pages_have_no_serious_or_critical_axe_violations()
    {
        string? baseUrl = Environment.GetEnvironmentVariable(BaseUrlVariable);
        string? email = Environment.GetEnvironmentVariable(EmailVariable);
        string? syntheticCredential = Environment.GetEnvironmentVariable(PasswordVariable);
        Skip.If(string.IsNullOrWhiteSpace(baseUrl), $"{BaseUrlVariable} is not configured.");
        Skip.If(string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(syntheticCredential),
            "Synthetic accessibility credentials are not configured.");

        string[] paths = ResolvePaths();

        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        IPage page = await browser.NewPageAsync();
        // UI-6 is complete: the sign-in screen is the SPA route. The form is the same one a person
        // uses, so the scan authenticates through the product rather than with a fixture cookie.
        await page.GotoAsync(baseUrl.TrimEnd('/') + "/app/sesion", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.FillAsync("#email", email);
        await page.FillAsync("#credential", syntheticCredential);
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync(
            url => !url.Contains("/app/sesion", StringComparison.OrdinalIgnoreCase),
            new PageWaitForURLOptions { Timeout = 15_000 });
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        var failures = new List<string>();
        foreach (string path in paths)
        {
            // A-004/UI-6: the scanned routes are React routes under /app; the old Razor routes
            // answer a permanent redirect, so the fixture visits the React screen directly.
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
            failures.AddRange(blocking.Select(violation =>
                $"{path} → {violation.Id} ({violation.Impact}): {violation.Help} [{string.Join(", ", violation.Nodes.Select(node => node.Target))}]"));
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static string[] ResolvePaths()
    {
        string? configured = Environment.GetEnvironmentVariable(PathVariable);
        if (string.IsNullOrWhiteSpace(configured))
        {
            return DefaultPaths;
        }

        string[] parsed = configured
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => path.StartsWith('/'))
            .ToArray();
        return parsed.Length > 0 ? parsed : DefaultPaths;
    }
}