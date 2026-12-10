using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Bplaboral.Application.Etl;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Etl;

/// <summary>
/// T2-13 deterministic staged import for departments, jobs and legacy valuations. The CSV
/// header is entity,rowId,tenantId,parentId,name,category,score,grade,acreditacion.
/// Nothing is silently repaired: orphan/mismatched rows are quarantined.
/// </summary>
public sealed class Slice2ImportService : ISlice2ImportService
{
    private const string SourceTable = "slice2";
    private static readonly string[] Header =
        ["entity", "rowId", "tenantId", "parentId", "name", "category", "score", "grade", "acreditacion"];

    private readonly BplaboralDbContext context;
    private readonly TimeProvider clock;

    public Slice2ImportService(BplaboralDbContext context, TimeProvider clock)
    {
        this.context = context;
        this.clock = clock;
    }

    public async Task<Slice2ImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default)
    {
        byte[] payload;
        using (var buffer = new MemoryStream())
        {
            await csvContent.CopyToAsync(buffer, cancellationToken);
            payload = buffer.ToArray();
        }

        if (payload.Length == 0)
        {
            return new Slice2ImportResult(Slice2ImportOutcome.EmptyInput);
        }

        string checksum = Convert.ToHexStringLower(SHA256.HashData(payload));
        LegacyImportBatch? existing = await this.context.LegacyImportBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                batch => batch.SourceTable == SourceTable
                    && batch.InputSha256 == checksum
                    && batch.Status == LegacyImportBatchStatus.Completed,
                cancellationToken);
        if (existing is not null)
        {
            Slice2ImportReport? replay = await this.GetReportAsync(existing.BatchId, cancellationToken);
            if (replay is not null)
            {
                return new Slice2ImportResult(Slice2ImportOutcome.Success, replay with { WasIdempotentReplay = true });
            }
        }

        string text = Encoding.UTF8.GetString(payload);
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            return new Slice2ImportResult(Slice2ImportOutcome.InvalidEncoding);
        }

        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length == 0 || !string.Equals(lines[0], string.Join(',', Header), StringComparison.OrdinalIgnoreCase))
        {
            return new Slice2ImportResult(Slice2ImportOutcome.InvalidHeader);
        }

        var rows = new List<Slice2ImportStagingRow>();
        var quarantine = new List<Slice2QuarantineRecord>();
        var seen = new HashSet<(Slice2ImportEntityType Entity, string RowId)>();
        int inputRows = 0;
        for (int index = 1; index < lines.Length; index++)
        {
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                continue;
            }

            inputRows++;
            ParseRow(index, lines[index], inputRows, seen, rows, quarantine);
        }

        DateTimeOffset now = this.clock.GetUtcNow();
        var strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                LegacyImportBatch batch = LegacyImportBatch.Start(SourceTable, checksum, now);
                this.context.LegacyImportBatches.Add(batch);
                await this.context.SaveChangesAsync(cancellationToken);

                var departmentIds = new Dictionary<(long Tenant, string Legacy), long>();
                var jobIds = new Dictionary<(long Tenant, string Legacy), long>();
                var accepted = new List<Slice2ImportStagingRow>();
                foreach (Slice2ImportStagingRow row in rows)
                {
                    if (row.EntityType == Slice2ImportEntityType.Department)
                    {
                        if (!await TenantIsActiveAsync(row.TenantId, cancellationToken))
                        {
                            quarantine.Add(Quarantine(row, Slice2QuarantineReason.UnknownTenant));
                            continue;
                        }

                        Department department = Department.Create(row.TenantId, row.Name, (DepartmentCategory)row.Category, now);
                        this.context.Departments.Add(department);
                        await this.context.SaveChangesAsync(cancellationToken);
                        departmentIds[(row.TenantId, row.LegacyRowId)] = department.Id;
                        accepted.Add(row);
                    }
                    else if (row.EntityType == Slice2ImportEntityType.Job)
                    {
                        if (string.IsNullOrWhiteSpace(row.ParentLegacyRowId)
                            || !departmentIds.TryGetValue((row.TenantId, row.ParentLegacyRowId), out long departmentId))
                        {
                            quarantine.Add(Quarantine(row, Slice2QuarantineReason.MissingParent));
                            continue;
                        }

                        Department? department = await this.context.Departments.IgnoreQueryFilters()
                            .SingleOrDefaultAsync(candidate => candidate.Id == departmentId && candidate.TenantId == row.TenantId, cancellationToken);
                        if (department is null || (int)department.Category != row.Category)
                        {
                            quarantine.Add(Quarantine(row, Slice2QuarantineReason.CategoryMismatch));
                            continue;
                        }

                        JobRole job = JobRole.Create(row.TenantId, departmentId, department.Category, row.Name, null, null, now);
                        this.context.JobRoles.Add(job);
                        await this.context.SaveChangesAsync(cancellationToken);
                        jobIds[(row.TenantId, row.LegacyRowId)] = job.Id;
                        accepted.Add(row);
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(row.ParentLegacyRowId)
                            || !jobIds.TryGetValue((row.TenantId, row.ParentLegacyRowId), out long jobId)
                            || row.Score is null)
                        {
                            quarantine.Add(Quarantine(row, Slice2QuarantineReason.MissingParent));
                            continue;
                        }

                        this.context.ImportedValuations.Add(ImportedValuation.Create(
                            row.TenantId,
                            jobId,
                            row.Score.Value,
                            row.Grade,
                            row.Acreditacion,
                            batch.Id,
                            now));
                        accepted.Add(row);
                    }
                }

                foreach (Slice2ImportStagingRow row in accepted)
                {
                    row.AttachToBatch(batch.Id);
                    this.context.Slice2ImportStagingRows.Add(row);
                }

                foreach (Slice2QuarantineRecord record in quarantine)
                {
                    record.AttachToBatch(batch.Id);
                    this.context.Slice2ImportQuarantineRecords.Add(record);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                batch.Complete(inputRows, accepted.Count, quarantine.Count, now);
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                Slice2ImportReport report = await BuildReportAsync(batch, cancellationToken);
                return new Slice2ImportResult(Slice2ImportOutcome.Success, report);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<Slice2ImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        LegacyImportBatch? batch = await this.context.LegacyImportBatches.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.BatchId == batchId, cancellationToken);
        return batch is null ? null : await BuildReportAsync(batch, cancellationToken);
    }

    private async Task<Slice2ImportReport> BuildReportAsync(LegacyImportBatch batch, CancellationToken cancellationToken)
    {
        List<Slice2QuarantineSummary> reasons = await this.context.Slice2ImportQuarantineRecords.IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id)
            .GroupBy(record => record.Reason)
            .Select(group => new Slice2QuarantineSummary(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        Slice2ImportStagingRow[] accepted = await this.context.Slice2ImportStagingRows.IgnoreQueryFilters()
            .Where(row => row.BatchId == batch.Id).ToArrayAsync(cancellationToken);
        Slice2QuarantineRecord[] rejected = await this.context.Slice2ImportQuarantineRecords.IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id).ToArrayAsync(cancellationToken);
        Slice2EntityCount[] byEntity = Enum.GetValues<Slice2ImportEntityType>()
            .Select(entity => new Slice2EntityCount(
                entity.ToString(),
                accepted.Count(row => row.EntityType == entity),
                rejected.Count(row => row.EntityType == entity)))
            .Where(count => count.Accepted + count.Quarantined > 0)
            .ToArray();
        return new Slice2ImportReport(
            batch.BatchId,
            batch.InputSha256,
            batch.InputRows,
            batch.AcceptedRows,
            batch.QuarantinedRows,
            byEntity,
            reasons,
            WasIdempotentReplay: false,
            batch.CompletedAtUtc ?? batch.StartedAtUtc);
    }

    private static void ParseRow(
        int lineIndex,
        string line,
        int rowNumber,
        HashSet<(Slice2ImportEntityType Entity, string RowId)> seen,
        List<Slice2ImportStagingRow> rows,
        List<Slice2QuarantineRecord> quarantine)
    {
        string[] fields = line.Split(',');
        string entityText = Get(fields, 0);
        Slice2ImportEntityType entity = entityText.ToLowerInvariant() switch
        {
            "departamento" => Slice2ImportEntityType.Department,
            "cargo" => Slice2ImportEntityType.Job,
            "valoracion" => Slice2ImportEntityType.Valuation,
            _ => 0,
        };
        string? rowId = Get(fields, 1);
        if (!Enum.IsDefined(entity))
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, 0, rowId, Slice2QuarantineReason.UnknownEntity, line));
            return;
        }

        if (string.IsNullOrWhiteSpace(rowId))
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.MissingRowId, line));
            return;
        }

        if (!seen.Add((entity, rowId)))
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.DuplicateRowId, line));
            return;
        }

        if (!long.TryParse(Get(fields, 2), NumberStyles.None, CultureInfo.InvariantCulture, out long tenantId)
            || tenantId <= 0)
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.UnknownTenant, line));
            return;
        }

        if (tenantId is 0 or 1 or 83)
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.ReferenceTenant, line));
            return;
        }

        string name = Get(fields, 4);
        if (entity is Slice2ImportEntityType.Department or Slice2ImportEntityType.Job
            && (string.IsNullOrWhiteSpace(name) || name.Length > 200))
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.InvalidName, line));
            return;
        }

        if (!int.TryParse(Get(fields, 5), NumberStyles.Integer, CultureInfo.InvariantCulture, out int category)
            || category is not (1 or 2))
        {
            quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.InvalidCategory, line));
            return;
        }

        int? score = null;
        if (entity == Slice2ImportEntityType.Valuation)
        {
            if (!int.TryParse(Get(fields, 6), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedScore)
                || parsedScore is < 0 or > 1000)
            {
                quarantine.Add(Slice2QuarantineRecord.Create(rowNumber, entity, rowId, Slice2QuarantineReason.InvalidScore, line));
                return;
            }

            score = parsedScore;
        }

        bool acreditacion = string.Equals(Get(fields, 8), "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Get(fields, 8), "true", StringComparison.OrdinalIgnoreCase);
        rows.Add(Slice2ImportStagingRow.Create(
            rowNumber,
            entity,
            rowId,
            tenantId,
            Get(fields, 3),
            name,
            category,
            score,
            Get(fields, 7),
            acreditacion));
    }

    private async Task<bool> TenantIsActiveAsync(long tenantId, CancellationToken cancellationToken)
    {
        Tenant? tenant = await this.context.Tenants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken);
        return tenant is { Kind: TenantKind.Customer, IsActive: true };
    }

    private static Slice2QuarantineRecord Quarantine(Slice2ImportStagingRow row, Slice2QuarantineReason reason) =>
        Slice2QuarantineRecord.Create(
            row.RowNumber,
            row.EntityType,
            row.LegacyRowId,
            reason,
            $"entity={row.EntityType};rowId={row.LegacyRowId};tenant={row.TenantId}");

    private static string Get(string[] fields, int index) => index < fields.Length ? fields[index].Trim() : string.Empty;
}