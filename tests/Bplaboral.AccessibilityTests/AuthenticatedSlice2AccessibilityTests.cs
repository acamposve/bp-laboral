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
    private const string ReferenceEmailVariable = "BPLABORAL_A11Y_REFERENCE_EMAIL";
    private const string ReferencePasswordVariable = "BPLABORAL_A11Y_REFERENCE_PASSWORD";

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
        await SignInAsync(page, baseUrl, email, syntheticCredential);

        var failures = new List<string>();
        await ScanAsync(page, baseUrl, paths, failures);

        // R-83: the reference-data screen is only reachable for a platform administrator whose
        // active tenant is 83, so it needs its own session. Optional by design: without the seeded
        // credential this pass is skipped and the primary scan above stands on its own.
        string? referenceEmail = Environment.GetEnvironmentVariable(ReferenceEmailVariable);
        string? referenceCredential = Environment.GetEnvironmentVariable(ReferencePasswordVariable);
        if (string.IsNullOrWhiteSpace(referenceEmail) || string.IsNullOrWhiteSpace(referenceCredential))
        {
            // xUnit v2 has no diagnostic channel here; the omission is visible in the test output
            // and the CI seed step, while the primary scan still fails on any serious violation.
            Console.WriteLine(
                $"{ReferenceEmailVariable}/{ReferencePasswordVariable} are not configured; " +
                "the reference-data screen at /app/referencia was not scanned in this run.");
        }
        else
        {
            IPage referencePage = await browser.NewPageAsync();
            await SignInAsync(referencePage, baseUrl, referenceEmail, referenceCredential);
            await ScanAsync(referencePage, baseUrl, ["/app/referencia"], failures);
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static async Task SignInAsync(IPage page, string baseUrl, string email, string syntheticCredential)
    {
        await page.GotoAsync(baseUrl.TrimEnd('/') + "/app/sesion", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

        // Wait briefly and then report what was actually served: a bare Playwright timeout does not
        // say whether the SPA was missing (404 fallback), failed to boot, or simply had no form.
        try
        {
            await page.Locator("#email").WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 10_000,
            });
        }
        catch (TimeoutException)
        {
            string title = await page.TitleAsync();
            string body = (await page.ContentAsync())?.Trim() ?? string.Empty;
            throw new InvalidOperationException(
                $"The sign-in form was not rendered at {page.Url}. Document title: '{title}'. " +
                $"Served body starts with: {body[..Math.Min(400, body.Length)]}");
        }

        await page.FillAsync("#email", email);
        await page.FillAsync("#credential", syntheticCredential);
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync(
            url => !url.Contains("/app/sesion", StringComparison.OrdinalIgnoreCase),
            new PageWaitForURLOptions { Timeout = 15_000 });
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    private static async Task ScanAsync(IPage page, string baseUrl, string[] paths, List<string> failures)
    {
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