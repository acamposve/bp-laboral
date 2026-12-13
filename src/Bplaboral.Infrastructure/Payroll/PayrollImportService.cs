using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Bplaboral.Application.Payroll;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bplaboral.Infrastructure.Payroll;

/// <summary>
/// Staged legacy payroll/period import (PER-4/PER-5, NOM-3/4/5). CSV header:
/// rowId,tenantId,periodId,departmentId,jobRoleId,baseSalary,monthlySalary,annualPackage,foreignCurrencyMonthly.
/// Valid rows are held in staging and never written to live payroll/period tables; the merge
/// is a separate authorized step (G-EVID). Idempotent replay by SHA-256 against
/// legacy_import_batches. Reference tenants 83/0/1 are rejected.
/// </summary>
public sealed class PayrollImportService : IPayrollImportService
{
    private const string SourceTable = "nomina-legado";
    private static readonly string[] Header =
        ["rowId", "tenantId", "periodId", "departmentId", "jobRoleId", "baseSalary", "monthlySalary", "annualPackage", "foreignCurrencyMonthly"];

    private readonly BplaboralDbContext context;
    private readonly TimeProvider clock;

    public PayrollImportService(BplaboralDbContext context, TimeProvider clock)
    {
        this.context = context;
        this.clock = clock;
    }

    public async Task<PayrollImportResult> ImportAsync(Stream csvContent, CancellationToken cancellationToken = default)
    {
        byte[] payload;
        using (var buffer = new MemoryStream())
        {
            await csvContent.CopyToAsync(buffer, cancellationToken);
            payload = buffer.ToArray();
        }

        if (payload.Length == 0)
        {
            return new PayrollImportResult(PayrollImportOutcome.EmptyInput, null);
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
            PayrollImportReport? replay = await this.GetReportAsync(existing.BatchId, cancellationToken);
            if (replay is not null)
            {
                return new PayrollImportResult(PayrollImportOutcome.Success, replay with { WasIdempotentReplay = true });
            }
        }

        string text = Encoding.UTF8.GetString(payload);
        if (text.Contains('\0', StringComparison.Ordinal))
        {
            return new PayrollImportResult(PayrollImportOutcome.InvalidEncoding, null);
        }

        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length == 0 || !string.Equals(lines[0], string.Join(',', Header), StringComparison.OrdinalIgnoreCase))
        {
            return new PayrollImportResult(PayrollImportOutcome.InvalidHeader, null);
        }

