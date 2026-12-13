using System.ComponentModel.DataAnnotations;

using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Valuation;

namespace Bplaboral.Web.Models;

/// <summary>
/// F4 write contracts for <c>/api/v1</c>. Request models carry only input validation that can be
/// decided without a database; every business rule (tenant scope, derived factor, derived grade,
/// reference-tenant rejection, score computation) stays in <c>Bplaboral.Application</c> and
/// <c>Bplaboral.Domain</c>. No request model accepts a tenant identifier: the tenant is always
/// resolved from the authenticated principal.
/// </summary>
public sealed class ApiCreateDepartmentRequest
{
    [Required, MaxLength(Department.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required, EnumDataType(typeof(DepartmentCategory))]
    public DepartmentCategory Category { get; set; }
}

public sealed class ApiRenameRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
}

public sealed class ApiCreateJobRequest
{
    [Required]
    public long DepartmentId { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 1000)]
    public int? Score { get; set; }

    [MaxLength(50)]
    public string? Grade { get; set; }
}

public sealed class ApiUpdateJobRequest
{
    [MaxLength(200)]
    public string? Name { get; set; }

    [Range(0, 1000)]
    public int? Score { get; set; }

    [MaxLength(50)]
    public string? Grade { get; set; }
}

/// <summary>Ordered plain-text items for one description section (T2-07).</summary>
public sealed class ApiSaveDescriptionSectionRequest
{
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> Texts { get; set; } = [];
}

public sealed class ApiAssignParentRequest
{
    /// <summary>Reporting-line parent; <c>null</c> clears the relation.</summary>
    public long? ParentJobId { get; set; }
}

/// <summary>Detailed valuation: one nullable score per configured factor plus the acreditacion flag.</summary>
public sealed class ApiSaveDetailedValuationRequest
{
    [Required]
    public IReadOnlyDictionary<string, int?> Factors { get; set; } = new Dictionary<string, int?>(StringComparer.Ordinal);

    public bool Acreditacion { get; set; }
}

/// <summary>Direct-format valuation (D-02 direct provenance); the score is the server input.</summary>
public sealed class ApiSaveDirectValuationRequest
{
    [Range(0, 1000)]
    public int Score { get; set; }

    public bool Acreditacion { get; set; }
}

public sealed class ApiCreatePeriodRequest
{
    [Required]
    [EnumDataType(typeof(PeriodKind))]
    public PeriodKind Kind { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }
}

/// <summary>NOM-1/NOM-2: the factor is never sent by the client; the server derives it.</summary>
public sealed class ApiCreatePayrollEntryRequest
{
    [Required]
    public long PeriodId { get; set; }

    [Required]
    public long JobRoleId { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal BaseSalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal MonthlySalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal AnnualPackage { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal ForeignCurrencyMonthly { get; set; }

    [Range(0, 100)]
    public int? TenureYears { get; set; }
}

public sealed class ApiUpdatePayrollEntryRequest
{
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal BaseSalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal MonthlySalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal AnnualPackage { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal ForeignCurrencyMonthly { get; set; }

    [Range(0, 100)]
    public int? TenureYears { get; set; }
}

/// <summary>T4-01: organizational level used as the benefit matrix axis.</summary>
public sealed class ApiSaveBenefitLevelRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 999)]
    public int Order { get; set; }
}

/// <summary>T4-04: replaces the benefit's level assignment set atomically.</summary>
public sealed class ApiSetBenefitLevelsRequest
{
    [Required]
    public IReadOnlyList<long> LevelIds { get; set; } = [];
}

/// <summary>BEN-1…BEN-8: total and difference are derived server-side and never accepted.</summary>
public class ApiBenefitRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal Amount { get; set; }

    [Range(0, 1000000)]
    public int Headcount { get; set; }

    [Required, EnumDataType(typeof(BenefitFrequency))]
    public BenefitFrequency Frequency { get; set; }

    [Required, EnumDataType(typeof(BenefitKind))]
    public BenefitKind Kind { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal Budget { get; set; }
}

public sealed class ApiCreateBenefitRequest : ApiBenefitRequest
{
    [Required]
    public long PeriodId { get; set; }
}

public sealed class ApiObjectiveRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Weight { get; set; }

    [Required]
    public IReadOnlyList<string> TaskDescriptions { get; set; } = [];
}

