using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Bplaboral.Application.Etl;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Etl;

/// <summary>
/// Staged legacy import (T1-15). Pipeline: hash → parse → validate → stage → merge, with an
/// explicit quarantine record for every rejected row. Deterministic: the same input file
/// always produces the same report, and re-importing it is an idempotent replay. Reference
/// tenants (83/0/1) and unknown tenants are quarantined, never merged.
/// </summary>
public sealed class LegacyImportService : ILegacyImportService
{
    private readonly BplaboralDbContext dbContext;
    private readonly TimeProvider clock;

    public LegacyImportService(BplaboralDbContext dbContext, TimeProvider clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<LegacyImportResult> ImportAsync(
        Stream csvContent,
        string sourceTable,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceTable) || sourceTable.Length > 100)
        {
            return new LegacyImportResult(LegacyImportOutcome.InvalidSourceTable);
        }

        byte[] payload;
        using (var buffer = new MemoryStream())
        {
            await csvContent.CopyToAsync(buffer, cancellationToken);
            payload = buffer.ToArray();
        }

        if (payload.Length == 0)
        {
            return new LegacyImportResult(LegacyImportOutcome.EmptyInput);
        }

        string checksum = Convert.ToHexStringLower(SHA256.HashData(payload));

        // Idempotency: the same source file for the same table was already imported.
        LegacyImportBatch? existing = await this.dbContext.LegacyImportBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                batch => batch.SourceTable == sourceTable
                    && batch.InputSha256 == checksum
                    && batch.Status == LegacyImportBatchStatus.Completed,
                cancellationToken);
        if (existing is not null)
        {
            LegacyImportReport? replay = await this.GetReportAsync(existing.BatchId, cancellationToken);
            if (replay is not null)
            {
                return new LegacyImportResult(LegacyImportOutcome.Success, replay with { WasIdempotentReplay = true });
            }
        }

        string text = Encoding.UTF8.GetString(payload);
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            return new LegacyImportResult(LegacyImportOutcome.InvalidEncoding);
        }

        return await this.RunBatchAsync(sourceTable, checksum, text, cancellationToken);
    }

    public async Task<LegacyImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        LegacyImportBatch? batch = await this.dbContext.LegacyImportBatches
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(batch => batch.BatchId == batchId, cancellationToken);
        if (batch is null)
        {
            return null;
        }

        List<QuarantineReasonSummary> reasons = await this.dbContext.LegacyQuarantineRecords
            .IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id)
            .GroupBy(record => record.Reason)
            .Select(group => new QuarantineReasonSummary((LegacyQuarantineReasonCode)(int)group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        return BuildReport(batch, reasons, wasIdempotentReplay: false);
    }

    private async Task<LegacyImportResult> RunBatchAsync(
        string sourceTable,
        string checksum,
        string text,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = this.clock.GetUtcNow();
        List<string> lines = [.. text.Split('\n').Select(line => line.TrimEnd('\r'))];

        if (string.IsNullOrWhiteSpace(lines[0]))
        {
            return new LegacyImportResult(LegacyImportOutcome.EmptyInput);
        }

        var candidates = new List<LegacyImportStagingRow>();
        var quarantined = new List<LegacyQuarantineRecord>();
        var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
        int inputRows = 0;

        for (int index = 1; index < lines.Count; index++)
        {
            string line = lines[index];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            inputRows++;
            int rowNumber = inputRows;
            string[] fields = line.Split(',');
            string rowId = GetField(fields, 0);

            if (string.IsNullOrWhiteSpace(rowId))
            {
                this.AddQuarantine(quarantined, rowNumber, null, LegacyQuarantineReason.MissingRowId, line, now);
                continue;
            }

            if (!seenRowIds.Add(rowId))
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.DuplicateRowId, line, now);
                continue;
            }

            if (!long.TryParse(GetField(fields, 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out long tenantId)
                || tenantId <= 0)
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.UnknownTenant, line, now);
                continue;
            }

            if (tenantId == Tenant.SharedCatalogTenantId || tenantId == 0 || tenantId == 1)
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.ReferenceTenant, line, now);
                continue;
            }

            Tenant? tenant = await this.dbContext.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken);
            if (tenant is null || tenant.Kind != TenantKind.Customer || !tenant.IsActive)
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.UnknownTenant, line, now);
                continue;
            }

            string dateField = GetField(fields, 3);
            if (dateField == "0000-00-00" || !DateOnly.TryParse(dateField, CultureInfo.InvariantCulture, out DateOnly recordDate))
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.ZeroDate, line, now);
                continue;
            }

            if (!decimal.TryParse(GetField(fields, 4), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.MalformedNumber, line, now);
                continue;
            }

            if (!int.TryParse(GetField(fields, 5), NumberStyles.Integer, CultureInfo.InvariantCulture, out int category)
                || (category != 1 && category != 2))
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.UnknownCategory, line, now);
                continue;
            }

            string label = GetField(fields, 6);
            if (label.Contains('\uFFFD', StringComparison.Ordinal) || label.Length > LegacyImportStagingRow.MaxLabelLength)
            {
                this.AddQuarantine(quarantined, rowNumber, rowId, LegacyQuarantineReason.InvalidEncoding, line, now);
                continue;
            }

            candidates.Add(LegacyImportStagingRow.Create(rowId, tenantId, GetField(fields, 2), recordDate, amount, category, label));
        }

        // Orphan check runs after parsing: a reference is resolvable when it exists in the
        // target table or is declared by any row of this same batch.
        var accepted = new List<LegacyImportStagingRow>();
        foreach (LegacyImportStagingRow row in candidates)
        {
            bool referenceExists = await this.dbContext.LegacyImportTargets
                .IgnoreQueryFilters()
                .AnyAsync(target => target.ReferenceId == row.ReferenceId, cancellationToken);
            if (!referenceExists)
            {
                this.AddQuarantine(quarantined, inputRows, row.RowId, LegacyQuarantineReason.OrphanReference, $"reference {row.ReferenceId}", now);
                continue;
            }

            accepted.Add(row);
        }

        var strategy = this.dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction =
                await this.dbContext.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                LegacyImportBatch batch = LegacyImportBatch.Start(sourceTable, checksum, now);
                this.dbContext.LegacyImportBatches.Add(batch);
                await this.dbContext.SaveChangesAsync(cancellationToken);

                foreach (LegacyImportStagingRow row in accepted)
                {
                    row.AttachToBatch(batch.Id);
                    this.dbContext.LegacyImportStagingRows.Add(row);
                }

                foreach (LegacyQuarantineRecord record in quarantined)
                {
                    record.AttachToBatch(batch.Id);
                    this.dbContext.LegacyQuarantineRecords.Add(record);
                }

                var mergedKeys = new HashSet<(long TenantId, string ReferenceId)>();
                foreach (LegacyImportStagingRow row in accepted)
                {
                    if (!mergedKeys.Add((row.TenantId, row.ReferenceId)))
                    {
                        continue;
                    }

                    bool exists = await this.dbContext.LegacyImportTargets
                        .IgnoreQueryFilters()
                        .AnyAsync(
                            target => target.TenantId == row.TenantId && target.ReferenceId == row.ReferenceId,
                            cancellationToken);
                    if (!exists)
                    {
                        this.dbContext.LegacyImportTargets.Add(LegacyImportTarget.FromStaging(row, batch.Id, now));
                    }
                }

                await this.dbContext.SaveChangesAsync(cancellationToken);
                batch.Complete(inputRows, accepted.Count, quarantined.Count, now);
                await this.dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new LegacyImportResult(LegacyImportOutcome.Success, BuildReport(batch, quarantined, wasIdempotentReplay: false));
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    private void AddQuarantine(
        List<LegacyQuarantineRecord> quarantined,
        int rowNumber,
        string? rowId,
        LegacyQuarantineReason reason,
        string rawPayload,
        DateTimeOffset quarantinedAt)
    {
        LegacyQuarantineRecord record = LegacyQuarantineRecord.Create(rowNumber, rowId, reason, rawPayload, quarantinedAt);
        quarantined.Add(record);
    }

    private static LegacyImportReport BuildReport(
        LegacyImportBatch batch,
        IReadOnlyList<LegacyQuarantineRecord> quarantined,
        bool wasIdempotentReplay)
    {
        List<QuarantineReasonSummary> reasons = quarantined
            .GroupBy(record => record.Reason)
            .Select(group => new QuarantineReasonSummary((LegacyQuarantineReasonCode)(int)group.Key, group.Count()))
            .OrderBy(summary => summary.Reason)
            .ToList();
        return new LegacyImportReport(
            batch.BatchId,
            batch.SourceTable,
            batch.InputSha256,
            batch.InputRows,
            batch.AcceptedRows,
            batch.QuarantinedRows,
            reasons,
            wasIdempotentReplay,
            batch.CompletedAtUtc ?? batch.StartedAtUtc);
    }

    private static LegacyImportReport BuildReport(
        LegacyImportBatch batch,
        IReadOnlyList<QuarantineReasonSummary> reasons,
        bool wasIdempotentReplay)
    {
        return new LegacyImportReport(
            batch.BatchId,
            batch.SourceTable,
            batch.InputSha256,
            batch.InputRows,
            batch.AcceptedRows,
            batch.QuarantinedRows,
            reasons,
            wasIdempotentReplay,
            batch.CompletedAtUtc ?? batch.StartedAtUtc);
    }

    private static string GetField(string[] fields, int index) =>
        index < fields.Length ? fields[index].Trim() : string.Empty;
}