using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Domain.Tenancy;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Platform-admin reference catalog administration. Customer tenants cannot address these
/// endpoints; shared rows are limited to tenant 83 and internal rows to 0/1.
/// </summary>
[ApiController]
[Route("api/admin/reference-catalogs")]
public sealed class ReferenceCatalogAdminController : ControllerBase
{
    private readonly IServiceProvider services;

    public ReferenceCatalogAdminController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("{referenceTenantId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataRead)]
    public async Task<IActionResult> List(
        long referenceTenantId,
        CatalogType? type,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.ListAsync(referenceTenantId, type, cancellationToken));
    }

    [HttpPost("{referenceTenantId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        long referenceTenantId,
        [FromForm] Models.CreateReferenceCatalogItemRequest request,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        ReferenceCatalogResult result = await service.CreateAsync(
            referenceTenantId,
            request.CatalogType,
            request.Name,
            request.IsShared,
            cancellationToken);
        return result.Outcome == ReferenceCatalogOutcome.Success
            ? this.Created($"/api/admin/reference-catalogs/{referenceTenantId}", result.Item)
            : this.MapFailure(result);
    }

    [HttpPut("{itemId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(
        long itemId,
        [FromForm] Models.RenameReferenceCatalogItemRequest request,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        ReferenceCatalogResult result = await service.RenameAsync(itemId, request.Name, cancellationToken);
        return result.Outcome == ReferenceCatalogOutcome.Success
            ? this.Ok(result.Item)
            : this.MapFailure(result);
    }

    [HttpPost("{itemId:long}/activate")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(long itemId, CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        ReferenceCatalogResult result = await service.ActivateAsync(itemId, cancellationToken);
        return result.Outcome == ReferenceCatalogOutcome.Success
            ? this.Ok(result.Item)
            : this.MapFailure(result);
    }

    [HttpDelete("{itemId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long itemId, CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        ReferenceCatalogResult result = await service.DeactivateAsync(itemId, cancellationToken);
        return result.Outcome == ReferenceCatalogOutcome.Success
            ? this.Ok(result.Item)
            : this.MapFailure(result);
    }

    private IActionResult MapFailure(ReferenceCatalogResult result)
    {
        return result.Outcome switch
        {
            ReferenceCatalogOutcome.NotAdministrator => this.Forbid(),
            ReferenceCatalogOutcome.NotFound => this.NotFound(),
            ReferenceCatalogOutcome.Duplicate => this.Conflict(),
            ReferenceCatalogOutcome.InvalidTenant
                or ReferenceCatalogOutcome.InvalidType
                or ReferenceCatalogOutcome.InvalidName
                or ReferenceCatalogOutcome.InvalidShared => this.BadRequest(result.Outcome.ToString()),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }
}