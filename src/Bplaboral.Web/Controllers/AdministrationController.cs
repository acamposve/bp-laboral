using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Reference-data screen (T1-14): read-only list for the platform administrator. The user list
/// moved to the React administration screen in F6, and its mutations are the <c>/api/v1/users</c>
/// commands; reference-data administration stays here because its writes target the reference
/// tenant <c>83</c>, which the <c>/api/v1</c> write guard refuses by design (A-003/D-06).
/// </summary>
public sealed class AdministrationController : Controller
{
    private readonly IServiceProvider services;

    public AdministrationController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("admin/referencia")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataRead)]
    public async Task<IActionResult> ReferenceData(CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(await service.ListAsync(83, null, cancellationToken));
    }
}