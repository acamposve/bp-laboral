using Bplaboral.Application.Authorization;
using Bplaboral.Application.Benefits;
using Bplaboral.Application.Content;
using Bplaboral.Application.Etl;
using Bplaboral.Web.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// Staged legacy imports as <c>/api/v1</c> commands. The pipelines are unchanged: staging tables,
/// explicit quarantine with reasons, deterministic idempotent replay by input checksum, and the
/// A-003/D-06 refusal to import into a reference/test tenant. The endpoint only carries the file
/// and returns the report the pipeline produced, so the SPA renders server numbers and never
/// derives a count.
/// </summary>
/// <remarks>
/// The imports write staged/quarantine rows only; merging staged rows into live tables stays a
/// separate authorized step, and no production data is read or written (G-EVID/cutover pending).
/// </remarks>
[ApiController]
[Route("api/v1/imports")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1ImportsController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1ImportsController(IServiceProvider services)
    {
        this.services = services;
    }

    // ---------------------------------------------------------------- slice 2

    /// <summary>
    /// T2-13: imports a synthetic Slice 2 CSV (departments, jobs, legacy valuations). Orphan or
    /// category-mismatched rows are quarantined with a reason, and replaying the same checksum is
    /// idempotent.
    /// </summary>
    [HttpPost("slice2")]
    [Authorize(Policy = AuthorizationPolicies.PlatformManage)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(UploadPolicy.DefaultMaxFileSizeBytes)]
    [ProducesResponseType(typeof(ApiImportReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiImportReportView>> ImportSlice2(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        ISlice2ImportService? service = this.services.GetService<ISlice2ImportService>();
        if (service is null) return this.ServiceUnavailable();
        if (file is null || file.Length == 0) return this.MissingFileProblem();

        await using Stream content = file.OpenReadStream();
        Slice2ImportResult result = await service.ImportAsync(content, cancellationToken);
        if (result.Outcome != Slice2ImportOutcome.Success || result.Report is null)
        {
            return this.ImportProblem("slice2", result.Outcome.ToString());
        }

        return this.Ok(ApiImportReports.Slice2(result.Report));
    }

    [HttpGet("slice2/{batchId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.PlatformManage)]
    [ProducesResponseType(typeof(ApiImportReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiImportReportView>> Slice2Report(Guid batchId, CancellationToken cancellationToken)
    {
        ISlice2ImportService? service = this.services.GetService<ISlice2ImportService>();
        if (service is null) return this.ServiceUnavailable();

        Slice2ImportReport? report = await service.GetReportAsync(batchId, cancellationToken);
        return report is null ? this.ReportNotFound() : this.Ok(ApiImportReports.Slice2(report));
    }

    // ---------------------------------------------------------------- benefits

    /// <summary>
    /// BEN-7/BEN-8: imports a synthetic legacy benefit CSV. Rows without a period reference are
    /// quarantined (BEN-7) and old-model rows are archived, never activated (BEN-8).
    /// </summary>
    [HttpPost("benefits")]
    [Authorize(Policy = AuthorizationPolicies.PlatformManage)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(UploadPolicy.DefaultMaxFileSizeBytes)]
    [ProducesResponseType(typeof(ApiImportReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiImportReportView>> ImportBenefits(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        IBenefitsImportService? service = this.services.GetService<IBenefitsImportService>();
        if (service is null) return this.ServiceUnavailable();
        if (file is null || file.Length == 0) return this.MissingFileProblem();

        await using Stream content = file.OpenReadStream();
        BenefitsImportResult result = await service.ImportAsync(content, cancellationToken);
        if (result.Outcome != BenefitsImportOutcome.Success || result.Report is null)
        {
            return this.ImportProblem("benefits", result.Outcome.ToString());
        }

        return this.Ok(ApiImportReports.Benefits(result.Report));
    }

    [HttpGet("benefits/{batchId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.PlatformManage)]
    [ProducesResponseType(typeof(ApiImportReportView), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiImportReportView>> BenefitsReport(Guid batchId, CancellationToken cancellationToken)
    {
        IBenefitsImportService? service = this.services.GetService<IBenefitsImportService>();
        if (service is null) return this.ServiceUnavailable();

        BenefitsImportReport? report = await service.GetReportAsync(batchId, cancellationToken);
        return report is null ? this.ReportNotFound() : this.Ok(ApiImportReports.Benefits(report));
    }

    // ---------------------------------------------------------------- problems

    private ObjectResult ServiceUnavailable() =>
        this.Problem(
            StatusCodes.Status503ServiceUnavailable,
            "Servicio no disponible",
            "La persistencia no está configurada.",
            "service_unavailable");

    private ObjectResult MissingFileProblem() =>
        this.Problem(
            StatusCodes.Status400BadRequest,
            "Archivo requerido",
            "Seleccione un archivo CSV con el formato esperado.",
            "import_file_required");

    private ObjectResult ReportNotFound() =>
        this.Problem(
            StatusCodes.Status404NotFound,
            "Lote no encontrado",
            "El lote de importación no existe en el tenant activo.",
            "import_batch_not_found");

    /// <summary>
    /// Input problems are reported with a stable code derived from the outcome, never with the
    /// exception text: the pipeline decides what counts as an empty, mis-encoded or mis-headed CSV.
    /// </summary>
    private ObjectResult ImportProblem(string kind, string outcome) =>
        this.Problem(
            StatusCodes.Status400BadRequest,
            "Importación rechazada",
            "El archivo no se pudo procesar con el formato esperado.",
            $"import_{kind}_{outcome.ToLowerInvariant()}");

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