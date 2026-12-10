using Bplaboral.Application.Jobs;
using Bplaboral.Application.Valuation;
using Bplaboral.Domain.Valuation;

namespace Bplaboral.Web.Models;

public sealed class ValuationFormViewModel
{
    public JobAdminView Job { get; set; } = null!;

    public IReadOnlyList<string> FactorNames { get; set; } = [];

    public Dictionary<string, string> Factors { get; set; } = new(StringComparer.Ordinal);

    public bool Acreditacion { get; set; }

    public JobValuationView? Latest { get; set; }
}

public sealed class SalaryBandPageViewModel
{
    public ValuationCategory Category { get; set; }

    public SalaryBandResult Result { get; set; } = new(SalaryBandOutcome.NotFound);
}