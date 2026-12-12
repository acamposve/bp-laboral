using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Identity;
using Bplaboral.Web.Models;
using Bplaboral.Web.Security;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Login, logout and 30-day trial registration. Failure messages are deliberately generic and
/// never include account existence, lockout state, hash details or exception text.
/// </summary>
[Route("cuenta")]
public sealed class AccountController : Controller
{
    private const string GenericLoginError = "Correo o contraseña incorrectos, o la cuenta no está disponible.";
    private const string GenericRegistrationError = "No se pudo completar el registro.";

    // A-004/UI-6: the dashboard and the sign-in screen are React routes. The Razor sign-in page
    // is frozen and must not redirect back to the retired Razor dashboard.
    private const string DashboardScreen = "/app/panel";
    private const string SignInScreen = "/app/sesion";

    private readonly IServiceProvider services;

    public AccountController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("iniciar-sesion")]
    [AllowAnonymous]
    public IActionResult Login()
    {
        if (this.User.Identity?.IsAuthenticated == true)
        {
            return this.Redirect(DashboardScreen);
        }

        return this.View(new LoginViewModel());
    }

    [HttpPost("iniciar-sesion")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        IUserAuthenticationService? authentication = this.services.GetService<IUserAuthenticationService>();
        if (authentication is null)
        {
            this.ModelState.AddModelError(string.Empty, "El inicio de sesión no está disponible.");
            return this.View(model);
        }

        LoginResult result = await authentication.AuthenticateAsync(
            model.Email,
            model.Password,
            cancellationToken);
        if (result.Outcome != LoginOutcome.Success || result.User is null || result.Tenant is null)
        {
            this.ModelState.AddModelError(string.Empty, GenericLoginError);
            return this.View(model);
        }

        ClaimsPrincipal principal = UserClaimsFactory.Create(
            result.User,
            result.Tenant,
            DateTimeOffset.UtcNow);

        // SignInAsync issues a fresh authentication cookie/ticket; the new session_id claim
        // provides an explicit per-login identifier without a server-side session store.
        await this.HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        return this.Redirect(DashboardScreen);
    }

    [HttpPost("salir")]
    [Authorize(Policy = AuthorizationPolicies.Authenticated)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await this.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return this.Redirect(SignInScreen);
    }

    [HttpGet("registro")]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return this.View(new RegisterViewModel());
    }

    [HttpPost("registro")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        IRegistrationService? registration = this.services.GetService<IRegistrationService>();
        if (registration is null)
        {
            this.ModelState.AddModelError(string.Empty, GenericRegistrationError);
            return this.View(model);
        }

        RegistrationResult result = await registration.RegisterTrialAsync(
            model.Email,
            model.Password,
            cancellationToken);
        if (result.Outcome != RegistrationOutcome.Created)
        {
            this.ModelState.AddModelError(string.Empty, GenericRegistrationError);
            return this.View(model);
        }

        this.TempData["RegistrationMessage"] = "Cuenta de prueba creada. Inicie sesión.";
        return this.RedirectToAction(nameof(this.Login));
    }

    [HttpGet("acceso-denegado")]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return this.View();
    }

    [HttpGet("perfil")]
    [Authorize(Policy = AuthorizationPolicies.ProfileRead)]
    public IActionResult Profile()
    {
        return this.View(new ProfileViewModel
        {
            Email = this.User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            Role = this.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            TenantName = this.User.FindFirstValue("tenant_name") ?? string.Empty,
            TenantKind = this.User.FindFirstValue("tenant_kind") ?? string.Empty,
        });
    }
}