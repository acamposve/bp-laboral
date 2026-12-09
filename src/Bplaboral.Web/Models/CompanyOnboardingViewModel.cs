using System.ComponentModel.DataAnnotations;

using Bplaboral.Application.Companies;

namespace Bplaboral.Web.Models;

public sealed class CompanyOnboardingViewModel
{
    [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El nombre no puede superar 200 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, long.MaxValue, ErrorMessage = "Seleccione un sector.")]
    public long SectorId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Seleccione un producto o servicio.")]
    public long ProductServiceId { get; set; }

    public IReadOnlyList<CatalogOption> Sectors { get; set; } = [];

    public IReadOnlyList<CatalogOption> ProductServices { get; set; } = [];
}