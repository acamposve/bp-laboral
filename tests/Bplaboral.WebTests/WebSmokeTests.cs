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

    /// <summary>
    /// A-004/UI-6: once a React screen ships, its Razor controller is deleted rather than kept as
    /// a fallback. These controllers only rendered the retired views; the dashboard action of
    /// HomeController was removed as well, leaving Privacy and Error in place.
    /// </summary>
    [Theory]
    [InlineData("Bplaboral.Web.Controllers.OrganizationController")]
    [InlineData("Bplaboral.Web.Controllers.JobsController")]
    [InlineData("Bplaboral.Web.Controllers.JobDescriptionsController")]
    [InlineData("Bplaboral.Web.Controllers.JobHierarchyController")]
    [InlineData("Bplaboral.Web.Controllers.ValuationController")]
    [InlineData("Bplaboral.Web.Controllers.PayrollController")]
    [InlineData("Bplaboral.Web.Controllers.BenefitsController")]
    [InlineData("Bplaboral.Web.Controllers.PerformanceController")]
    [InlineData("Bplaboral.Web.Models.ValuationFormViewModel")]
    [InlineData("Bplaboral.Web.Models.SalaryBandPageViewModel")]
    public void Retired_razor_controllers_and_view_models_are_gone(string typeName)
    {
        Assert.Null(typeof(HomeController).Assembly.GetType(typeName, throwOnError: false));
    }

    [Fact]
    public void HomeController_no_longer_renders_the_dashboard()
    {
        Assert.Null(typeof(HomeController).GetMethod("Index"));
        Assert.NotNull(typeof(HomeController).GetMethod("Privacy"));
        Assert.NotNull(typeof(HomeController).GetMethod("Error"));
    }
}