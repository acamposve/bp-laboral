using System.Net;
using System.Text.Json;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Navigation;
using Bplaboral.Web.Routing;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T1-07 authorization map: every SPA destination is gated by an explicit resource/action policy.
/// </summary>
/// <remarks>
/// <para>
/// Until F10 the menu was derived from <c>NavigationCatalog</c> while rendering the Razor layout,
/// and <c>NavigationBuilder</c> filtered it with a per-item authorization check. The layout is
/// gone, so the derivation now happens in the React client against the permissions and roles the
/// session endpoint returns. That keeps the property worth testing — an entry appears only when its
/// explicit policy succeeds — but moves the observation point: the catalogue must stay a map of
/// <c>/app</c> routes to policies that exist, and the session must grant exactly the policies the
/// principal holds, so a customer never sees a platform-administrator entry.
/// </para>
/// </remarks>
public sealed class NavigationAuthorizationTests
{
    [Fact]
    public void Every_destination_is_a_terminal_spa_route()
    {
        Assert.NotEmpty(NavigationCatalog.All);

        foreach (NavigationItem item in NavigationCatalog.All)
        {
            Assert.StartsWith(ReactRouteRedirects.ReactRoot + "/", item.Path, StringComparison.Ordinal);

            // A catalogue entry that pointed at a retired Razor route would send the client through
            // the redirect middleware instead of straight to the screen.
            Assert.False(
                ReactRouteRedirects.TryMatch(item.Path, out string reactPath),
                $"{item.Path} is a retired route; point the entry at {reactPath}.");
        }
    }

    /// <summary>
    /// Every catalogue entry names a policy the host actually registers, so a screen can never be
    /// listed without something to gate it.
    /// </summary>
    [Fact]
    public async Task Every_destination_is_gated_by_a_registered_policy()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        IAuthorizationPolicyProvider provider = factory.Services
            .GetRequiredService<IAuthorizationPolicyProvider>();

        foreach (NavigationItem item in NavigationCatalog.All)
        {
            Assert.NotNull(await provider.GetPolicyAsync(item.Policy));
        }
    }

    /// <summary>
    /// The catalogue holds the policy names only, so the set is what the client can render: the
    /// platform-administrator entries must be the only ones a customer cannot hold.
    /// </summary>
    [Fact]
    public void Only_the_reference_data_and_import_entries_require_a_platform_administrator()
    {
        string[] platformPolicies = NavigationCatalog.All
            .Where(item => IsPlatformAdminOnly(item.Policy))
            .Select(item => item.Policy)
            .OrderBy(policy => policy, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[] { AuthorizationPolicies.PlatformManage, AuthorizationPolicies.ReferenceDataRead }
                .OrderBy(policy => policy, StringComparer.Ordinal),
            platformPolicies);
    }

    [Fact]
    public async Task Customer_session_grants_the_customer_entries_and_none_platform_only_entry()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        (string[] permissions, string[] roles) = await GetSessionAsync(client);

        NavigationItem[] reachable = NavigationCatalog.All
            .Where(item => permissions.Contains(item.Policy, StringComparer.Ordinal))
            .ToArray();

        // The derivation rule itself: an entry is reachable exactly when the session grants its
        // policy, and a customer grant never reaches a platform-administrator entry.
        Assert.All(reachable, item => Assert.False(IsPlatformAdminOnly(item.Policy)));

        // The customer's own entries are present...
        Assert.Contains(reachable, item => item.Path == "/app/valoracion");
        Assert.Contains(reachable, item => item.Path == "/app/bandas");
        Assert.Contains(reachable, item => item.Path == "/app/cuenta");

        // ... and the reference-data and staged-import entries are not.
        Assert.DoesNotContain(reachable, item => item.Path == "/app/referencia");
        Assert.DoesNotContain(reachable, item => item.Path == "/app/importaciones");
        Assert.DoesNotContain(AuthorizationPolicies.ReferenceDataRead, permissions);
        Assert.DoesNotContain(AuthorizationPolicies.PlatformManage, permissions);
        Assert.DoesNotContain("PlatformAdmin", roles);
    }

    /// <summary>
    /// The reference administrator reaches the reference-data entry through its role: the policy is
    /// <c>PlatformAdminOnly</c>, so the permission list does not carry it and the role does.
    /// </summary>
    [Fact]
    public async Task Platform_admin_session_is_the_only_one_with_the_reference_data_entry()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        (string[] permissions, string[] roles) = await GetSessionAsync(client);

        // The entry exists in the catalogue, the role unlocks it, and the permission list does not
        // carry it because a PlatformAdminOnly policy is evaluated against the role, not a claim.
        Assert.Contains(NavigationCatalog.All, item => item.Path == "/app/referencia");
        Assert.Contains("PlatformAdmin", roles);
        Assert.DoesNotContain(AuthorizationPolicies.ReferenceDataRead, permissions);
    }

    [Fact]
    public async Task Anonymous_session_grants_no_entry()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/session")).StatusCode);
    }

    private static bool IsPlatformAdminOnly(string policy)
    {
        // "Authenticated" is a session guarantee, not a resource/action pair, so it has no entry in
        // the closed catalog and is never platform-administrator-only.
        return PolicyCatalog.All.SingleOrDefault(definition => definition.Name == policy)
            is { PlatformAdminOnly: true };
    }

    private static async Task<(string[] Permissions, string[] Roles)> GetSessionAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/session");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return (
            json.RootElement.GetProperty("permissions").EnumerateArray()
                .Select(item => item.GetString()!).ToArray(),
            json.RootElement.GetProperty("identity").GetProperty("roles").EnumerateArray()
                .Select(item => item.GetString()!).ToArray());
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                            TestAuthenticationHandler.SchemeName,
                            _ => { });

                    services.Configure<AuthenticationOptions>(options =>
                    {
                        options.DefaultScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
                    });
                });
            });
    }
}