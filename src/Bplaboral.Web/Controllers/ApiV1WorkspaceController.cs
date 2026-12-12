using Bplaboral.Application.Authorization;
using Bplaboral.Application.Companies;
using Bplaboral.Application.Users;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// F5 read-only projections for the company and account-administration screens of the SPA. Each
/// action names an explicit read policy and delegates tenant scoping to the application layer: the
/// request never carries a tenant identifier.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1WorkspaceController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1WorkspaceController(IServiceProvider services)
    {
        this.services = services;
    }

    /// <summary>Company profile with its sector/product lists and the declared salary scales.</summary>
    [HttpGet("company")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesRead)]
    [ProducesResponseType(typeof(ApiCompanyProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompanyProfileView>> Company(CancellationToken cancellationToken)
    {
        ICompanyProfileService? service = this.services.GetService<ICompanyProfileService>();
        if (service is null) return this.ServiceUnavailable();

        CompanyProfileView? profile = await service.GetAsync(cancellationToken);
        if (profile is null)
        {
            return this.Problem(
                StatusCodes.Status404NotFound,
                "Empresa no encontrada",
                "El tenant activo no tiene una empresa configurada.",
                "company_not_found");
        }

        return this.Ok(new ApiCompanyProfileView(
            profile.CompanyId,
            profile.Name,
            profile.Sectors,
            profile.ProductServices,
            profile.Scales.Select(scale => new ApiSalaryScaleSummaryView(
                scale.Category.ToString(),
                scale.BandCount,
                scale.FromPoints,
                scale.ToPoints)).ToArray()));
    }

    /// <summary>Users of the active tenant, for the administration screen.</summary>
    [HttpGet("users")]
    [Authorize(Policy = AuthorizationPolicies.UsersRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiUserView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiUserView>>> Users(CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<UserView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(row => new ApiUserView(
            row.Id,
            row.Email,
            row.Role.ToString(),
            row.Status.ToString(),
            row.IsTrial,
            row.TrialEndsAtUtc)).ToArray());
    }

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