using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Identity;
using Bplaboral.Web.Models;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// R-ACC (owner-approved): the authenticated user's own profile and credential maintenance.
/// </summary>
/// <remarks>
/// <para>
/// Every action is scoped to the caller's own identity: no request model carries a user identifier,
/// so there is nothing to swap to edit somebody else. Both mutations require the current password
/// and <c>X-CSRF-TOKEN</c>; both rotate the security stamp, so other sessions are revoked, and the
/// successful response re-issues the current cookie so the person who made the change is not logged
/// out of the device they are using.
/// </para>
/// <para>
/// The reference-tenant write guard does not apply here on purpose: this is a personal, self-scoped
/// credential operation, and the only administrator of the shared catalogs lives in tenant
/// <c>83</c> — blocking it would leave that account unable to rotate its own password. The use case
/// still requires the current password and can only touch the caller.
/// </para>
/// </remarks>
[ApiController]
[Route("api/v1/account")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1AccountController : ControllerBase
{
    private readonly IServiceProvider services;
    private readonly IAntiforgery antiforgery;

    public ApiV1AccountController(IServiceProvider services, IAntiforgery antiforgery)
    {
        this.services = services;
        this.antiforgery = antiforgery;
    }

    [HttpGet("profile")]
    [Authorize(Policy = AuthorizationPolicies.ProfileRead)]
    [ProducesResponseType(typeof(ApiAccountProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiAccountProfileView>> Profile(CancellationToken cancellationToken)
    {
        IAccountProfileService? service = this.services.GetService<IAccountProfileService>();
        if (service is null) return this.ServiceUnavailable();

        AccountProfileResult result = await service.GetAsync(cancellationToken);
        return result.Outcome switch
        {
            AccountProfileOutcome.Success when result.Profile is not null => this.Ok(ToView(result.Profile)),
            AccountProfileOutcome.NotFound => this.ProfileNotFound(),
            _ => this.ProfileNotFound(),
        };
    }

    [HttpPut("email")]
    [Authorize(Policy = AuthorizationPolicies.ProfileUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiAccountCredentialChanged), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiAccountCredentialChanged>> ChangeEmail(
        [FromBody] ApiAccountEmailRequest request,
        CancellationToken cancellationToken)
    {
        IAccountProfileService? service = this.services.GetService<IAccountProfileService>();
        if (service is null) return this.ServiceUnavailable();

        AccountProfileResult result = await service.ChangeEmailAsync(
            request.CurrentPassword,
            request.Email,
            cancellationToken);

        return await this.AnswerAsync(result);
    }

    [HttpPost("password")]
    [Authorize(Policy = AuthorizationPolicies.ProfileUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiAccountCredentialChanged), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiAccountCredentialChanged>> ChangePassword(
        [FromBody] ApiAccountPasswordRequest request,
        CancellationToken cancellationToken)
    {
        IAccountProfileService? service = this.services.GetService<IAccountProfileService>();
        if (service is null) return this.ServiceUnavailable();

        AccountProfileResult result = await service.ChangePasswordAsync(
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        return await this.AnswerAsync(result);
    }

    /// <summary>
    /// Maps the use case outcome onto the problem contract and, when the change succeeded, re-issues
    /// the session cookie with the rotated security stamp.
    /// </summary>
    private async Task<ActionResult<ApiAccountCredentialChanged>> AnswerAsync(AccountProfileResult result)
    {
        switch (result.Outcome)
        {
            case AccountProfileOutcome.Success when result.Profile is not null:
                break;
            case AccountProfileOutcome.InvalidCurrentPassword:
                return this.Problem(
                    StatusCodes.Status400BadRequest,
                    "Contraseña actual incorrecta",
                    "La contraseña actual no coincide: no se cambió nada.",
                    "invalid_current_password");
            case AccountProfileOutcome.WeakPassword:
                return this.Problem(
                    StatusCodes.Status400BadRequest,
                    "Contraseña nueva no válida",
                    "La contraseña nueva no cumple la política mínima de longitud y composición.",
                    "weak_password");
            case AccountProfileOutcome.SamePassword:
                return this.Problem(
                    StatusCodes.Status400BadRequest,
                    "Contraseña sin cambios",
                    "La contraseña nueva debe ser distinta de la actual.",
                    "same_password");
            case AccountProfileOutcome.InvalidEmail:
                return this.Problem(
                    StatusCodes.Status400BadRequest,
                    "Correo no válido",
                    "Escriba una dirección de correo válida, sin nombre visible ni espacios.",
                    "invalid_email");
            case AccountProfileOutcome.DuplicateEmail:
                return this.Problem(
                    StatusCodes.Status400BadRequest,
                    "Correo ya registrado",
                    "Esa dirección ya está asociada a otra cuenta.",
                    "duplicate_email");
            default:
                return this.ProfileNotFound();
        }

        AccountProfileView profile = result.Profile!;

        // The stamp rotated with the change, so the ticket in the browser is now stale. It is
        // replaced here for the device that made the change; every other device keeps the old stamp
        // and is rejected by SecurityStampValidator.
        if (result.User is not null && result.Tenant is not null)
        {
            // The change rotated the stamp. The validator caches the previous value for a short
            // window, so the fresh ticket would be compared against the stale one and rejected;
            // dropping the entry here is what lets the person who made the change stay signed in
            // on this device while every other device is revoked.
            SecurityStampValidator.Invalidate(
                this.HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
                result.User.Id);

            ClaimsPrincipal renewed = UserClaimsFactory.Create(result.User, result.Tenant, DateTimeOffset.UtcNow);
            await this.HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                renewed,
                new AuthenticationProperties { IsPersistent = false });

            // Same reason as sign-in: keep the request principal in step with the new ticket so the
            // rest of this request (and the antiforgery token below) sees the renewed identity.
            this.HttpContext.User = renewed;
        }

        string token = this.antiforgery.GetAndStoreTokens(this.HttpContext).RequestToken ?? string.Empty;
        return this.Ok(new ApiAccountCredentialChanged(ToView(profile), token));
    }

    private static ApiAccountProfileView ToView(AccountProfileView profile) => new(
        profile.UserId,
        profile.Email,
        profile.Role.ToString(),
        profile.Status.ToString(),
        profile.IsTrial,
        profile.TrialEndsAtUtc?.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        profile.TenantId,
        profile.TenantKind.ToString());

    private ObjectResult ProfileNotFound() =>
        this.Problem(
            StatusCodes.Status404NotFound,
            "Cuenta no disponible",
            "La sesión no corresponde a una cuenta activa.",
            "account_not_found");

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