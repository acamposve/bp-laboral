using System.Net;
using System.Text.RegularExpressions;

using Bplaboral.Web.Routing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bplaboral.WebTests;

/// <summary>
/// A-004/UI-6 route-compatibility coverage: every retired Razor screen answers exactly one
/// permanent redirect to the React route that replaced it, the redirect carries no content, no
/// row points at another redirect (no chains) and the approved legacy catalogue never redirects
/// to a retired screen. Synthetic hosts only.
/// </summary>
public sealed class ReactRouteRedirectTests
{
    [Fact]
    public void Every_row_targets_a_terminal_react_route()
    {
        Assert.NotEmpty(ReactRouteRedirects.Routes);
        Assert.Equal(ReactRouteRedirects.Routes.Count, ReactRouteRedirects.Routes
            .Select(redirect => redirect.OldPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count());

        foreach (ReactRouteRedirect redirect in ReactRouteRedirects.Routes)
        {
            Assert.StartsWith("/", redirect.OldPath, StringComparison.Ordinal);
            Assert.StartsWith(ReactRouteRedirects.ReactRoot + "/", redirect.ReactPath, StringComparison.Ordinal);
            Assert.False(
                ReactRouteRedirects.TryMatch(redirect.ReactPath, out _),
                $"{redirect.ReactPath} redirects to itself or to another retired route.");
        }
    }

    [Fact]
    public void Route_map_is_recorded_in_the_approved_route_inventory()
    {
        string inventory = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ROUTE_INVENTORY.md"));

        Assert.Contains(ReactRouteRedirects.ApprovalDecision, inventory, StringComparison.Ordinal);
        foreach (ReactRouteRedirect redirect in ReactRouteRedirects.Routes)
        {
            Assert.Contains(redirect.ReactPath, inventory, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Approved_legacy_catalogue_never_redirects_to_a_retired_screen()
    {
        foreach (LegacyRoute route in LegacyRouteCatalog.Routes)
        {
            // Only Redirect rows can chain: a Direct row answers 501 without a Location header, and
            // its target documents a future /api/v1 data endpoint rather than a UI screen.
            if (route.Kind != LegacyRouteKind.Redirect || string.IsNullOrWhiteSpace(route.TargetPath))
            {
                continue;
            }

            string target = route.TargetPath.Split('?')[0];
            Assert.False(
                ReactRouteRedirects.TryMatch(target, out string reactPath),
                $"{route.Id} still redirects to the retired route {target}; point it at {reactPath} instead.");
        }
    }

    [Fact]
    public async Task Every_retired_route_redirects_permanently_to_its_react_route()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        foreach (ReactRouteRedirect redirect in ReactRouteRedirects.Routes)
        {
            HttpResponseMessage response = await client.GetAsync(ConcretePath(redirect.OldPath));

            Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
            Assert.Equal(redirect.ReactPath, response.Headers.Location?.ToString());
            Assert.Equal(0L, response.Content.Headers.ContentLength ?? 0L);
            Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData("/ORGANIGRAMA", "/app/estructura")]
    [InlineData("/cargos/1/descripcion/", "/app/estructura")]
    [InlineData("/valoracion/?ca=1&inserted=1", "/app/valoracion")]
    [InlineData("/Desempeno/Evaluaciones/Nueva", "/app/desempeno")]
    public async Task Matching_is_case_insensitive_and_drops_trailing_slash_and_query(string path, string expected)
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        HttpResponseMessage response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task State_changing_request_is_never_answered_with_a_screen_redirect()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // A retired Razor form action (POST /cargos/crear) must not be converted into a GET on the
        // React screen: the equivalent write now lives on /api/v1 with its own antiforgery check.
        HttpResponseMessage response = await client.PostAsync(
            "/cargos/crear",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["departmentId"] = "1",
                ["name"] = "Cargo sintético",
            }));

        // The retired view is never rendered, and any redirect this request produces is never a
        // redirect to a React screen (an unauthenticated write may only be challenged to sign-in).
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        string? location = response.Headers.Location?.ToString();
        if (location is not null)
        {
            Assert.DoesNotContain("/app/", location, StringComparison.Ordinal);
        }
    }

    private static string ConcretePath(string template)
    {
        return Regex.Replace(template, "\\{[^}]*\\}", "1", RegexOptions.CultureInvariant);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }
}