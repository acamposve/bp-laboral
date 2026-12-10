using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Bplaboral.TestHarness.Synthetic;

/// <summary>Creates deterministic, synthetic-only scenario manifests for migration tests.</summary>
public static class SyntheticDatasetGenerator
{
    public const int Seed = 20260115;
    public const string Clock = "2026-01-15T12:00:00Z";

    private static readonly string[] ScenarioIds =
    [
        "FIX-AUTH",
        "FIX-CATALOGS",
        "FIX-CA1-ADMIN",
        "FIX-CA2-WORKSHOP",
        "FIX-EDGE-SCORE",
        "FIX-PAYROLL",
        "FIX-BANDS",
        "FIX-RESULTS",
        "FIX-BENEFITS",
        "FIX-PERFORMANCE",
        "FIX-ETL-DIRTY",
        "FIX-GOLDEN"
    ];

    private static readonly string[] PermissionColumnNames =
    [
        "p_setup",
        "p_usuarios",
        "p_departamentos_adm",
        "p_departamentos_taller",
        "p_cargos",
        "p_cargos_adm",
        "p_cargos_taller",
        "p_descripcion",
        "p_descripcion_adm",
        "p_descripcion_taller",
        "p_escalas",
        "p_valoracion",
        "p_valoracion_adm",
        "p_valoracion_taller",
        "p_matrices",
        "p_nomina",
        "p_jerarquizacion",
        "p_resultados",
        "p_beneficios",
        "p_tablas",
        "p_links",
        "p_glosario",
        "p_perfiles",
        "p_perfil_organizacion",
        "p_perfil_usuario",
        "p_view_links",
        "p_view_glosario",
        "p_departamentos",
        "p_documentos",
        "p_editarcompe"
    ];

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        // Fixtures must be byte-stable across platforms: always LF, never the host newline.
        NewLine = "\n",
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Permission columns represented by every generated user, without assigning policy.</summary>
    public static IReadOnlyList<string> PermissionColumns { get; } = Array.AsReadOnly(PermissionColumnNames);

