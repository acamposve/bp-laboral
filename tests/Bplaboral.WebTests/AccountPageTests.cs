using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bplaboral.WebTests;

/// <summary>
/// Login and registration pages must render without a database; POST services are resolved
/// lazily so a missing database cannot leak details or crash the page.
/// </summary>
public sealed class AccountPageTests
{
    [Fact]
    public async Task Login_page_renders_without_a_database()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/cuenta/iniciar-sesion");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Iniciar sesión", body, StringComparison.Ordinal);
        Assert.DoesNotContain("exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Registration_page_renders_without_a_database()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/cuenta/registro");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Cuenta de prueba", body, StringComparison.Ordinal);
        Assert.Contains("12 caracteres", body, StringComparison.Ordinal);
    }
}