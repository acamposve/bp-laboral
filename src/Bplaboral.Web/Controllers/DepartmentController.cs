using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Departments;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Department scope API. Reads return only the current user's explicit grants; mutations are
/// explicitly policied and antiforgery-protected.
/// </summary>
[ApiController]
[Route("api/departments")]
public sealed class DepartmentController : ControllerBase
{
    private readonly IServiceProvider services;

    public DepartmentController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("visible")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsRead)]
    public async Task<IActionResult> Visible(CancellationToken cancellationToken)
    {
        IDepartmentScopeService? service = this.services.GetService<IDepartmentScopeService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        IReadOnlyList<DepartmentView> rows = await service.GetVisibleAsync(cancellationToken);
        return this.Ok(rows);
    }

    [HttpPost("{departmentId:long}/access/{userId:long}")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(long departmentId, long userId, CancellationToken cancellationToken)
    {
        return await this.MutateAsync(
            (service, actorId) => service.GrantAsync(actorId, userId, departmentId, cancellationToken),
            cancellationToken);
    }

    [HttpDelete("{departmentId:long}/access/{userId:long}")]
    [Authorize(Policy = AuthorizationPolicies.DepartmentsManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(long departmentId, long userId, CancellationToken cancellationToken)
    {
        return await this.MutateAsync(
            (service, actorId) => service.RevokeAsync(actorId, userId, departmentId, cancellationToken),
            cancellationToken);
    }

    private async Task<IActionResult> MutateAsync(
        Func<IDepartmentScopeService, long, Task<DepartmentScopeResult>> mutation,
        CancellationToken cancellationToken)
    {
        IDepartmentScopeService? service = this.services.GetService<IDepartmentScopeService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long parsed)
            ? parsed
            : null;
        if (actorId is null)
        {
            return this.Forbid();
        }

        DepartmentScopeResult result = await mutation(service, actorId.Value);
        return result.Outcome switch
        {
            DepartmentScopeOutcome.Success => this.NoContent(),
            DepartmentScopeOutcome.AlreadyExists => this.Conflict(),
            DepartmentScopeOutcome.NotFound => this.NotFound(),
            DepartmentScopeOutcome.DepartmentNotFound => this.NotFound(),
            DepartmentScopeOutcome.UserNotInTenant => this.NotFound(),
            DepartmentScopeOutcome.ReferenceTenant => this.Forbid(),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }
}