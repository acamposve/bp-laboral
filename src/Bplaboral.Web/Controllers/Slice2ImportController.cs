using Bplaboral.Application.Authorization;
using Bplaboral.Application.Etl;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bplaboral.Web.Controllers;

/// <summary>T2-13 platform-admin import of synthetic Slice 2 CSV fixtures.</summary>
[Authorize(Policy = AuthorizationPolicies.PlatformManage)]
public sealed class Slice2ImportController : Controller
{
    private readonly IServiceProvider services;

    public Slice2ImportController(IServiceProvider services)
    {
        this.services = services;
    }

    [HttpGet("admin/importacion-slice2")]
    public IActionResult Index()
    {
        return this.View();
    }

    [HttpPost("admin/importacion-slice2")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            this.TempData["ImportMessage"] = "Seleccione un archivo CSV.";
            return this.View(nameof(this.Index));
        }

        ISlice2ImportService? service = this.services.GetService<ISlice2ImportService>();
        if (service is null)
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        await using Stream stream = file.OpenReadStream();
        Slice2ImportResult result = await service.ImportAsync(stream, cancellationToken);
        this.TempData["ImportMessage"] = result.Outcome == Slice2ImportOutcome.Success
            ? $"Importación completada: {result.Report!.AcceptedRows} aceptadas, {result.Report.QuarantinedRows} en cuarentena."
            : "No se pudo procesar el archivo.";
        return this.View(nameof(this.Index));
    }
}