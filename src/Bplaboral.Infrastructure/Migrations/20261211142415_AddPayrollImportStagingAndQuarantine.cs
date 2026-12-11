using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollImportStagingAndQuarantine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "payroll_import_quarantine_records",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    RawPayload = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_import_quarantine_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_import_quarantine_records_legacy_import_batches_Bat~",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_import_staging_rows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodId = table.Column<long>(type: "bigint", nullable: false),
                    DepartmentId = table.Column<long>(type: "bigint", nullable: false),
                    JobRoleId = table.Column<long>(type: "bigint", nullable: false),
                    MonthlySalary = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    AnnualPackage = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ForeignCurrencyMonthly = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Incomplete = table.Column<bool>(type: "boolean", nullable: false),
                    PrecisionLost = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_import_staging_rows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_import_staging_rows_legacy_import_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_import_quarantine_records_BatchId_RowNumber",
                table: "payroll_import_quarantine_records",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_import_staging_rows_BatchId_RowNumber",
                table: "payroll_import_staging_rows",
                columns: new[] { "BatchId", "RowNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payroll_import_quarantine_records");

            migrationBuilder.DropTable(
                name: "payroll_import_staging_rows");
        }
    }
}