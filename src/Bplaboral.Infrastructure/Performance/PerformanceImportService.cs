using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Bplaboral.Application.Performance;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Performance;

/// <summary>
/// DES-9 deterministic staged import for legacy performance rows. The CSV header is
/// rowId,tenantId,periodId,payrollEntryId,objectiveScore,competencyScore. Nothing is
/// silently repaired: orphan rows (unknown period or payroll entry) and misparented rows
/// (tenant mismatch) are quarantined; valid rows are held in staging and never written to
/// the live <c>performance_evaluations</c> table.
/// </summary>
public sealed class PerformanceImportService : IPerformanceImportService
{
    private const string SourceTable = "desempeno-legado";
    private static readonly string[] Header =
        ["rowId", "tenantId", "periodId", "payrollEntryId", "objectiveScore", "competencyScore"];

    private readonly BplaboralDbContext context;
    private readonly TimeProvider clock;

    public PerformanceImportService(BplaboralDbContext context, TimeProvider clock)
    {
        this.context = context;
        this.clock = clock;
    }

    public async Task<PerformanceImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default)
    {
        byte[] payload;
        using (var buffer = new MemoryStream())
        {
            await csvContent.CopyToAsync(buffer, cancellationToken);
            payload = buffer.ToArray();
        }

        if (payload.Length == 0)
        {
            return new PerformanceImportResult(PerformanceImportOutcome.EmptyInput);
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
            PerformanceImportReport? replay = await this.GetReportAsync(existing.BatchId, cancellationToken);
            if (replay is not null)
            {
                return new PerformanceImportResult(PerformanceImportOutcome.Success, replay with { WasIdempotentReplay = true });
            }
        }

        string text = Encoding.UTF8.GetString(payload);
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            return new PerformanceImportResult(PerformanceImportOutcome.InvalidEncoding);
        }

        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length == 0 || !string.Equals(lines[0], string.Join(',', Header), StringComparison.OrdinalIgnoreCase))
        {
            return new PerformanceImportResult(PerformanceImportOutcome.InvalidHeader);
        }

        var staged = new List<PerformanceImportStagingRow>();
        var quarantine = new List<PerformanceQuarantineRecord>();
        var seen = new HashSet<string>();
        int inputRows = 0;
        for (int index = 1; index < lines.Length; index++)
        {
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                continue;
            }

            inputRows++;
            ParseRow(index, lines[index], inputRows, seen, staged, quarantine);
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

                var acceptedStaged = new List<PerformanceImportStagingRow>();
                foreach (PerformanceImportStagingRow row in staged)
                {
                    if (!await TenantIsActiveAsync(row.TenantId, cancellationToken))
                    {
                        quarantine.Add(PerformanceQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PerformanceQuarantineReason.UnknownTenant,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId}"));
                        continue;
                    }

                    // DES-9: an orphan row references a period or payroll entry that does not
                    // exist for the row's tenant; it is quarantined, never re-parented.
                    Period? period = await this.context.Periods.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(candidate => candidate.Id == row.PeriodId, cancellationToken);
                    if (period is null)
                    {
                        quarantine.Add(PerformanceQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PerformanceQuarantineReason.MissingPeriod,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};period={row.PeriodId}"));
                        continue;
                    }

                    if (period.TenantId != row.TenantId)
                    {
                        quarantine.Add(PerformanceQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PerformanceQuarantineReason.MisparentedTenant,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};periodTenant={period.TenantId}"));
                        continue;
                    }

                    PayrollEntry? entry = await this.context.PayrollEntries.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(candidate => candidate.Id == row.PayrollEntryId, cancellationToken);
                    if (entry is null)
                    {
                        quarantine.Add(PerformanceQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PerformanceQuarantineReason.MissingPayrollEntry,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};entry={row.PayrollEntryId}"));
                        continue;
                    }

                    if (entry.TenantId != row.TenantId)
                    {
                        quarantine.Add(PerformanceQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PerformanceQuarantineReason.MisparentedTenant,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};entryTenant={entry.TenantId}"));
                        continue;
                    }

                    row.AttachToBatch(batch.Id);
                    this.context.PerformanceImportStagingRows.Add(row);
                    acceptedStaged.Add(row);
                }

                foreach (PerformanceQuarantineRecord record in quarantine)
                {
                    record.AttachToBatch(batch.Id);
                    this.context.PerformanceQuarantineRecords.Add(record);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                batch.Complete(inputRows, acceptedStaged.Count, quarantine.Count, now);
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                PerformanceImportReport report = await BuildReportAsync(batch, cancellationToken);
                return new PerformanceImportResult(PerformanceImportOutcome.Success, report);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<PerformanceImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        LegacyImportBatch? batch = await this.context.LegacyImportBatches.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.BatchId == batchId, cancellationToken);
        return batch is null ? null : await BuildReportAsync(batch, cancellationToken);
    }

    private async Task<PerformanceImportReport> BuildReportAsync(LegacyImportBatch batch, CancellationToken cancellationToken)
    {
        List<PerformanceQuarantineSummary> reasons = await this.context.PerformanceQuarantineRecords.IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id)
            .GroupBy(record => record.Reason)
            .Select(group => new PerformanceQuarantineSummary(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        int stagedCount = await this.context.PerformanceImportStagingRows.IgnoreQueryFilters()
            .CountAsync(row => row.BatchId == batch.Id, cancellationToken);
        return new PerformanceImportReport(
            batch.BatchId,
            batch.InputSha256,
            batch.InputRows,
            stagedCount,
            batch.QuarantinedRows,
            reasons,
            WasIdempotentReplay: false,
            batch.CompletedAtUtc ?? batch.StartedAtUtc);
    }

    private static void ParseRow(
        int lineIndex,
        string line,
        int rowNumber,
        HashSet<string> seen,
        List<PerformanceImportStagingRow> staged,
        List<PerformanceQuarantineRecord> quarantine)
    {
        string[] fields = line.Split(',');
        string? rowId = NullIfEmpty(Get(fields, 0));
        if (rowId is null)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, null, PerformanceQuarantineReason.MissingRowId, line));
            return;
        }

        if (!seen.Add(rowId))
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.DuplicateRowId, line));
            return;
        }

        if (!long.TryParse(Get(fields, 1), NumberStyles.None, CultureInfo.InvariantCulture, out long tenantId)
            || tenantId <= 0)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.UnknownTenant, line));
            return;
        }

        if (tenantId is 0 or 1 or 83)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.ReferenceTenant, line));
            return;
        }

        if (!long.TryParse(Get(fields, 2), NumberStyles.None, CultureInfo.InvariantCulture, out long periodId)
            || periodId <= 0)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.MissingPeriod, line));
            return;
        }

        if (!long.TryParse(Get(fields, 3), NumberStyles.None, CultureInfo.InvariantCulture, out long payrollEntryId)
            || payrollEntryId <= 0)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.MissingPayrollEntry, line));
            return;
        }

        if (!decimal.TryParse(Get(fields, 4), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal objectiveScore)
            || objectiveScore < 0m
            || objectiveScore > PerformanceScoreCalculator.MaxScore
            || !decimal.TryParse(Get(fields, 5), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal competencyScore)
            || competencyScore < 0m
            || competencyScore > PerformanceScoreCalculator.MaxScore)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.InvalidScore, line));
            return;
        }

        try
        {
            staged.Add(PerformanceImportStagingRow.Create(
                rowNumber, rowId, tenantId, periodId, payrollEntryId, objectiveScore, competencyScore));
        }
        catch (ArgumentException)
        {
            quarantine.Add(PerformanceQuarantineRecord.Create(rowNumber, rowId, PerformanceQuarantineReason.InvalidFormat, line));
        }
    }

    private async Task<bool> TenantIsActiveAsync(long tenantId, CancellationToken cancellationToken)
    {
        Tenant? tenant = await this.context.Tenants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == tenantId, cancellationToken);
        return tenant is { Kind: TenantKind.Customer, IsActive: true };
    }

    private static string Get(string[] fields, int index) => index < fields.Length ? fields[index].Trim() : string.Empty;

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}