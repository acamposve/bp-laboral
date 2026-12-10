using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Domain.Tenancy;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Read-only shared catalog API. There is deliberately no write action: customer flows must not
/// mutate tenant 83 catalogs.
/// </summary>
[ApiController]
[Route("api/catalogs/shared")]
[Authorize(Policy = AuthorizationPolicies.SharedCatalogRead)]
public sealed class SharedCatalogController : ControllerBase
{
    private readonly IServiceProvider services;

    public SharedCatalogController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CatalogType? type, CancellationToken cancellationToken)
    {
        ISharedCatalogService? service = this.services.GetService<ISharedCatalogService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.GetAsync(type, cancellationToken));
    }
}