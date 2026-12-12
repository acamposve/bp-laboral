using Bplaboral.Application.Authorization;
using Bplaboral.Application.Catalogs;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// R-83 (owner-approved): administration of the shared reference catalogs of tenant <c>83</c>.
/// </summary>
/// <remarks>
/// <para>
/// This is the narrow, audited exception to the A-003/D-06 fail-closed rule, and it is deliberately
/// small: only these five commands are exempted from the reference-tenant write guard, only for the
/// approved reference tenant, and only for a principal that holds the platform-administrator role.
/// Tenants <c>0</c> and <c>1</c> stay read-only in every case, and no other <c>/api/v1</c> write
/// becomes reachable from a reference tenant.
/// </para>
/// <para>
/// The tenant is a server constant: no request model accepts a tenant identifier, so a client
/// cannot redirect this surface at a customer tenant. Every action names an explicit
/// <c>ReferenceData.*</c> policy (both <c>PlatformAdminOnly</c>) and every mutation requires
/// <c>X-CSRF-TOKEN</c>. The service behind it validates the name, the catalog type and the
/// uniqueness, and records the change.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/reference-data")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1ReferenceDataController : ControllerBase
{
    /// <summary>
    /// The reference tenant that owns the shared catalogs (A-003, R-83). Fixed here, never supplied
    /// by the client.
    /// </summary>
    internal const long ReferenceTenantId = 83;

    private readonly IServiceProvider services;

    public ApiV1ReferenceDataController(IServiceProvider services)
    {
        this.services = services;
    }

    /// <summary>
    /// The catalog types the platform administers, so the SPA never has to hard-code the list
    /// (which would let the client and the server disagree, and would make the first record
    /// impossible to create while the catalog is still empty). The names are the enum values the
    /// write endpoints accept; the Spanish labels stay a presentation concern of the client.
    /// </summary>
    [HttpGet("types")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataRead)]
    [ProducesResponseType(typeof(ApiReferenceCatalogTypes), StatusCodes.Status200OK)]
    public ActionResult<ApiReferenceCatalogTypes> Types()
    {
        string[] types = Enum.GetValues<CatalogType>().Select(value => value.ToString()).ToArray();
        return this.Ok(new ApiReferenceCatalogTypes(types));
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataRead)]
    [ProducesResponseType(typeof(ApiReferenceCatalogList), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiReferenceCatalogList>> List(
        [FromQuery] string? type,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null) return this.ServiceUnavailable();

        CatalogType? catalogType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!TryParseCatalogType(type, out CatalogType parsed)) return this.InvalidType();
            catalogType = parsed;
        }

        IReadOnlyList<ReferenceCatalogItemView> items = await service.ListAsync(
            ReferenceTenantId,
            catalogType,
            cancellationToken);

        return this.Ok(new ApiReferenceCatalogList(items.Select(ToView).ToArray()));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiReferenceCatalogItemView), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiReferenceCatalogItemView>> Create(
        [FromBody] ApiReferenceCatalogCreateRequest request,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryParseCatalogType(request.CatalogType, out CatalogType catalogType)) return this.InvalidType();

        ReferenceCatalogResult result = await service.CreateAsync(
            ReferenceTenantId,
            catalogType,
            request.Name,
            request.IsShared,
            cancellationToken);

        return result.Outcome == ReferenceCatalogOutcome.Success && result.Item is not null
            ? this.Created($"/api/v1/reference-data/{result.Item.Id}", ToView(result.Item))
            : this.Answer(result.Outcome);
    }

    [HttpPatch("{itemId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiReferenceCatalogItemView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiReferenceCatalogItemView>> Rename(
        long itemId,
        [FromBody] ApiReferenceCatalogRenameRequest request,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null) return this.ServiceUnavailable();

        ReferenceCatalogResult result = await service.RenameAsync(itemId, request.Name, cancellationToken);
        return result.Outcome == ReferenceCatalogOutcome.Success && result.Item is not null
            ? this.Ok(ToView(result.Item))
            : this.Answer(result.Outcome);
    }

    [HttpPost("{itemId:long}/activate")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiReferenceCatalogItemView), StatusCodes.Status200OK)]
    public Task<ActionResult<ApiReferenceCatalogItemView>> Activate(long itemId, CancellationToken cancellationToken)
    {
        return this.ToggleAsync(itemId, activate: true, cancellationToken);
    }

    [HttpPost("{itemId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.ReferenceDataManage)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiReferenceCatalogItemView), StatusCodes.Status200OK)]
    public Task<ActionResult<ApiReferenceCatalogItemView>> Deactivate(long itemId, CancellationToken cancellationToken)
    {
        return this.ToggleAsync(itemId, activate: false, cancellationToken);
    }

    private async Task<ActionResult<ApiReferenceCatalogItemView>> ToggleAsync(
        long itemId,
        bool activate,
        CancellationToken cancellationToken)
    {
        IReferenceCatalogAdminService? service = this.services.GetService<IReferenceCatalogAdminService>();
        if (service is null) return this.ServiceUnavailable();

        ReferenceCatalogResult result = activate
            ? await service.ActivateAsync(itemId, cancellationToken)
            : await service.DeactivateAsync(itemId, cancellationToken);

        return result.Outcome == ReferenceCatalogOutcome.Success && result.Item is not null
            ? this.Ok(ToView(result.Item))
            : this.Answer(result.Outcome);
    }

    private static ApiReferenceCatalogItemView ToView(ReferenceCatalogItemView item) => new(
        item.Id,
        item.CatalogType.ToString(),
        item.Name,
        item.IsShared,
        item.IsActive);

    /// <summary>Catalog names are the server's enum values, so the client cannot invent a type.</summary>
    private static bool TryParseCatalogType(string? value, out CatalogType catalogType)
    {
        return Enum.TryParse(value, ignoreCase: true, out catalogType)
            && Enum.IsDefined(catalogType);
    }

    private ObjectResult Answer(ReferenceCatalogOutcome outcome)
    {
        return outcome switch
        {
            ReferenceCatalogOutcome.Duplicate => this.Problem(
                StatusCodes.Status409Conflict,
                "Registro duplicado",
                "Ya existe un registro con ese nombre y tipo en el catálogo compartido.",
                "reference_catalog_duplicate"),
            ReferenceCatalogOutcome.NotFound => this.Problem(
                StatusCodes.Status404NotFound,
                "Registro no encontrado",
                "El identificador no corresponde a un registro del catálogo compartido.",
                "reference_catalog_not_found"),
            ReferenceCatalogOutcome.NotAdministrator => this.Problem(
                StatusCodes.Status403Forbidden,
                "Sin permiso",
                "Esta operación requiere el rol de administrador de plataforma.",
                "reference_catalog_forbidden"),
            ReferenceCatalogOutcome.InvalidName => this.Problem(
                StatusCodes.Status400BadRequest,
                "Nombre no válido",
                "El nombre no puede estar vacío ni exceder la longitud permitida.",
                "reference_catalog_invalid_name"),
            ReferenceCatalogOutcome.InvalidShared => this.Problem(
                StatusCodes.Status400BadRequest,
                "Compartición no válida",
                "El indicador de compartición no es válido para este tipo de catálogo.",
                "reference_catalog_invalid_shared"),
            ReferenceCatalogOutcome.InvalidType => this.InvalidType(),
            ReferenceCatalogOutcome.InvalidTenant => this.InvalidType(),
            _ => this.ServiceUnavailable(),
        };
    }

    private ObjectResult InvalidType() =>
        this.Problem(
            StatusCodes.Status400BadRequest,
            "Tipo de catálogo no válido",
            "El tipo de catálogo no es uno de los que administra la plataforma.",
            "reference_catalog_invalid_type");

    private ObjectResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private ObjectResult Problem(int status, string title, string detail, string code)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
        };
        problem.Extensions["code"] = code;
        return this.StatusCode(status, problem);
    }
}