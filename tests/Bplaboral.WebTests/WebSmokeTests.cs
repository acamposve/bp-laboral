using Bplaboral.Web.Controllers;

namespace Bplaboral.WebTests;

public sealed class WebSmokeTests
{
    [Fact]
    public void WebAssembly_ExposesHomeController()
    {
        string? name = typeof(HomeController).Assembly.GetName().Name;

        Assert.Equal("Bplaboral.Web", name);
    }
}