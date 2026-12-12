using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.Web.Models;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// JSON session contract for the React SPA. Cookies are HttpOnly; the antiforgery request
/// token is returned to the client and must be sent in X-CSRF-TOKEN on mutations.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class ApiV1AuthController : ControllerBase
{
    private readonly IServiceProvider services;
    private readonly IAntiforgery antiforgery;

    public ApiV1AuthController(IServiceProvider services, IAntiforgery antiforgery)
    {
        this.services = services;
        this.antiforgery = antiforgery;
    }

    [HttpGet("csrf")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiCsrfView), StatusCodes.Status200OK)]
    public IActionResult Csrf()
    {
        return this.Ok(new ApiCsrfView(this.antiforgery.GetAndStoreTokens(this.HttpContext).RequestToken ?? string.Empty));
    }

    [HttpPost("sign-in")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiSessionView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> SignIn([FromBody] ApiSignInRequest request, CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return this.ValidationProblem(this.ModelState);
        }

        IUserAuthenticationService? authentication = this.services.GetService<IUserAuthenticationService>();
        if (authentication is null)
        {
            return this.GenericUnauthorized();
        }

        LoginResult result = await authentication.AuthenticateAsync(request.Email, request.Password, cancellationToken);
        if (result.Outcome != LoginOutcome.Success || result.User is null || result.Tenant is null)
        {
            return this.GenericUnauthorized();
        }

        ClaimsPrincipal principal = UserClaimsFactory.Create(result.User, result.Tenant, DateTimeOffset.UtcNow);
        await this.HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        // SignInAsync issues the cookie but leaves the current request's principal untouched, so
        // the answer has to carry it explicitly: otherwise the body would describe the anonymous
        // caller (no identity, no tenant, no permissions) while the cookie was already correct.
        this.HttpContext.User = principal;

        return this.Ok(ApiV1SessionController.BuildSession(this.HttpContext, this.antiforgery));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiSessionView), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] ApiRegisterRequest request, CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return this.ValidationProblem(this.ModelState);
        }

        IRegistrationService? registration = this.services.GetService<IRegistrationService>();
        if (registration is null)
        {
            return this.ServiceUnavailable();
        }

        RegistrationResult result = await registration.RegisterTrialAsync(
            request.Email,
            request.Password,
            cancellationToken);

        if (result.Outcome != RegistrationOutcome.Created || result.User is null)
        {
            return result.Outcome switch
            {
                RegistrationOutcome.InvalidEmail => this.RegistrationProblem(
                    "Correo no válido",
                    "Escriba una dirección de correo válida, sin nombre visible ni espacios.",
                    "invalid_email"),
                RegistrationOutcome.WeakPassword => this.RegistrationProblem(
                    "Contraseña no válida",
                    "La contraseña no cumple la política mínima de longitud y composición.",
                    "weak_password"),
                _ => this.RegistrationProblem(
                    "Correo ya registrado",
                    "Ya existe una cuenta con esa dirección de correo.",
                    "duplicate_email"),
            };
        }

        // A trial registration is an anonymous, personal write: it is created for the user and the
        // session is issued immediately, exactly like sign-in, so the SPA has one flow.
        Tenant? tenant = await this.services.GetRequiredService<BplaboralDbContext>()
            .Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == result.User.TenantId, cancellationToken);
        if (tenant is null)
        {
            return this.ServiceUnavailable();
        }

        ClaimsPrincipal registered = UserClaimsFactory.Create(result.User, tenant, DateTimeOffset.UtcNow);
        await this.HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            registered,
            new AuthenticationProperties { IsPersistent = false });
        this.HttpContext.User = registered;

        return this.StatusCode(
            StatusCodes.Status201Created,
            ApiV1SessionController.BuildSession(this.HttpContext, this.antiforgery));
    }

    [HttpPost("sign-out")]
    [ProducesResponseType(typeof(ApiSignOutView), StatusCodes.Status200OK)]
    [Authorize(Policy = AuthorizationPolicies.Authenticated)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await this.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return this.Ok(new ApiSignOutView(this.antiforgery.GetAndStoreTokens(this.HttpContext).RequestToken ?? string.Empty));
    }

    private IActionResult GenericUnauthorized()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "No se pudo iniciar sesión",
            Detail = "Credenciales inválidas o cuenta no disponible.",
        };
        problem.Extensions["code"] = "invalid_credentials";
        return this.Unauthorized(problem);
    }

    private IActionResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private IActionResult RegistrationProblem(string title, string detail, string code) =>
        this.Problem(StatusCodes.Status400BadRequest, title, detail, code);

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