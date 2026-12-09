using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Companies;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>Transactional onboarding for the authenticated customer tenant.</summary>
[Route("empresa")]
[Authorize(Policy = AuthorizationPolicies.CompaniesCreate)]
public sealed class CompanyController : Controller
{
    private readonly IServiceProvider services;

    public CompanyController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("onboarding")]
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

        long? userId = long.TryParse(
            this.User.FindFirstValue(ClaimTypes.NameIdentifier),
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out long parsedUserId)
            ? parsedUserId
            : null;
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
        return this.RedirectToAction("Index", "Home");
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