using System.ComponentModel.DataAnnotations;

using Bplaboral.Application.Companies;

namespace Bplaboral.Web.Models;

public sealed class CompanyProfileViewModel
{
    [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El nombre no puede superar 200 caracteres.")]
    public string Name { get; set; } = string.Empty;

    public IReadOnlyList<string> Sectors { get; set; } = [];

    public IReadOnlyList<string> ProductServices { get; set; } = [];

    public IReadOnlyList<ScaleSummary> Scales { get; set; } = [];
}

public sealed class CompanyScaleFormModel
{
    [Required(ErrorMessage = "Indique al menos una banda.")]
    public string Bands { get; set; } = string.Empty;
}