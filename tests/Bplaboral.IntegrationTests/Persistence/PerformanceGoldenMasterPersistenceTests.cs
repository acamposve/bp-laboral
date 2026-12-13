using System.Text.Json;

using Bplaboral.Application.Performance;
using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Performance;
using Bplaboral.Infrastructure.Persistence;
using Bplaboral.TestHarness.GoldenMaster;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.IntegrationTests.Persistence;

/// <summary>
/// T5-11: the synthetic performance golden-master cases persisted in PostgreSQL and finalized
/// through the production evaluation service. Objective and competency scores are compared
/// separately (DES-5), unrated tasks/competencies block finalize (DES-2), and the salary base
/// snapshot is fixed at 1,500.00. No worker identity, company data or production data is involved.
/// </summary>
public sealed class PerformanceGoldenMasterPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [SkippableFact]
    public async Task Persisted_evaluations_match_the_synthetic_golden_master()
    {
        await using PostgresTestDatabase database = await CreateMigratedAsync();
        using JsonDocument fixture = ReadFixture();
        JsonElement root = fixture.RootElement;

        await using BplaboralDbContext context = database.CreateContext();
        Seeded seeded = await SeedAsync(context);
        var service = new PerformanceEvaluationService(
            context,
            new FixedTenantAccessor(new TenantContext(true, false, seeded.TenantId, TenantKind.Customer)),
            new FixedTimeProvider(Now));

        var objectiveActual = new Dictionary<string, object?>(StringComparer.Ordinal);
        bool verifyUnratedBlock = true;
        foreach (JsonProperty property in root.GetProperty("objective_cases").EnumerateObject())
        {
            string caseKey = $"obj-{property.Name}";
            var (objectives, taskRatings) = BuildObjectives(property.Value.GetProperty("input"), caseKey);
            var (fixedCompetencies, fixedCompetencyRatings) = FixedCompetency(caseKey);

            PerformanceEvaluationView finalized = await RunEvaluationAsync(
                context,
                service,
                seeded,
                caseKey,
                objectives,
                fixedCompetencies,
                taskRatings,
                fixedCompetencyRatings,
                verifyUnratedBlock);
            verifyUnratedBlock = false;

            Assert.Equal("Finalizada", finalized.Status);
            Assert.Equal(1500m, finalized.SalaryBaseSnapshot);
            Assert.Equal(1000m, finalized.CompetencyScore);
            objectiveActual[property.Name] = new
            {
                objective_score = finalized.ObjectiveScore,
                category = PerformanceScoreCalculator
                    .Categorize(finalized.ObjectiveScore!.Value)
                    .ToString(),
                category_label = finalized.CategoryLabel,
            };
        }

        AssertMatches(ExpectedCases(root.GetProperty("objective_cases")), objectiveActual);

        var competencyActual = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (JsonProperty property in root.GetProperty("competency_cases").EnumerateObject())
        {
            string caseKey = $"comp-{property.Name}";
            var (fixedObjectives, fixedTaskRatings) = FixedObjective(caseKey);
            var (competencies, competencyRatings) = BuildCompetencies(
                property.Value.GetProperty("input"),
                caseKey);

            PerformanceEvaluationView finalized = await RunEvaluationAsync(
                context,
                service,
                seeded,
                caseKey,
                fixedObjectives,
                competencies,
                fixedTaskRatings,
                competencyRatings,
                verifyUnratedBlock: false);

            Assert.Equal("Finalizada", finalized.Status);
            Assert.Equal(1500m, finalized.SalaryBaseSnapshot);
            Assert.Equal(1000m, finalized.ObjectiveScore);
            competencyActual[property.Name] = new { competency_score = finalized.CompetencyScore };
        }

        AssertMatches(ExpectedCases(root.GetProperty("competency_cases")), competencyActual);
    }

    private static async Task<PerformanceEvaluationView> RunEvaluationAsync(
        BplaboralDbContext context,
        PerformanceEvaluationService service,
        Seeded seeded,
        string caseKey,
        IReadOnlyList<IPerformanceEvaluationService.ObjectiveInput> objectives,
        IReadOnlyList<IPerformanceEvaluationService.CompetencyInput> competencies,
        IReadOnlyList<(string Description, int Quality)> taskRatings,
        IReadOnlyList<(string Name, int Rango)> competencyRatings,
        bool verifyUnratedBlock)
    {
        JobRole job = JobRole.Create(
            seeded.TenantId,
            seeded.DepartmentId,
            DepartmentCategory.Administrative,
            $"Cargo sintético {caseKey}",
            createdAt: Now);
        context.JobRoles.Add(job);
        await context.SaveChangesAsync();
        PayrollEntry entry = PayrollEntry.Create(
            seeded.TenantId,
            seeded.PeriodId,
            seeded.DepartmentId,
            job.Id,
            1500m,
            1500m,
            18000m,
            0m,
            Now);
        context.PayrollEntries.Add(entry);
        await context.SaveChangesAsync();

        PerformanceResult created = await service.CreateAsync(seeded.PeriodId, entry.Id, objectives, competencies);
        Assert.Equal(PerformanceOutcome.Success, created.Outcome);
        PerformanceEvaluationView view = created.Evaluation!;

        if (verifyUnratedBlock)
        {
            Assert.Equal(PerformanceOutcome.UnratedTasks, (await service.FinalizeAsync(view.Id)).Outcome);
        }

        Dictionary<string, PerformanceTaskView> tasksByDescription = view.Objectives
            .SelectMany(objective => objective.Tasks)
            .ToDictionary(task => task.Description, StringComparer.Ordinal);
        foreach ((string description, int quality) in taskRatings)
        {
            Assert.Equal(
                PerformanceOutcome.Success,
                (await service.RateTaskAsync(view.Id, tasksByDescription[description].Id, quality)).Outcome);
        }

        if (verifyUnratedBlock)
        {
            // DES-2/DES-5: a rated objective with an unrated competency is still blocked.
            Assert.Equal(PerformanceOutcome.UnratedTasks, (await service.FinalizeAsync(view.Id)).Outcome);
        }

        Dictionary<string, PerformanceCompetencyView> competenciesByName = view.Competencies
            .ToDictionary(competency => competency.Name, StringComparer.Ordinal);
        foreach ((string name, int rango) in competencyRatings)
        {
            Assert.Equal(
                PerformanceOutcome.Success,
                (await service.RateCompetencyAsync(view.Id, competenciesByName[name].Id, rango)).Outcome);
        }

        PerformanceResult finalized = await service.FinalizeAsync(view.Id);
        Assert.Equal(PerformanceOutcome.Success, finalized.Outcome);
        return finalized.Evaluation!;
    }

    private static (
        IPerformanceEvaluationService.ObjectiveInput[] Inputs,
        List<(string Description, int Quality)> Ratings) BuildObjectives(
            JsonElement input,
            string caseKey)
    {
        var inputs = new List<IPerformanceEvaluationService.ObjectiveInput>();
        var ratings = new List<(string Description, int Quality)>();
        int objectiveIndex = 0;
        foreach (JsonElement objective in input.GetProperty("objectives").EnumerateArray())
        {
            objectiveIndex++;
            int weight = objective.GetProperty("weight").GetInt32();
            int[] qualities = objective.GetProperty("qualities")
                .EnumerateArray()
                .Select(quality => quality.GetInt32())
                .ToArray();
            string[] descriptions = qualities
                .Select((_, taskIndex) => $"Tarea sintética {caseKey} {objectiveIndex} {taskIndex + 1}")
                .ToArray();
            inputs.Add(new IPerformanceEvaluationService.ObjectiveInput(
                $"Objetivo sintético {caseKey} {objectiveIndex}",
                weight,
                descriptions));
            for (int taskIndex = 0; taskIndex < qualities.Length; taskIndex++)
            {
                ratings.Add((descriptions[taskIndex], qualities[taskIndex]));
            }
        }

        return (inputs.ToArray(), ratings);
    }

    private static (
        IPerformanceEvaluationService.CompetencyInput[] Inputs,
        List<(string Name, int Rango)> Ratings) BuildCompetencies(
            JsonElement input,
            string caseKey)
    {
        var inputs = new List<IPerformanceEvaluationService.CompetencyInput>();
        var ratings = new List<(string Name, int Rango)>();
        int competencyIndex = 0;
        foreach (JsonElement competency in input.GetProperty("competencies").EnumerateArray())
        {
            competencyIndex++;
            string name = $"Competencia sintética {caseKey} {competencyIndex}";
            int weight = competency.GetProperty("weight").GetInt32();
            int rango = competency.GetProperty("rango").GetInt32();
            inputs.Add(new IPerformanceEvaluationService.CompetencyInput(name, weight));
            ratings.Add((name, rango));
        }

        return (inputs.ToArray(), ratings);
    }

    private static (
        IPerformanceEvaluationService.ObjectiveInput[] Inputs,
        List<(string Description, int Quality)> Ratings) FixedObjective(string caseKey)
    {
        string description = $"Tarea sintética {caseKey} 1 1";
        return (
            [new IPerformanceEvaluationService.ObjectiveInput($"Objetivo sintético {caseKey} 1", 200, [description])],
            [(description, 5)]);
    }

    private static (
        IPerformanceEvaluationService.CompetencyInput[] Inputs,
        List<(string Name, int Rango)> Ratings) FixedCompetency(string caseKey)
    {
        string name = $"Competencia sintética {caseKey} 1";
        return (
            [new IPerformanceEvaluationService.CompetencyInput(name, 200)],
            [(name, 5)]);
    }

    private static Dictionary<string, JsonElement> ExpectedCases(JsonElement section)
    {
        var expected = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (JsonProperty property in section.EnumerateObject())
        {
            expected[property.Name] = property.Value.GetProperty("expected");
        }

        return expected;
    }

    private static void AssertMatches(
        Dictionary<string, JsonElement> expected,
        Dictionary<string, object?> actual)
    {
        string expectedJson = JsonSerializer.Serialize(expected);
        string actualJson = JsonSerializer.Serialize(actual);
        IReadOnlyList<GoldenMasterDifference> differences = GoldenMasterComparer.Compare(expectedJson, actualJson);
        Assert.True(
            differences.Count == 0,
            string.Join(
                Environment.NewLine,
                differences.Select(difference =>
                    $"{difference.Path}: expected {difference.Expected}, actual {difference.Actual}")));
    }

    private static async Task<Seeded> SeedAsync(BplaboralDbContext context)
    {
        const long tenantId = 10;
        context.Tenants.Add(Tenant.CreateCustomer(tenantId, "Cliente sintético T5-11"));
        AppUser admin = AppUser.Create(
            tenantId,
            "admin@example.invalid",
            "admin@example.invalid",
            "synthetic-hash",
            UserRole.Customer,
            false,
            null,
            false,
            Now);
        context.AppUsers.Add(admin);
        await context.SaveChangesAsync();

        Company company = Company.Create(tenantId, admin.Id, "Empresa sintética T5-11", Now);
        context.Companies.Add(company);
        Department department = Department.Create(
            tenantId,
            "Departamento sintético T5-11",
            DepartmentCategory.Administrative,
            Now);
        context.Departments.Add(department);
        Period period = Period.Create(
            tenantId,
            PeriodKind.Evaluation,
            "Evaluación sintética 2026",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            Now);
        context.Periods.Add(period);
        await context.SaveChangesAsync();
        return new Seeded(tenantId, period.Id, department.Id);
    }

    private static JsonDocument ReadFixture()
    {
        return JsonDocument.Parse(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "TestData",
                "GoldenMaster",
                "t5-11-performance.json")));
    }

    private static async Task<PostgresTestDatabase> CreateMigratedAsync()
    {
        PostgresTestDatabase.EnsureAvailable();
        PostgresTestDatabase database = await PostgresTestDatabase.CreateAsync();
        await using BplaboralDbContext bootstrap = database.CreateContext();
        await bootstrap.Database.MigrateAsync();
        return database;
    }

    private sealed record Seeded(long TenantId, long PeriodId, long DepartmentId);

    private sealed class FixedTenantAccessor(ITenantContext current) : ITenantContextAccessor
    {
        public ITenantContext Current { get; } = current;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}