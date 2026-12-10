using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Tenant-scoped user administration API. Every action names an explicit policy; mutating
/// actions require antiforgery and never accept a tenant id from the client.
/// </summary>
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IServiceProvider services;

    public UsersController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.UsersRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        return service is null
            ? this.StatusCode(StatusCodes.Status503ServiceUnavailable)
            : this.Ok(await service.ListAsync(cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.UsersCreate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromForm] Models.CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        UserAdministrationResult result = await service.CreateAsync(
            actorId.Value,
            request.Email,
            request.Role,
            request.Password,
            cancellationToken);
        return result.Outcome == UserAdministrationOutcome.Success
            ? this.CreatedAtAction(nameof(this.List), result.User)
            : this.MapFailure(result);
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = AuthorizationPolicies.UsersUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        long id,
        [FromForm] Models.UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        UserAdministrationResult result = await service.UpdateAsync(
            actorId.Value,
            id,
            request.Email,
            request.Role,
            request.Status,
            request.NewPassword,
            cancellationToken);
        return result.Outcome == UserAdministrationOutcome.Success
            ? this.Ok(result.User)
            : this.MapFailure(result);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = AuthorizationPolicies.UsersDelete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        long? actorId = this.CurrentUserId();
        if (actorId is null)
        {
            return this.Forbid();
        }

        UserAdministrationResult result = await service.DeactivateAsync(actorId.Value, id, cancellationToken);
        return result.Outcome == UserAdministrationOutcome.Success
            ? this.NoContent()
            : this.MapFailure(result);
    }

    private long? CurrentUserId()
    {
        return long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long userId)
            ? userId
            : null;
    }

    private IActionResult MapFailure(UserAdministrationResult result)
    {
        return result.Outcome switch
        {
            UserAdministrationOutcome.NotFound => this.NotFound(),
            UserAdministrationOutcome.Forbidden => this.Forbid(),
            UserAdministrationOutcome.UserNotInTenant => this.NotFound(),
            UserAdministrationOutcome.DuplicateEmail => this.Conflict(),
            UserAdministrationOutcome.InvalidEmail
                or UserAdministrationOutcome.WeakPassword
                or UserAdministrationOutcome.InvalidRole => this.BadRequest(result.Outcome.ToString()),
            UserAdministrationOutcome.LastAdministrator => this.Conflict(),
            UserAdministrationOutcome.ReferenceTenant => this.Forbid(),
            _ => this.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }
}