    /// <summary>
    /// Generates all scenarios as stable JSON strings. No environment, clock, or external data is read.
    /// </summary>
    public static IReadOnlyDictionary<string, string> GenerateAll()
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string scenarioId in ScenarioIds)
        {
            JsonObject manifest = CreateManifest(scenarioId);
            files.Add($"{scenarioId}.json", JsonSerializer.Serialize(manifest, SerializerOptions) + "\n");
        }

        files.Add("etl/FIX-ETL-DIRTY/manifest.json", CreateEtlManifest());
        files.Add("etl/FIX-ETL-DIRTY/input.csv", CreateEtlInput());
        files.Add("etl/FIX-ETL-DIRTY/expected-report.json", CreateEtlExpectedReport());
        files.Add("golden/FIX-GOLDEN/GM-CA1-SCORE-001.json", CreateGoldenCase());
        return files;
    }

    /// <summary>Writes generated scenarios as UTF-8 without a BOM and with LF line endings.</summary>
    public static void WriteToDirectory(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        Directory.CreateDirectory(directory);

        string fullDirectory = Path.GetFullPath(directory);
        foreach ((string relativePath, string content) in GenerateAll())
        {
            string path = Path.Combine(fullDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content, Utf8WithoutBom);
        }
    }

    private static JsonObject CreateManifest(string scenarioId)
    {
        return new JsonObject
        {
            ["schema_version"] = "1.0",
            ["scenario_id"] = scenarioId,
            ["synthetic"] = true,
            ["contains_pii"] = false,
            ["contains_secrets"] = false,
            ["seed"] = Seed,
            ["clock"] = Clock,
            ["tenants"] = CreateTenants(),
            ["users"] = CreateUsers(),
            ["departments"] = CreateDepartments(),
            ["jobs"] = CreateJobs(),
            ["scales"] = CreateScales(scenarioId),
            ["valuations"] = CreateValuations(scenarioId),
            ["salary_bands"] = CreateSalaryBands(scenarioId),
            ["payroll"] = CreatePayroll(),
            ["benefits"] = CreateBenefits(),
            ["evaluations"] = CreateEvaluations(),
            ["results"] = CreateResults(scenarioId),
            ["expected"] = new JsonObject(),
            ["owner_approved"] = false,
            ["notes"] = new JsonArray("Synthetic-only fixture; no business rule or expected result is approved.")
        };
    }

    private static JsonArray CreateTenants()
    {
        JsonArray tenants = [];
        Add(tenants, new { TenantId = 9001, Kind = "Customer", DisplayName = "Empresa Sintética 9001", Active = true, Notes = "Synthetic customer tenant." });
        Add(tenants, new { TenantId = 9002, Kind = "Customer", DisplayName = "Empresa Sintética 9002", Active = true, Notes = "Synthetic isolation peer." });
        Add(tenants, new { TenantId = 83, Kind = "SharedCatalog", DisplayName = "Catálogo Compartido Sintético", Active = true, Notes = "Reserved shared-catalog sentinel; not a customer login." });
        Add(tenants, new { TenantId = 0, Kind = "Unassigned", DisplayName = "Datos No Asignados Sintéticos", Active = false, Notes = "Reserved quarantine sentinel." });
        return tenants;
    }

    private static JsonArray CreateUsers()
    {
        JsonArray users = [];
        Add(users, new
        {
            UserId = 1,
            TenantId = 9001,
            DisplayName = "Usuario Sintético 9001-001",
            EmailShape = "user-9001-001@fixture.invalid",
            Active = true,
            PermissionFlags = CreatePermissionFlags(grantUsers: true, departmentIds: "90011"),
            DepartmentScope = new[] { 90011 },
            Role = "Rol Sintético A"
        });
        Add(users, new
        {
            UserId = 2,
            TenantId = 9002,
            DisplayName = "Usuario Sintético 9002-001",
            EmailShape = "user-9002-001@fixture.invalid",
            Active = false,
            PermissionFlags = CreatePermissionFlags(grantUsers: false, departmentIds: string.Empty),
            DepartmentScope = Array.Empty<int>(),
            Role = "Rol Sintético B"
        });
        return users;
    }

    private static SortedDictionary<string, object> CreatePermissionFlags(bool grantUsers, string departmentIds)
    {
        var flags = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (string column in PermissionColumnNames)
        {
            flags.Add(column, column == "p_departamentos" ? departmentIds : column == "p_usuarios" && grantUsers);
        }

        return flags;
    }

    private static JsonArray CreateDepartments()
    {
        JsonArray departments = [];
        Add(departments, new { DepartmentId = 90011, TenantId = 9001, Name = "Departamento Sintético 9001-001", Ca = 1, Active = true });
        Add(departments, new { DepartmentId = 90012, TenantId = 9001, Name = "Departamento Sintético 9001-002", Ca = 2, Active = true });
        Add(departments, new { DepartmentId = 90021, TenantId = 9002, Name = "Departamento Sintético 9002-001", Ca = 1, Active = true });
        Add(departments, new { DepartmentId = 83001, TenantId = 83, Name = "Departamento Sintético 83-001", Ca = 1, Active = true });
        Add(departments, new { DepartmentId = 1, TenantId = 0, Name = "Departamento Sintético 0-001", Ca = 2, Active = false });
        return departments;
    }

    private static JsonArray CreateJobs()
    {
        JsonArray jobs = [];
        Add(jobs, new { JobId = 90101, TenantId = 9001, DepartmentId = 90011, Category = "Administrative", Ca = 1, Title = "Cargo Sintético 9001-001", Active = true });
        Add(jobs, new { JobId = 90102, TenantId = 9001, DepartmentId = 90012, Category = "Workshop", Ca = 2, Title = "Cargo Sintético 9001-002", Active = true });
        Add(jobs, new { JobId = 90201, TenantId = 9002, DepartmentId = 90021, Category = "Administrative", Ca = 1, Title = "Cargo Sintético 9002-001", Active = true });
        return jobs;
    }

    private static JsonArray CreateValuations(string scenarioId)
    {
        JsonArray valuations = [];
        Add(valuations, new
        {
            JobId = 90101,
            Score = 500,
            Grade = (string?)null,
            Provenance = "Detailed",
            FormatoDetallado = true,
            Acreditacion = false,
            Factors = CreateFactors(14)
        });
        Add(valuations, new
        {
            JobId = 90102,
            Score = 500,
            Grade = (string?)null,
            Provenance = "Direct",
            FormatoDetallado = false,
            Acreditacion = true,
            Factors = new SortedDictionary<string, object>(StringComparer.Ordinal)
        });

        if (scenarioId == "FIX-EDGE-SCORE")
        {
            foreach (int score in new[] { 0, 1, 1000, -1 })
            {
                Add(valuations, new
                {
                    JobId = 90101,
                    Score = score,
                    Grade = (string?)null,
                    Provenance = "Direct",
                    FormatoDetallado = false,
                    Acreditacion = false,
                    Factors = new SortedDictionary<string, object>(StringComparer.Ordinal)
                });
            }
        }

        Add(valuations, new
        {
            JobId = 90102,
            Score = 500,
            Grade = (string?)null,
            Provenance = "Detailed",
            FormatoDetallado = true,
            Acreditacion = false,
            Factors = CreateFactors(12)
        });

        return valuations;
    }

    private static SortedDictionary<string, object> CreateFactors(int count)
    {
        var factors = new SortedDictionary<string, object>(StringComparer.Ordinal);
        for (int index = 1; index <= count; index++)
        {
            factors.Add($"factor_{index:00}", 0);
        }

        return factors;
    }

    private static JsonArray CreatePayroll()
    {
        JsonArray payroll = [];
        Add(payroll, Payroll(1, 9001, 90101, 202601, "1000.00", "2000.00", "24000.00"));
        Add(payroll, Payroll(2, 9001, 90101, 0, "0.00", "0.00", "0.00"));
        Add(payroll, Payroll(3, 9002, 90201, null, "-1.00", "500.00", "400.00"));
        return payroll;
    }

    private static object Payroll(int id, int tenantId, int jobId, int? periodCode, string baseAmount, string monthlyAmount, string annualAmount)
    {
        string workerId = id.ToString("000", CultureInfo.InvariantCulture);
        string tenant = tenantId.ToString(CultureInfo.InvariantCulture);
        return new
        {
            PayrollId = id,
            TenantId = tenantId,
            DepartmentId = tenantId == 9001 ? 90011 : 90021,
            JobId = jobId,
            PeriodCode = periodCode,
            BaseAmount = baseAmount,
            MonthlyAmount = monthlyAmount,
            AnnualAmount = annualAmount,
            Factor = "1.00",
            CurrencyCode = "CUR-A",
            WorkerLabel = $"Trabajador Sintético {tenant}-{workerId}",
            Document = $"SYNTH-DOC-{tenant}-{workerId}"
        };
    }

    private static JsonArray CreateBenefits()
    {
        JsonArray benefits = [];
        Add(benefits, new
        {
            BenefitId = 1,
            TenantId = 9001,
            Type = "Fijo",
            PeriodId = 1,
            LevelId = 1,
            Amount = "10.00",
            Headcount = 1,
            Frequency = "SYNTH-FREQUENCY",
            Budget = "10.00",
            ExpectedTotal = (decimal?)null,
            ExpectedDifference = (decimal?)null
        });
        Add(benefits, new
        {
            BenefitId = 2,
            TenantId = 9002,
            Type = "Ocasional",
            PeriodId = (int?)null,
            LevelId = (int?)null,
            Amount = "-1.00",
            Headcount = 0,
            Frequency = "SYNTH-FREQUENCY",
            Budget = "0.00",
            ExpectedTotal = (decimal?)null,
            ExpectedDifference = (decimal?)null
        });
        return benefits;
    }

    private static JsonArray CreateScales(string scenarioId)
    {
        JsonArray scales = [];
        Add(scales, new
        {
            ScaleId = 1,
            TenantId = 9001,
            Ca = 1,
            Name = "Escala Sintética Administrativa",
            Bands = scenarioId == "FIX-BANDS"
                ? new[]
                {
                    new { Name = "SYNTH-BAND-LOW", Minimum = 0, Maximum = 600 },
                    new { Name = "SYNTH-BAND-OVERLAP", Minimum = 500, Maximum = 700 },
                    new { Name = "SYNTH-BAND-HIGH", Minimum = 701, Maximum = 1000 }
                }
                : new[]
                {
                    new { Name = "SYNTH-BAND-LOW", Minimum = 0, Maximum = 499 },
                    new { Name = "SYNTH-BAND-HIGH", Minimum = 501, Maximum = 1000 }
                },
            OwnerApproved = false
        });
        Add(scales, new
        {
            ScaleId = 2,
            TenantId = 9001,
            Ca = 2,
            Name = "Escala Sintética Taller",
            Bands = new[]
            {
                new { Name = "SYNTH-BAND-LOW", Minimum = 0, Maximum = 499 },
                new { Name = "SYNTH-BAND-HIGH", Minimum = 501, Maximum = 1000 }
            },
            OwnerApproved = false
        });
        return scales;
    }

    private static JsonArray CreateSalaryBands(string scenarioId)
    {
        JsonArray bands = [];
        if (scenarioId == "FIX-BANDS")
        {
            Add(bands, new
            {
                BandId = 1,
                TenantId = 9001,
                Grade = "SYNTH-GRADE-A",
                Step = 1,
                MonthlyAmount = "1000.00",
                AnnualAmount = "12000.00",
                MonthlyPercent = "0.00",
                AnnualPercent = "0.00",
                CurrencyCode = "CUR-A",
                OwnerApproved = false
            });
            Add(bands, new
            {
                BandId = 2,
                TenantId = 9001,
                Grade = "SYNTH-GRADE-A",
                Step = 2,
                MonthlyAmount = "1000.01",
                AnnualAmount = "12000.12",
                MonthlyPercent = "0.01",
                AnnualPercent = "0.01",
                CurrencyCode = "CUR-A",
                OwnerApproved = false
            });
        }

        return bands;
    }

    private static JsonArray CreateEvaluations()
    {
        JsonArray evaluations = [];
        Add(evaluations, new
        {
            EvaluationId = 1,
            PayrollId = 1,
            Objectives = new[] { new { Weight = 100 }, new { Weight = 100 } },
            Tasks = new[]
            {
                new { TaskId = 1, Revision = 1, Quality = (string?)null },
                new { TaskId = 1, Revision = 2, Quality = (string?)null },
                new { TaskId = 1, Revision = 3, Quality = (string?)null }
            },
            Competencies = new[] { new { Weight = 100 }, new { Weight = 100 } },
            ObjectiveScore = (decimal?)null,
            CompetencyScore = (decimal?)null,
            Category = (string?)null,
            SalaryIncrease = new { Proposed = "0.00", Approved = (string?)null, EffectiveDate = (string?)null }
        });
        foreach (int weight in new[] { 0, 199, 201 })
        {
            Add(evaluations, new
            {
                EvaluationId = weight + 2,
                PayrollId = 1,
                Objectives = new[] { new { Weight = weight } },
                Tasks = Array.Empty<object>(),
                Competencies = Array.Empty<object>(),
                ObjectiveScore = (decimal?)null,
                CompetencyScore = (decimal?)null,
                Category = (string?)null,
                SalaryIncrease = new { Proposed = "0.00", Approved = (string?)null, EffectiveDate = (string?)null }
            });
        }

        return evaluations;
    }

    private static JsonArray CreateResults(string scenarioId)
    {
        JsonArray results = [];
        if (scenarioId == "FIX-RESULTS")
        {
            Add(results, new { GroupId = "SYNTH-GROUP-EMPTY", CurrencyCode = "CUR-A", MemberPayrollIds = Array.Empty<int>(), ExpectedQuartiles = (object?)null });
            Add(results, new { GroupId = "SYNTH-GROUP-ONE", CurrencyCode = "CUR-A", MemberPayrollIds = new[] { 1 }, ExpectedQuartiles = (object?)null });
            Add(results, new { GroupId = "SYNTH-GROUP-MIXED", CurrencyCode = "CUR-B", MemberPayrollIds = new[] { 1, 3 }, ExpectedQuartiles = (object?)null });
        }

        return results;
    }

    private static string CreateEtlManifest()
    {
        var manifest = new
        {
            SchemaVersion = "1.0",
            ScenarioId = "FIX-ETL-DIRTY",
            Synthetic = true,
            ContainsPii = false,
            ContainsSecrets = false,
            Seed,
            Clock,
            InputRows = 9,
            Cases = new[]
            {
                "duplicate-primary-key",
                "orphan-reference",
                "zero-date",
                "malformed-decimal",
                "unknown-category",
                "accented-utf8",
                "deliberate-mojibake",
                "partial-batch-restart"
            },
            PartialBatch = new { InterruptAfterRow = 4, ResumeAtRow = 5, ExpectedDuplicatePolicy = (string?)null },
            OwnerApproved = false
        };
        return JsonSerializer.Serialize(manifest, SerializerOptions) + "\n";
    }

    private static string CreateEtlInput()
    {
        return string.Join('\n',
        [
            "row_id,tenant_id,reference_id,record_date,amount,category,label",
            "SYNTH-ETL-001,9001,SYNTH-REF-001,2026-01-15,10.00,1,Departamento Sintético 9001-001",
            "SYNTH-ETL-DUP,9001,SYNTH-REF-002,2026-01-15,11.00,1,Departamento Sintético 9001-002",
            "SYNTH-ETL-DUP,9001,SYNTH-REF-003,2026-01-15,12.00,1,Departamento Sintético 9001-003",
            "SYNTH-ETL-ORPHAN,9002,SYNTH-REF-MISSING,2026-01-15,13.00,1,Departamento Sintético 9002-001",
            "SYNTH-ETL-ZERO,9001,SYNTH-REF-004,0000-00-00,14.00,1,Departamento Sintético 9001-004",
            "SYNTH-ETL-BAD,9001,SYNTH-REF-005,2026-01-15,not-a-number,1,Departamento Sintético 9001-005",
            "SYNTH-ETL-UNKNOWN,9001,SYNTH-REF-006,2026-01-15,15.00,99,DepartamentÃ³ Sintético 9001-006",
            "SYNTH-ETL-TENANT,99999,SYNTH-REF-007,2026-01-15,16.00,1,Departamento Sintético 99999-001",
            ",9001,SYNTH-REF-008,2026-01-15,17.00,1,Departamento Sintético 9001-008",
            string.Empty
        ]);
    }

    private static string CreateEtlExpectedReport()
    {
        var report = new
        {
            Synthetic = true,
            ContainsPii = false,
            ContainsSecrets = false,
            InputRows = 9,
            Accepted = (int?)null,
            Quarantined = (int?)null,
            Checksum = (string?)null,
            OwnerApproved = false
        };
        return JsonSerializer.Serialize(report, SerializerOptions) + "\n";
    }

    private static string CreateGoldenCase()
    {
        var goldenCase = new
        {
            CaseId = "GM-CA1-SCORE-001",
            Synthetic = true,
            ContainsPii = false,
            ContainsSecrets = false,
            Seed,
            Clock,
            Rule = "Synthetic score input; no approved formula",
            Inputs = new { Ca = 1, Factors = CreateFactors(14) },
            Intermediates = new { },
            Expected = new { },
            Rounding = new { },
            NullBehavior = new { },
            OwnerApproved = false,
            ApprovedBy = (string?)null,
            ApprovedAt = (string?)null,
            Notes = new[] { "Owner approval is required before expected values are added." }
        };
        return JsonSerializer.Serialize(goldenCase, SerializerOptions) + "\n";
    }

    private static void Add<T>(JsonArray array, T value)
    {
        array.Add(JsonSerializer.SerializeToNode(value, SerializerOptions));
    }
}