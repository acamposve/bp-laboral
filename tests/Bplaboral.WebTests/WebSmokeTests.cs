using System.Reflection;

namespace Bplaboral.WebTests;

public sealed class WebSmokeTests
{
    [Fact]
    public void WebAssembly_IsTheEntryAssemblyUnderTest()
    {
        string? name = typeof(Program).Assembly.GetName().Name;

        Assert.Equal("Bplaboral.Web", name);
    }

    /// <summary>
    /// A-004/UI-6 (F10 completed): with the last Razor screens gone, the controllers that only
    /// rendered them are deleted rather than kept as a fallback. The list keeps every controller
    /// retired by the module-by-module migration so nobody reintroduces one by accident.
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
    [InlineData("Bplaboral.Web.Controllers.HomeController")]
    [InlineData("Bplaboral.Web.Controllers.AccountController")]
    [InlineData("Bplaboral.Web.Controllers.AdministrationController")]
    [InlineData("Bplaboral.Web.Controllers.CustomerController")]
    [InlineData("Bplaboral.Web.Controllers.DepartmentController")]
    [InlineData("Bplaboral.Web.Controllers.ReferenceDataController")]
    [InlineData("Bplaboral.Web.Controllers.ReferenceCatalogAdminController")]
    [InlineData("Bplaboral.Web.Controllers.TenantController")]
    [InlineData("Bplaboral.Web.Models.ValuationFormViewModel")]
    [InlineData("Bplaboral.Web.Models.SalaryBandPageViewModel")]
    [InlineData("Bplaboral.Web.Navigation.NavigationBuilder")]
    public void Retired_razor_controllers_and_view_models_are_gone(string typeName)
    {
        Assert.Null(typeof(Program).Assembly.GetType(typeName, throwOnError: false));
    }

    /// <summary>
    /// The web assembly carries no compiled Razor page and no action that asks for a view: the
    /// only rendering surface left is the static React shell, and <c>AddControllers</c> registers
    /// no view engine to serve one.
    /// </summary>
    [Fact]
    public void No_razor_page_is_compiled_into_the_web_assembly()
    {
        Assembly webAssembly = typeof(Program).Assembly;
        Type razorPage = typeof(Microsoft.AspNetCore.Mvc.Razor.RazorPage);

        string[] compiledPages = webAssembly.GetTypes()
            .Where(type => razorPage.IsAssignableFrom(type))
            .Select(type => type.FullName ?? type.Name)
            .ToArray();

        Assert.Empty(compiledPages);
    }
}