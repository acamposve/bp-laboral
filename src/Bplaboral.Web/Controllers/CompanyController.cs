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

    [HttpGet("perfil")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesRead)]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        ICompanyProfileService? profileService = this.services.GetService<ICompanyProfileService>();
        if (profileService is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        CompanyProfileView? profile = await profileService.GetAsync(cancellationToken);
        if (profile is null)
        {
            return this.NotFound();
        }

        return this.View(new CompanyProfileViewModel
        {
            Name = profile.Name,
            Sectors = profile.Sectors,
            ProductServices = profile.ProductServices,
            Scales = profile.Scales,
        });
    }

    [HttpPost("perfil")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(CompanyProfileViewModel model, CancellationToken cancellationToken)
    {
        ICompanyProfileService? profileService = this.services.GetService<ICompanyProfileService>();
        if (profileService is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        long? userId = this.CurrentUserId();
        if (userId is null)
        {
            return this.Forbid();
        }

        CompanyProfileResult result = await profileService.UpdateNameAsync(userId.Value, model.Name, cancellationToken);
        if (result.Outcome != CompanyProfileOutcome.Success)
        {
            this.ModelState.AddModelError(string.Empty, MessageFor(result));
            return this.View(model);
        }

        this.TempData["ProfileMessage"] = "Perfil actualizado.";
        return this.RedirectToAction(nameof(this.Profile));
    }

    [HttpGet("escalas")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesRead)]
    public async Task<IActionResult> Scales(CancellationToken cancellationToken)
    {
        ICompanyProfileService? profileService = this.services.GetService<ICompanyProfileService>();
        if (profileService is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        CompanyProfileView? profile = await profileService.GetAsync(cancellationToken);
        if (profile is null)
        {
            return this.NotFound();
        }

        return this.View(profile.Scales);
    }

    [HttpPost("escalas/{category}")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesUpdate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Scales(
        ScaleCategory category,
        CompanyScaleFormModel model,
        CancellationToken cancellationToken)
    {
        ICompanyProfileService? profileService = this.services.GetService<ICompanyProfileService>();
        if (profileService is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!this.ModelState.IsValid)
        {
            return this.BadRequest("Bands are required.");
        }

        if (!TryParseBands(model.Bands, out List<SalaryBand> bands))
        {
            this.ModelState.AddModelError(nameof(model.Bands), "Formato esperado: desde-hasta;salario, una banda por línea.");
            return this.BadRequest("Invalid bands.");
        }

        long? userId = this.CurrentUserId();
        if (userId is null)
        {
            return this.Forbid();
        }

        CompanyProfileResult result = await profileService.ReplaceScaleAsync(userId.Value, category, bands, cancellationToken);
        if (result.Outcome != CompanyProfileOutcome.Success)
        {
            this.ModelState.AddModelError(string.Empty, MessageFor(result));
            return this.BadRequest(MessageFor(result));
        }

        this.TempData["ProfileMessage"] = "Escala actualizada.";
        return this.RedirectToAction(nameof(this.Scales));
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

    private static bool TryParseBands(string text, out List<SalaryBand> bands)
    {
        bands = [];
        foreach (string line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] rangeAndSalary = line.Split(';', 2, StringSplitOptions.TrimEntries);
            if (rangeAndSalary.Length != 2)
            {
                return false;
            }

            string[] range = rangeAndSalary[0].Split('-', 2, StringSplitOptions.TrimEntries);
            if (range.Length != 2
                || !int.TryParse(range[0], NumberStyles.None, CultureInfo.InvariantCulture, out int from)
                || !int.TryParse(range[1], NumberStyles.None, CultureInfo.InvariantCulture, out int to)
                || !decimal.TryParse(rangeAndSalary[1], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal salary))
            {
                return false;
            }

            bands.Add(new SalaryBand(from, to, salary));
        }

        return bands.Count > 0;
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

    private static string MessageFor(CompanyProfileResult result)
    {
        return result.Outcome switch
        {
            CompanyProfileOutcome.InvalidName => "El nombre de la empresa no es válido.",
            CompanyProfileOutcome.InvalidScale => result.ScaleError switch
            {
                ScaleValidationError.Empty => "La escala debe tener al menos una banda.",
                ScaleValidationError.InvalidRange => "Una banda tiene un rango inválido.",
                ScaleValidationError.InvalidSalary => "El salario debe ser positivo.",
                ScaleValidationError.Overlap => "Las bandas se solapan.",
                ScaleValidationError.Gap => "Hay un hueco entre bandas; deben comenzar en 0 y ser contiguas.",
                _ => "La escala no es válida.",
            },
            CompanyProfileOutcome.ReferenceTenant => "Esta operación no está disponible para la cuenta.",
            CompanyProfileOutcome.UserNotInTenant => "El usuario no pertenece a la empresa.",
            CompanyProfileOutcome.NotFound => "La empresa no está configurada.",
            _ => "No se pudo actualizar la empresa.",
        };
    }
}