using System.Net;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Bplaboral.WebTests;

/// <summary>
/// T1-07 menu derivation: items appear only when their explicit policy succeeds.
/// </summary>
public sealed class NavigationAuthorizationTests
{
    [Fact]
    public async Task Customer_menu_shows_customer_policies_and_hides_reference_admin()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "customer-a");

        HttpResponseMessage response = await client.GetAsync("/Home/Privacy");
        string body = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Empresas", body, StringComparison.Ordinal);
        Assert.Contains("Catálogos compartidos", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Datos de referencia", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Roles", body, StringComparison.Ordinal);

        // A-004/UI-6: authorized module entries now point at the React screens, never at the
        // retired Razor routes.
        Assert.Contains("href=\"/app/valoracion\"", body, StringComparison.Ordinal);
        Assert.Contains("href=\"/app/bandas\"", body, StringComparison.Ordinal);
        Assert.Contains("href=\"/app/resultados\"", body, StringComparison.Ordinal);
        Assert.Contains("href=\"/app/beneficios\"", body, StringComparison.Ordinal);
        Assert.Contains("href=\"/app/desempeno\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/valoracion\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/bandas\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/resultados\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/desempeno/evaluaciones\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/beneficios/matriz\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Platform_admin_menu_includes_reference_data()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = CreateClient(factory, "reference-admin");

        HttpResponseMessage response = await client.GetAsync("/Home/Privacy");
        string body = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Datos de referencia", body, StringComparison.Ordinal);
        Assert.Contains("Empresas", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Anonymous_menu_contains_no_authorized_items()
    {
        using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/Home/Privacy");
        string body = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("Datos de referencia", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Catálogos compartidos", body, StringComparison.Ordinal);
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

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string principal)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.PrincipalHeader, principal);
        return client;
    }
}