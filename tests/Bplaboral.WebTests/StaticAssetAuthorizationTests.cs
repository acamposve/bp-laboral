using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bplaboral.WebTests;

/// <summary>
/// Static assets must stay anonymously reachable; otherwise the fallback policy redirects CSS
/// and scripts to login, breaking layout, accessibility and every unauthenticated page.
/// </summary>
public sealed class StaticAssetAuthorizationTests
{
    [Fact]
    public async Task Stylesheet_is_anonymous_and_served()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/css/site.css");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadAsStringAsync()).Length > 0);
    }
}
