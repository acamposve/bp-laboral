using System.Globalization;
using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Companies;
using Bplaboral.Domain.Companies;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Tenant-scoped company onboarding, profile and salary-scale assignment. All actions name an
/// explicit policy and the service derives the company from the authenticated tenant.
/// </summary>
[Route("empresa")]
public sealed class CompanyController : Controller
{
    // A-004/UI-6: the dashboard is the React route /app/panel; the Razor dashboard is retired.
    private const string DashboardScreen = "/app/panel";

    private readonly IServiceProvider services;

    public CompanyController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("onboarding")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesCreate)]
    public async Task<IActionResult> Onboarding(CancellationToken cancellationToken)
    {
        ICompanyOnboardingService? onboarding = this.services.GetService<ICompanyOnboardingService>();
        if (onboarding is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        CompanyOnboardingOptions options = await onboarding.GetOptionsAsync(cancellationToken);
        return this.View(new CompanyOnboardingViewModel
        {
            Sectors = options.Sectors,
            ProductServices = options.ProductServices,
        });
    }

    [HttpPost("onboarding")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesCreate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onboarding(
        CompanyOnboardingViewModel model,
        CancellationToken cancellationToken)
    {
        ICompanyOnboardingService? onboarding = this.services.GetService<ICompanyOnboardingService>();
        if (onboarding is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!this.ModelState.IsValid)
        {
            await this.PopulateOptionsAsync(onboarding, model, cancellationToken);
            return this.View(model);
        }

        long? userId = this.CurrentUserId();
        if (userId is null)
        {
            return this.Forbid();
        }

        CompanyOnboardingResult result = await onboarding.OnboardAsync(
            userId.Value,
            model.Name,
            model.SectorId,
            model.ProductServiceId,
            cancellationToken);
        if (result.Outcome != CompanyOnboardingOutcome.Created)
        {
            this.ModelState.AddModelError(string.Empty, MessageFor(result.Outcome));
            await this.PopulateOptionsAsync(onboarding, model, cancellationToken);
            return this.View(model);
        }

        this.TempData["OnboardingMessage"] = "Empresa configurada correctamente.";
        return this.Redirect(DashboardScreen);
    }

    private async Task PopulateOptionsAsync(
        ICompanyOnboardingService onboarding,
        CompanyOnboardingViewModel model,
        CancellationToken cancellationToken)
    {
        CompanyOnboardingOptions options = await onboarding.GetOptionsAsync(cancellationToken);
        model.Sectors = options.Sectors;
        model.ProductServices = options.ProductServices;
    }

    private long? CurrentUserId()
    {
        return long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out long userId)
            ? userId
            : null;
    }

    private static string MessageFor(CompanyOnboardingOutcome outcome)
    {
        return outcome switch
        {
            CompanyOnboardingOutcome.AlreadyExists => "La empresa ya está configurada.",
            CompanyOnboardingOutcome.InvalidSector => "Seleccione un sector válido.",
            CompanyOnboardingOutcome.InvalidProductService => "Seleccione un producto o servicio válido.",
            CompanyOnboardingOutcome.InvalidName => "El nombre de la empresa no es válido.",
            CompanyOnboardingOutcome.ReferenceTenant => "Esta operación no está disponible para la cuenta.",
            CompanyOnboardingOutcome.UserNotInTenant => "El usuario no pertenece a la empresa.",
            _ => "No se pudo configurar la empresa.",
        };
    }

}