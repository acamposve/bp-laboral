using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Bplaboral.Application.Benefits;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Benefits;

/// <summary>
/// BEN-7/BEN-8 deterministic staged import for legacy benefit rows. The CSV header is
/// source,rowId,tenantId,periodId,periodName,name,amount,headcount,frequency,kind,budget.
/// Nothing is silently repaired: orphans (BEN-7) are quarantined and old-model rows
/// (BEN-8) are archived without activation.
/// </summary>
public sealed class BenefitsImportService : IBenefitsImportService
{
    private const string SourceTable = "beneficios-legado";
    private static readonly string[] Header =
        ["source", "rowId", "tenantId", "periodId", "periodName", "name", "amount", "headcount", "frequency", "kind", "budget"];

    /// <summary>BEN-3: the closed frequency set in periods per year.</summary>
    private static readonly int[] AllowedFrequencies = [1, 2, 3, 4, 6, 12, 24, 365];

    private readonly BplaboralDbContext context;
    private readonly TimeProvider clock;

    public BenefitsImportService(BplaboralDbContext context, TimeProvider clock)
    {
        this.context = context;
        this.clock = clock;
    }

    public async Task<BenefitsImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default)
    {
        byte[] payload;
        using (var buffer = new MemoryStream())
        {
            await csvContent.CopyToAsync(buffer, cancellationToken);
            payload = buffer.ToArray();
        }

        if (payload.Length == 0)
        {
            return new BenefitsImportResult(BenefitsImportOutcome.EmptyInput);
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
            BenefitsImportReport? replay = await this.GetReportAsync(existing.BatchId, cancellationToken);
            if (replay is not null)
            {
                return new BenefitsImportResult(BenefitsImportOutcome.Success, replay with { WasIdempotentReplay = true });
            }
        }

        string text = Encoding.UTF8.GetString(payload);
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            return new BenefitsImportResult(BenefitsImportOutcome.InvalidEncoding);
        }

        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length == 0 || !string.Equals(lines[0], string.Join(',', Header), StringComparison.OrdinalIgnoreCase))
        {
            return new BenefitsImportResult(BenefitsImportOutcome.InvalidHeader);
        }

        var staged = new List<BenefitsImportStagingRow>();
        var archived = new List<LegacyBenefitArchiveRow>();
        var quarantine = new List<BenefitsQuarantineRecord>();
        var seen = new HashSet<string>();
        int inputRows = 0;
        for (int index = 1; index < lines.Length; index++)
        {
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                continue;
            }

            inputRows++;
            ParseRow(index, lines[index], inputRows, seen, staged, archived, quarantine, this.clock.GetUtcNow());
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

                var acceptedStaged = new List<BenefitsImportStagingRow>();
                foreach (BenefitsImportStagingRow row in staged)
                {
                    if (!await TenantIsActiveAsync(row.TenantId, cancellationToken))
                    {
                        quarantine.Add(BenefitsQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, BenefitsQuarantineReason.UnknownTenant,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId}"));
                        continue;
                    }

                    row.AttachToBatch(batch.Id);
                    this.context.BenefitsImportStagingRows.Add(row);
                    acceptedStaged.Add(row);
                }

                foreach (LegacyBenefitArchiveRow row in archived)
                {
                    row.AttachToBatch(batch.Id);
                    this.context.LegacyBenefitArchiveRows.Add(row);
                }

                foreach (BenefitsQuarantineRecord record in quarantine)
                {
                    record.AttachToBatch(batch.Id);
                    this.context.BenefitsImportQuarantineRecords.Add(record);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                batch.Complete(inputRows, acceptedStaged.Count + archived.Count, quarantine.Count, now);
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                BenefitsImportReport report = await BuildReportAsync(batch, cancellationToken);
                return new BenefitsImportResult(BenefitsImportOutcome.Success, report);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<BenefitsImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        LegacyImportBatch? batch = await this.context.LegacyImportBatches.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.BatchId == batchId, cancellationToken);
        return batch is null ? null : await BuildReportAsync(batch, cancellationToken);
    }

    private async Task<BenefitsImportReport> BuildReportAsync(LegacyImportBatch batch, CancellationToken cancellationToken)
    {
        List<BenefitsQuarantineSummary> reasons = await this.context.BenefitsImportQuarantineRecords.IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id)
            .GroupBy(record => record.Reason)
            .Select(group => new BenefitsQuarantineSummary(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        int stagedCount = await this.context.BenefitsImportStagingRows.IgnoreQueryFilters()
            .CountAsync(row => row.BatchId == batch.Id, cancellationToken);
        int archivedCount = await this.context.LegacyBenefitArchiveRows.IgnoreQueryFilters()
            .CountAsync(row => row.BatchId == batch.Id, cancellationToken);
        return new BenefitsImportReport(
            batch.BatchId,
            batch.InputSha256,
            batch.InputRows,
            stagedCount,
            archivedCount,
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
        List<BenefitsImportStagingRow> staged,
        List<LegacyBenefitArchiveRow> archived,
        List<BenefitsQuarantineRecord> quarantine,
        DateTimeOffset now)
    {
        string[] fields = line.Split(',');
        string source = Get(fields, 0);
        string? rowId = NullIfEmpty(Get(fields, 1));
        if (rowId is null)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, null, BenefitsQuarantineReason.MissingRowId, line));
            return;
        }

        if (!seen.Add(rowId))
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.DuplicateRowId, line));
            return;
        }

        bool isNewModel = source.Equals("nuevo", StringComparison.OrdinalIgnoreCase);
        bool isOldModel = source.Equals("antiguo", StringComparison.OrdinalIgnoreCase);
        if (!isNewModel && !isOldModel)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.UnknownSource, line));
            return;
        }

        string tenantText = Get(fields, 2);
        if (!long.TryParse(tenantText, NumberStyles.None, CultureInfo.InvariantCulture, out long tenantId)
            || tenantId <= 0)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.UnknownTenant, line));
            return;
        }

        if (tenantId is 0 or 1 or 83)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.ReferenceTenant, line));
            return;
        }

        string name = Get(fields, 5);
        string periodId = Get(fields, 3);
        string periodName = Get(fields, 4);
        string amount = Get(fields, 6);
        string headcount = Get(fields, 7);
        string frequency = Get(fields, 8);
        string kind = Get(fields, 9);
        string budget = Get(fields, 10);

        // BEN-8: old-model rows are archived as-is (audit reference), never activated. The
        // archive preserves raw strings; no value is coerced, converted or tenant-mapped.
        if (isOldModel)
        {
            archived.Add(LegacyBenefitArchiveRow.Create(
                rowNumber, rowId, tenantText, periodId, name, amount, headcount, frequency, budget, now));
            return;
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > BenefitsImportStagingRow.MaxNameLength)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.InvalidName, line));
            return;
        }

        if (!decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal parsedAmount)
            || parsedAmount < 0m
            || !decimal.TryParse(budget, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal parsedBudget)
            || parsedBudget < 0m)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.InvalidMoney, line));
            return;
        }

        if (!int.TryParse(headcount, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedHeadcount)
            || parsedHeadcount < 1)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.InvalidHeadcount, line));
            return;
        }

        if (!int.TryParse(frequency, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedFrequency)
            || !AllowedFrequencies.Contains(parsedFrequency))
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.InvalidFrequency, line));
            return;
        }

        if (!int.TryParse(kind, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedKind)
            || parsedKind is not (1 or 2))
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.InvalidKind, line));
            return;
        }

        // BEN-7: an orphan row has no period reference at all; it is quarantined, never
        // silently assigned to a default period.
        if (periodId.Length == 0 && periodName.Length == 0)
        {
            quarantine.Add(BenefitsQuarantineRecord.Create(rowNumber, rowId, BenefitsQuarantineReason.MissingPeriod, line));
            return;
        }

        staged.Add(BenefitsImportStagingRow.Create(
            rowNumber, rowId, tenantId, periodId, periodName, name,
            parsedAmount, parsedHeadcount, parsedFrequency, parsedKind, parsedBudget));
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