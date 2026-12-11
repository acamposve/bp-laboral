using Bplaboral.Application.Authorization;
using Bplaboral.Application.Benefits;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>
/// BEN-7/BEN-8: platform-admin staged import of synthetic legacy benefit CSV fixtures.
/// Orphan rows are quarantined (BEN-7); old-model rows are archived, never activated (BEN-8).
/// </summary>
[Authorize(Policy = AuthorizationPolicies.PlatformManage)]
public sealed class BenefitsImportController : Controller
{
    private readonly IServiceProvider services;

    public BenefitsImportController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("admin/importacion-beneficios")]
    public IActionResult Index()
    {
        return this.View();
    }

    [HttpPost("admin/importacion-beneficios")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            this.TempData["BenefitsImportMessage"] = "Seleccione un archivo CSV.";
            return this.View(nameof(this.Index));
        }

        IBenefitsImportService? service = this.services.GetService<IBenefitsImportService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        await using Stream stream = file.OpenReadStream();
        BenefitsImportResult result = await service.ImportAsync(stream, cancellationToken);
        this.TempData["BenefitsImportMessage"] = result.Outcome switch
        {
            BenefitsImportOutcome.Success => $"Importación completada: {result.Report!.StagedRows} en staging, {result.Report.ArchivedRows} archivadas (modelo antiguo), {result.Report.QuarantinedRows} en cuarentena.",
            BenefitsImportOutcome.EmptyInput => "El archivo está vacío.",
            BenefitsImportOutcome.InvalidHeader => "El encabezado del CSV no coincide con el formato esperado.",
            _ => "No se pudo procesar el archivo.",
        };
        return this.View(nameof(this.Index));
    }
}