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
using Microsoft.AspNetCore.RateLimiting;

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

        return this.Ok(ApiV1SessionController.BuildSession(this.HttpContext, this.antiforgery));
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
}