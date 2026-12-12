using System.Globalization;
using System.Security.Claims;

using Bplaboral.Application.Authorization;
using Bplaboral.Application.Companies;
using Bplaboral.Application.Users;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Identity;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Company and account-administration surface of the SPA. Reads and writes share one projection
/// per resource, so a mutation answers with exactly what the matching <c>GET</c> returns. Every
/// action names an explicit policy, every write requires <c>X-CSRF-TOKEN</c>, and the tenant is
/// resolved from the authenticated principal — no request model accepts a tenant identifier.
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

    // ---------------------------------------------------------------- company

    /// <summary>Company profile with its sector/product lists and the declared salary scales.</summary>
    [HttpGet("company")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesRead)]
    [ProducesResponseType(typeof(ApiCompanyProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompanyProfileView>> Company(CancellationToken cancellationToken)
    {
        ICompanyProfileService? service = this.services.GetService<ICompanyProfileService>();
        if (service is null) return this.ServiceUnavailable();

        CompanyProfileView? profile = await service.GetAsync(cancellationToken);
        return profile is null ? this.CompanyNotFound() : this.Ok(ToView(profile));
    }

    /// <summary>Renames the company of the active tenant (T1-04) and answers with the profile.</summary>
    [HttpPut("company/name")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiCompanyProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompanyProfileView>> UpdateCompanyName(
        [FromBody] ApiUpdateCompanyNameRequest request,
        CancellationToken cancellationToken)
    {
        ICompanyProfileService? service = this.services.GetService<ICompanyProfileService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        CompanyProfileResult result = await service.UpdateNameAsync(actorUserId, request.Name, cancellationToken);
        if (result.Outcome != CompanyProfileOutcome.Success)
        {
            return this.CompanyProblem(result);
        }

        // The update is audited and normalizes the name, so the answer is the stored profile.
        CompanyProfileView? profile = await service.GetAsync(cancellationToken);
        return profile is null ? this.CompanyNotFound() : this.Ok(ToView(profile));
    }

    /// <summary>
    /// Replaces the whole salary scale of one category (T1-04). The bands travel as structured
    /// values; gap, overlap and salary validation stays on the server and a rejected scale never
    /// replaces the stored one.
    /// </summary>
    [HttpPut("company/scales/{category}")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiCompanyProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompanyProfileView>> ReplaceCompanyScale(
        ScaleCategory category,
        [FromBody] ApiReplaceScaleRequest request,
        CancellationToken cancellationToken)
    {
        ICompanyProfileService? service = this.services.GetService<ICompanyProfileService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        CompanyProfileResult result = await service.ReplaceScaleAsync(
            actorUserId,
            category,
            request.Bands.Select(band => new SalaryBand(band.FromPoints, band.ToPoints, band.MonthlySalary)).ToArray(),
            cancellationToken);
        if (result.Outcome != CompanyProfileOutcome.Success)
        {
            return this.CompanyProblem(result);
        }

        CompanyProfileView? profile = await service.GetAsync(cancellationToken);
        return profile is null ? this.CompanyNotFound() : this.Ok(ToView(profile));
    }

    // ---------------------------------------------------------------- onboarding

    /// <summary>
    /// T1-03: the closed sector/product options the onboarding screen may choose from. They come
    /// from the shared reference catalogs, so the form never hard-codes catalog data.
    /// </summary>
    [HttpGet("company/onboarding/options")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesCreate)]
    [ProducesResponseType(typeof(ApiOnboardingOptionsView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiOnboardingOptionsView>> OnboardingOptions(CancellationToken cancellationToken)
    {
        ICompanyOnboardingService? service = this.services.GetService<ICompanyOnboardingService>();
        if (service is null) return this.ServiceUnavailable();

        CompanyOnboardingOptions options = await service.GetOptionsAsync(cancellationToken);
        return this.Ok(new ApiOnboardingOptionsView(
            options.Sectors.Select(option => new ApiOnboardingOptionView(option.Id, option.Name)).ToArray(),
            options.ProductServices.Select(option => new ApiOnboardingOptionView(option.Id, option.Name)).ToArray()));
    }

    /// <summary>
    /// T1-03: creates the company of the active tenant in one transactional step and answers with
    /// the stored profile. A tenant that already has a company, a reference tenant and a foreign
    /// sector/product are rejected with a sanitized problem.
    /// </summary>
    [HttpPost("company/onboarding")]
    [Authorize(Policy = AuthorizationPolicies.CompaniesCreate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiCompanyProfileView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiCompanyProfileView>> OnboardCompany(
        [FromBody] ApiOnboardCompanyRequest request,
        CancellationToken cancellationToken)
    {
        ICompanyOnboardingService? onboarding = this.services.GetService<ICompanyOnboardingService>();
        ICompanyProfileService? profiles = this.services.GetService<ICompanyProfileService>();
        if (onboarding is null || profiles is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        CompanyOnboardingResult result = await onboarding.OnboardAsync(
            actorUserId,
            request.Name,
            request.SectorId,
            request.ProductServiceId,
            cancellationToken);
        if (result.Outcome != CompanyOnboardingOutcome.Created)
        {
            return this.OnboardingProblem(result.Outcome);
        }

        CompanyProfileView? profile = await profiles.GetAsync(cancellationToken);
        return profile is null ? this.CompanyNotFound() : this.Ok(ToView(profile));
    }

    // ---------------------------------------------------------------- users

    /// <summary>Users of the active tenant, for the administration screen.</summary>
    [HttpGet("users")]
    [Authorize(Policy = AuthorizationPolicies.UsersRead)]
    [ProducesResponseType(typeof(IReadOnlyList<ApiUserView>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApiUserView>>> Users(CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null) return this.ServiceUnavailable();

        IReadOnlyList<UserView> rows = await service.ListAsync(cancellationToken);
        return this.Ok(rows.Select(ToView).ToArray());
    }

    [HttpPost("users")]
    [Authorize(Policy = AuthorizationPolicies.UsersCreate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiUserView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiUserView>> CreateUser(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        UserAdministrationResult result = await service.CreateAsync(
            actorUserId,
            request.Email,
            request.Role,
            request.Password,
            cancellationToken);
        if (result.Outcome != UserAdministrationOutcome.Success || result.User is null)
        {
            return this.UserProblem(result.Outcome);
        }

        return this.Ok(ToView(result.User));
    }

    [HttpPut("users/{userId:long}")]
    [Authorize(Policy = AuthorizationPolicies.UsersUpdate)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiUserView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiUserView>> UpdateUser(
        long userId,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        UserAdministrationResult result = await service.UpdateAsync(
            actorUserId,
            userId,
            request.Email,
            request.Role,
            request.Status,
            request.NewPassword,
            cancellationToken);
        if (result.Outcome != UserAdministrationOutcome.Success || result.User is null)
        {
            return this.UserProblem(result.Outcome);
        }

        return this.Ok(ToView(result.User));
    }

    /// <summary>Deactivates a tenant user and answers with the stored row (status <c>Inactive</c>).</summary>
    [HttpPost("users/{userId:long}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.UsersDelete)]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(ApiUserView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiUserView>> DeactivateUser(long userId, CancellationToken cancellationToken)
    {
        IUserAdministrationService? service = this.services.GetService<IUserAdministrationService>();
        if (service is null) return this.ServiceUnavailable();
        if (!TryGetActorId(this.User, out long actorUserId)) return this.ActorProblem();

        UserAdministrationResult result = await service.DeactivateAsync(actorUserId, userId, cancellationToken);
        if (result.Outcome != UserAdministrationOutcome.Success)
        {
            return this.UserProblem(result.Outcome);
        }

        // The service reports the outcome, not the row: re-read the tenant list so the answer is
        // the persisted projection and a missing row is a 404 instead of an empty body.
        IReadOnlyList<UserView> rows = await service.ListAsync(cancellationToken);
        UserView? deactivated = rows.FirstOrDefault(candidate => candidate.Id == userId);
        return deactivated is null ? this.UserProblem(UserAdministrationOutcome.NotFound) : this.Ok(ToView(deactivated));
    }

    // ---------------------------------------------------------------- projections

    private static ApiCompanyProfileView ToView(CompanyProfileView profile) =>
        new(
            profile.CompanyId,
            profile.Name,
            profile.Sectors,
            profile.ProductServices,
            profile.Scales.Select(scale => new ApiSalaryScaleSummaryView(
                scale.Category.ToString(),
                scale.BandCount,
                scale.FromPoints,
                scale.ToPoints)).ToArray());

    private static ApiUserView ToView(UserView user) =>
        new(user.Id, user.Email, user.Role.ToString(), user.Status.ToString(), user.IsTrial, user.TrialEndsAtUtc);

    // ---------------------------------------------------------------- problems

    private static bool TryGetActorId(ClaimsPrincipal user, out long actorUserId)
    {
        return long.TryParse(
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out actorUserId);
    }

    private ObjectResult ActorProblem() =>
        this.Problem(
            StatusCodes.Status403Forbidden,
            "Actor no válido",
            "La sesión no identifica a un usuario válido para esta operación.",
            "invalid_actor");

    private ObjectResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private ObjectResult CompanyNotFound() =>
        this.Problem(
            StatusCodes.Status404NotFound,
            "Empresa no encontrada",
            "El tenant activo no tiene una empresa configurada.",
            "company_not_found");

    private ActionResult<ApiCompanyProfileView> CompanyProblem(CompanyProfileResult result) =>
        this.ProblemFor(
            result.Outcome switch
            {
                CompanyProfileOutcome.NotFound => (StatusCodes.Status404NotFound, "Empresa no encontrada", "El tenant activo no tiene una empresa configurada."),
                CompanyProfileOutcome.InvalidName => (StatusCodes.Status400BadRequest, "Nombre no válido", "El nombre de la empresa no es válido."),
                CompanyProfileOutcome.InvalidScale => (StatusCodes.Status400BadRequest, "Escala no válida", ScaleDetail(result.ScaleError)),
                CompanyProfileOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                CompanyProfileOutcome.UserNotInTenant => (StatusCodes.Status403Forbidden, "Usuario no válido", "El usuario no pertenece a la empresa del tenant activo."),
                CompanyProfileOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo actualizar la empresa."),
            },
            "company_" + (result.Outcome == CompanyProfileOutcome.InvalidScale && result.ScaleError is not null
                ? "invalid_scale_" + result.ScaleError.ToString()!.ToLowerInvariant()
                : result.Outcome.ToString().ToLowerInvariant()));

    /// <summary>
    /// T1-03 onboarding outcomes. The messages are constant text: no catalog id, name or exception
    /// detail reaches the client.
    /// </summary>
    private ActionResult<ApiCompanyProfileView> OnboardingProblem(CompanyOnboardingOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                CompanyOnboardingOutcome.AlreadyExists => (StatusCodes.Status409Conflict, "Empresa ya configurada", "El tenant activo ya tiene una empresa configurada."),
                CompanyOnboardingOutcome.InvalidName => (StatusCodes.Status400BadRequest, "Nombre no válido", "El nombre de la empresa no es válido."),
                CompanyOnboardingOutcome.InvalidSector => (StatusCodes.Status400BadRequest, "Sector no válido", "Seleccione un sector del catálogo compartido."),
                CompanyOnboardingOutcome.InvalidProductService => (StatusCodes.Status400BadRequest, "Producto no válido", "Seleccione un producto o servicio del catálogo compartido."),
                CompanyOnboardingOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                CompanyOnboardingOutcome.UserNotInTenant => (StatusCodes.Status403Forbidden, "Usuario no válido", "El usuario no pertenece a la empresa del tenant activo."),
                CompanyOnboardingOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo configurar la empresa."),
            },
            "onboarding_" + outcome.ToString().ToLowerInvariant());

    private ActionResult<ApiUserView> UserProblem(UserAdministrationOutcome outcome) =>
        this.ProblemFor(
            outcome switch
            {
                UserAdministrationOutcome.NotFound => (StatusCodes.Status404NotFound, "Usuario no encontrado", "El usuario no existe en el tenant activo."),
                UserAdministrationOutcome.UserNotInTenant => (StatusCodes.Status404NotFound, "Usuario no encontrado", "El usuario no existe en el tenant activo."),
                UserAdministrationOutcome.Forbidden => (StatusCodes.Status403Forbidden, "Operación no permitida", "La operación no está permitida para este usuario."),
                UserAdministrationOutcome.InvalidEmail => (StatusCodes.Status400BadRequest, "Correo no válido", "El correo indicado no es válido."),
                UserAdministrationOutcome.WeakPassword => (StatusCodes.Status400BadRequest, "Contraseña no válida", "La contraseña no cumple la política mínima."),
                UserAdministrationOutcome.InvalidRole => (StatusCodes.Status400BadRequest, "Rol no válido", "El rol indicado no es válido para el tenant."),
                UserAdministrationOutcome.DuplicateEmail => (StatusCodes.Status409Conflict, "Correo duplicado", "Ya existe un usuario con ese correo."),
                UserAdministrationOutcome.LastAdministrator => (StatusCodes.Status409Conflict, "Último administrador", "El tenant debe conservar al menos un administrador activo."),
                UserAdministrationOutcome.ReferenceTenant => (StatusCodes.Status403Forbidden, "Tenant de referencia", "El tenant activo es de referencia y no admite escrituras."),
                UserAdministrationOutcome.NotAuthenticated => (StatusCodes.Status401Unauthorized, "No autenticado", "La operación requiere una sesión válida."),
                _ => (StatusCodes.Status400BadRequest, "Operación rechazada", "No se pudo completar la operación."),
            },
            "user_" + outcome.ToString().ToLowerInvariant());

    /// <summary>Server-side scale validation messages (T1-04); constant text, never user input.</summary>
    private static string ScaleDetail(ScaleValidationError? error) =>
        error switch
        {
            ScaleValidationError.Empty => "La escala debe tener al menos una banda.",
            ScaleValidationError.InvalidRange => "Una banda tiene un rango de puntos inválido.",
            ScaleValidationError.InvalidSalary => "El salario de una banda debe ser positivo.",
            ScaleValidationError.Overlap => "Las bandas se solapan.",
            ScaleValidationError.Gap => "Hay un hueco entre bandas: deben comenzar en 0 y ser contiguas.",
            _ => "La escala indicada no es válida.",
        };

    private ObjectResult ProblemFor((int Status, string Title, string Detail) problem, string code) =>
        this.Problem(problem.Status, problem.Title, problem.Detail, code);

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