public sealed class ApiCompetencyRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Weight { get; set; }
}

/// <summary>DES-1…DES-7: objectives and competencies are scored separately (no combined total).</summary>
public sealed class ApiCreatePerformanceEvaluationRequest
{
    [Required]
    public long PeriodId { get; set; }

    [Required]
    public long PayrollEntryId { get; set; }

    [Required]
    public IReadOnlyList<ApiObjectiveRequest> Objectives { get; set; } = [];

    [Required]
    public IReadOnlyList<ApiCompetencyRequest> Competencies { get; set; } = [];
}

/// <summary>H-04: legacy objective add/edit outside the initial creation command.</summary>
public sealed class ApiSaveObjectiveRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Weight { get; set; }
}

/// <summary>H-04: legacy task creation with the planned dates.</summary>
public sealed class ApiAddTaskRequest
{
    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }
}

/// <summary>
/// H-04: legacy task edit. Every text field is capped at the legacy varchar(255); the three
/// reviews are typed slots (sequence 1–3), never a column name.
/// </summary>
public sealed class ApiUpdateTaskRequest
{
    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    [Range(0, 100)]
    public int? AchievedPercent { get; set; }

    [MaxLength(255)]
    public string? EvaluatedOpinion { get; set; }

    [MaxLength(255)]
    public string? SupervisorOpinion { get; set; }

    [MaxLength(255)]
    public string? ImprovementPlan { get; set; }

    public IReadOnlyList<ApiTaskRevisionRequest> Revisions { get; set; } = [];
}

public sealed class ApiTaskRevisionRequest
{
    [Range(1, 3)]
    public int Sequence { get; set; }

    public DateOnly? ReviewDate { get; set; }

    [MaxLength(255)]
    public string? Comment { get; set; }
}

public sealed class ApiRateTaskRequest
{
    [Range(1, 5)]
    public int Quality { get; set; }
}

public sealed class ApiRateCompetencyRequest
{
    /// <summary>DES-5 option A: <c>rango</c> uses the same 1–5 scale as task quality.</summary>
    [Range(1, 5)]
    public int Rango { get; set; }
}

/// <summary>
/// BAN-4…BAN-7: explicit tenant/category salary-band parameters. The rates travel as fractions,
/// exactly the unit the read projection returns, so the SPA can round-trip a
/// <c>GET /api/v1/salary-bands/{category}</c> payload into this command without a conversion.
/// Percentages are a label the form renders; they are never a second computation.
/// </summary>
public sealed class ApiSaveSalaryBandParametersRequest
{
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal MinimumSalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal GrowthRate { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal ProgressionRate { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal AnnualMinimumSalary { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal AnnualGrowthRate { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal AnnualProgressionRate { get; set; }
}

/// <summary>
/// RES-5/RES-7: sales and budget are the only result inputs the tenant supplies; every difference
/// and ratio is derived on the server. Negative amounts are rejected by the use case.
/// </summary>
public sealed class ApiSaveResultInputsRequest
{
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal Sales { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal Budget { get; set; }
}

/// <summary>Result of a department mutation, using the same field names as the read projection.</summary>
public sealed record ApiDepartmentCommandView(long Id, string Name, string Category, bool IsActive);

/// <summary>Result of a job (cargo) mutation.</summary>
public sealed record ApiJobCommandView(
    long Id,
    long DepartmentId,
    string DepartmentName,
    string Name,
    string Category,
    int? Score,
    string? Grade,
    bool IsActive);

/// <summary>Result of a description mutation: the explicit draft/complete state (T2-07).</summary>
public sealed record ApiJobDescriptionCommandView(long JobId, string Status, int ItemCount);

/// <summary>Result of a reporting-line mutation.</summary>
public sealed record ApiJobHierarchyCommandView(long JobId, long? ParentJobId, string? ParentName);

/// <summary>
/// Result of a valuation mutation. <c>Score</c>, <c>Grade</c> and <c>GradeStatus</c> are the
/// server-derived values (D-02/D-03); the client never submits a grade.
/// </summary>
public sealed record ApiValuationCommandView(
    long ValuationId,
    long JobRoleId,
    int? Score,
    string? Grade,
    string Provenance,
    string GradeStatus,
    bool IsStale);