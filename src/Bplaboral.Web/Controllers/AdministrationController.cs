using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Application.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Slice 1 administration screens (T1-14): user list and reference-data list. Read-only
/// screens; mutations stay in the API controllers with their explicit policies.
/// </summary>
public sealed class AdministrationController : Controller
{
    private readonly IServiceProvider services;

    public AdministrationController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("administracion/usuarios")]
    [Authorize(Policy = AuthorizationPolicies.UsersRead)]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null)
        {
            return this.View("ServiceUnavailable");
        }

        return this.View(await service.ListAsync(cancellationToken));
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