        var staged = new List<PayrollImportStagingRow>();
        var quarantine = new List<PayrollQuarantineRecord>();
        var seen = new HashSet<string>();
        int inputRows = 0;
        for (int index = 1; index < lines.Length; index++)
        {
            if (string.IsNullOrWhiteSpace(lines[index]))
            {
                continue;
            }

            inputRows++;
            ParseRow(lines[index], inputRows, seen, staged, quarantine);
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

                var acceptedStaged = new List<PayrollImportStagingRow>();
                foreach (PayrollImportStagingRow row in staged)
                {
                    if (!await TenantIsActiveAsync(row.TenantId, cancellationToken))
                    {
                        quarantine.Add(PayrollQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.UnknownTenant,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId}"));
                        continue;
                    }

                    // PER-5: periodo = 0 means no period assigned; the row is staged as-is
                    // (never assigned an invented period).
                    if (row.PeriodId > 0)
                    {
                        Period? period = await this.context.Periods.IgnoreQueryFilters()
                            .SingleOrDefaultAsync(candidate => candidate.Id == row.PeriodId, cancellationToken);
                        if (period is null)
                        {
                            quarantine.Add(PayrollQuarantineRecord.Create(
                                row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.MissingPeriod,
                                $"rowId={row.LegacyRowId};tenant={row.TenantId};period={row.PeriodId}"));
                            continue;
                        }

                        if (period.TenantId != row.TenantId)
                        {
                            quarantine.Add(PayrollQuarantineRecord.Create(
                                row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.InvalidFormat,
                                $"rowId={row.LegacyRowId};tenant={row.TenantId};periodTenant={period.TenantId}"));
                            continue;
                        }

                        // PER-4: quarantine rows whose period overlaps an existing period or
                        // duplicates its normalized name (same tenant).
                        bool overlaps = await this.context.Periods.IgnoreQueryFilters().AnyAsync(
                            candidate => candidate.TenantId == row.TenantId
                                && candidate.Id != period.Id
                                && candidate.StartDate <= period.EndDate
                                && candidate.EndDate >= period.StartDate,
                            cancellationToken);
                        bool duplicatesName = await this.context.Periods.IgnoreQueryFilters().AnyAsync(
                            candidate => candidate.TenantId == row.TenantId
                                && candidate.Id != period.Id
                                && candidate.NormalizedName == period.NormalizedName,
                            cancellationToken);
                        if (overlaps || duplicatesName)
                        {
                            quarantine.Add(PayrollQuarantineRecord.Create(
                                row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.OverlappingOrDuplicatePeriod,
                                $"rowId={row.LegacyRowId};tenant={row.TenantId};period={row.PeriodId}"));
                            continue;
                        }
                    }

                    Department? department = await this.context.Departments.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(candidate => candidate.Id == row.DepartmentId, cancellationToken);
                    if (department is null || department.TenantId != row.TenantId)
                    {
                        quarantine.Add(PayrollQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.UnknownDepartment,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};department={row.DepartmentId}"));
                        continue;
                    }

                    JobRole? job = await this.context.JobRoles.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(candidate => candidate.Id == row.JobRoleId, cancellationToken);
                    if (job is null || job.TenantId != row.TenantId)
                    {
                        quarantine.Add(PayrollQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.UnknownJobRole,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};job={row.JobRoleId}"));
                        continue;
                    }

                    // NOM-4: legacy rows violating base <= monthly <= annual are warned and
                    // quarantined (option B); new input is hard-rejected by the domain.
                    if (row.BaseSalary > row.MonthlySalary || row.AnnualPackage < row.MonthlySalary)
                    {
                        quarantine.Add(PayrollQuarantineRecord.Create(
                            row.RowNumber, row.LegacyRowId, PayrollQuarantineReason.SalaryRangeViolation,
                            $"rowId={row.LegacyRowId};tenant={row.TenantId};monthly={row.MonthlySalary};annual={row.AnnualPackage}"));
                        continue;
                    }

                    row.AttachToBatch(batch.Id);
                    this.context.PayrollImportStagingRows.Add(row);
                    acceptedStaged.Add(row);
                }

                foreach (PayrollQuarantineRecord record in quarantine)
                {
                    record.AttachToBatch(batch.Id);
                    this.context.PayrollQuarantineRecords.Add(record);
                }

                await this.context.SaveChangesAsync(cancellationToken);
                batch.Complete(inputRows, acceptedStaged.Count, quarantine.Count, now);
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                PayrollImportReport report = await BuildReportAsync(batch, cancellationToken);
                return new PayrollImportResult(PayrollImportOutcome.Success, report);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<PayrollImportReport?> GetReportAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        LegacyImportBatch? batch = await this.context.LegacyImportBatches.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.BatchId == batchId, cancellationToken);
        return batch is null ? null : await BuildReportAsync(batch, cancellationToken);
    }

    private async Task<PayrollImportReport> BuildReportAsync(LegacyImportBatch batch, CancellationToken cancellationToken)
    {
        List<PayrollQuarantineSummary> reasons = await this.context.PayrollQuarantineRecords.IgnoreQueryFilters()
            .Where(record => record.BatchId == batch.Id)
            .GroupBy(record => record.Reason)
            .Select(group => new PayrollQuarantineSummary(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
        int stagedCount = await this.context.PayrollImportStagingRows.IgnoreQueryFilters()
            .CountAsync(row => row.BatchId == batch.Id, cancellationToken);
        return new PayrollImportReport(
            batch.BatchId,
            batch.InputSha256,
            batch.InputRows,
            stagedCount,
            batch.QuarantinedRows,
            reasons,
            WasIdempotentReplay: false,
            batch.CompletedAtUtc ?? batch.StartedAtUtc);
    }

    private void ParseRow(
        string line,
        int rowNumber,
        HashSet<string> seen,
        List<PayrollImportStagingRow> staged,
        List<PayrollQuarantineRecord> quarantine)
    {
        string[] fields = line.Split(',');
        string? rowId = NullIfEmpty(Get(fields, 0));
        if (rowId is null)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, null, PayrollQuarantineReason.MissingRowId, line));
            return;
        }

        if (!seen.Add(rowId))
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.DuplicateRowId, line));
            return;
        }

        if (!long.TryParse(Get(fields, 1), NumberStyles.None, CultureInfo.InvariantCulture, out long tenantId)
            || tenantId <= 0)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.UnknownTenant, line));
            return;
        }

        if (tenantId is 0 or 1 or 83)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.ReferenceTenant, line));
            return;
        }

        // PER-5: periodo = 0 is allowed and staged with no period assigned.
        if (!long.TryParse(Get(fields, 2), NumberStyles.None, CultureInfo.InvariantCulture, out long periodId)
            || periodId < 0)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.InvalidFormat, line));
            return;
        }

        if (!long.TryParse(Get(fields, 3), NumberStyles.None, CultureInfo.InvariantCulture, out long departmentId)
            || departmentId <= 0)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.UnknownDepartment, line));
            return;
        }

        if (!long.TryParse(Get(fields, 4), NumberStyles.None, CultureInfo.InvariantCulture, out long jobRoleId)
            || jobRoleId <= 0)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.UnknownJobRole, line));
            return;
        }

        if (!decimal.TryParse(Get(fields, 5), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal baseSalary)
            || baseSalary < 0m
            || !decimal.TryParse(Get(fields, 6), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal monthlySalary)
            || monthlySalary < 0m
            || !decimal.TryParse(Get(fields, 7), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal annualPackage)
            || annualPackage < 0m
            || !decimal.TryParse(Get(fields, 8), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal foreignCurrencyMonthly)
            || foreignCurrencyMonthly < 0m)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.InvalidFormat, line));
            return;
        }

        // NOM-5: preserve truncated legacy cents; flag precision_lost without inventing cents.
        string monthlyField = Get(fields, 6);
        bool precisionLost = monthlyField.Contains('.')
            && monthlyField.Split('.')[1].TrimEnd('0').Length > 2;
        try
        {
            staged.Add(PayrollImportStagingRow.Create(
                rowNumber, rowId, tenantId, periodId, departmentId, jobRoleId,
                baseSalary, monthlySalary, annualPackage, foreignCurrencyMonthly, precisionLost, this.clock.GetUtcNow()));
        }
        catch (ArgumentException)
        {
            quarantine.Add(PayrollQuarantineRecord.Create(rowNumber, rowId, PayrollQuarantineReason.InvalidFormat, line));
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