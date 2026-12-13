using Bplaboral.Application.Authorization;
using Bplaboral.Application.Exports;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// T3-15 / G-06 B: CSV downloads. They are POST actions with antiforgery, explicit read policies
/// and server-resolved tenant/actor, so there is no guessable anonymous download URL. The response
/// is streamed to the client and one append-only audit row is written before the first byte.
/// </summary>
[ApiController]
[Route("api/v1/exports")]
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
public sealed class ApiV1ExportsController : ControllerBase
{
    private readonly IServiceProvider services;

    public ApiV1ExportsController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpPost("results/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.ResultsRead)]
    [ValidateAntiForgeryToken]
    [Produces("text/csv")]
    public async Task<IActionResult> Results(long periodId, CancellationToken cancellationToken)
    {
        IExportService? service = this.services.GetService<IExportService>();
        if (service is null) return this.ServiceUnavailable();

        ExportResult result = await service.ResultsAsync(periodId, cancellationToken);
        if (result.Outcome != ExportOutcome.Success || result.Table is null)
        {
            return this.ExportProblem(result.Outcome);
        }

        await WriteCsvAsync(this.Response, result.Table, cancellationToken);
        return new EmptyResult();
    }

    [HttpPost("payroll/{periodId:long}")]
    [Authorize(Policy = AuthorizationPolicies.PayrollRead)]
    [ValidateAntiForgeryToken]
    [Produces("text/csv")]
    public async Task<IActionResult> Payroll(long periodId, CancellationToken cancellationToken)
    {
        IExportService? service = this.services.GetService<IExportService>();
        if (service is null) return this.ServiceUnavailable();

        ExportResult result = await service.PayrollAsync(periodId, cancellationToken);
        if (result.Outcome != ExportOutcome.Success || result.Table is null)
        {
            return this.ExportProblem(result.Outcome);
        }

        await WriteCsvAsync(this.Response, result.Table, cancellationToken);
        return new EmptyResult();
    }

    private static async Task WriteCsvAsync(
        HttpResponse response,
        ExportTable table,
        CancellationToken cancellationToken)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/csv; charset=utf-8";
        response.Headers.ContentDisposition = $"attachment; filename=\"{table.FileName}\"";
        response.Headers.CacheControl = "no-store";
        await CsvExportWriter.WriteAsync(response.Body, table, cancellationToken);
    }

    private ObjectResult ExportProblem(ExportOutcome outcome) =>
        outcome switch
        {
            ExportOutcome.NotAuthenticated => this.Problem(
                StatusCodes.Status401Unauthorized,
                "No autenticado",
                "La exportación requiere una sesión válida.",
                "export_not_authenticated"),
            ExportOutcome.ReferenceTenant => this.Problem(
                StatusCodes.Status403Forbidden,
                "Tenant de referencia",
                "El tenant activo es de referencia y no admite exportaciones.",
                "export_reference_tenant"),
            ExportOutcome.PeriodNotFound => this.Problem(
                StatusCodes.Status404NotFound,
                "Periodo no encontrado",
                "El periodo no existe en el tenant activo o no es de nómina.",
                "export_period_not_found"),
            _ => this.Problem(
                StatusCodes.Status400BadRequest,
                "Exportación rechazada",
                "No se pudo generar la exportación.",
                "export_rejected"),
        };

    private ObjectResult ServiceUnavailable() =>
        this.StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Servicio no disponible",
                Detail = "La persistencia no está configurada.",
                Extensions = { ["code"] = "service_unavailable" },
            });

    private ObjectResult Problem(int status, string title, string detail, string code) =>
        this.StatusCode(
            status,
            new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Extensions = { ["code"] = code },
            });
}