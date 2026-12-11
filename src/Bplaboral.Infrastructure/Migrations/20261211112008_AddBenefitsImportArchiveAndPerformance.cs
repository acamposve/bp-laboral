using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBenefitsImportArchiveAndPerformance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "benefits_import_quarantine_records",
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
                    table.PrimaryKey("PK_benefits_import_quarantine_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_benefits_import_quarantine_records_legacy_import_batches_Ba~",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "benefits_import_staging_rows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    LegacyPeriodId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LegacyPeriodName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Headcount = table.Column<int>(type: "integer", nullable: false),
                    Frequency = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Budget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_benefits_import_staging_rows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_benefits_import_staging_rows_legacy_import_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "benefits_legacy_archive",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LegacyTenantId = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LegacyPeriodId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RawAmount = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RawHeadcount = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RawFrequency = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RawBudget = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_benefits_legacy_archive", x => x.Id);
                    table.ForeignKey(
                        name: "FK_benefits_legacy_archive_legacy_import_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "performance_evaluations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodId = table.Column<long>(type: "bigint", nullable: false),
                    PayrollEntryId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ObjectiveScore = table.Column<decimal>(type: "numeric(7,2)", nullable: true),
                    CompetencyScore = table.Column<decimal>(type: "numeric(7,2)", nullable: true),
                    SalaryBaseSnapshot = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    FinalizedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_evaluations", x => x.Id);
                    table.UniqueConstraint("AK_performance_evaluations_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_performance_evaluations_payroll_entries_PayrollEntryId",
                        column: x => x.PayrollEntryId,
                        principalTable: "payroll_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_performance_evaluations_payroll_entries_TenantId_PayrollEnt~",
                        columns: x => new { x.TenantId, x.PayrollEntryId },
                        principalTable: "payroll_entries",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_performance_evaluations_periods_PeriodId",
                        column: x => x.PeriodId,
                        principalTable: "periods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_performance_evaluations_periods_TenantId_PeriodId",
                        columns: x => new { x.TenantId, x.PeriodId },
                        principalTable: "periods",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "performance_competencies",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    EvaluationId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Weight = table.Column<int>(type: "integer", nullable: false),
                    Rango = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_competencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_competencies_performance_evaluations_TenantId_E~",
                        columns: x => new { x.TenantId, x.EvaluationId },
                        principalTable: "performance_evaluations",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "performance_objectives",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    EvaluationId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Weight = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_objectives", x => x.Id);
                    table.UniqueConstraint("AK_performance_objectives_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_performance_objectives_performance_evaluations_TenantId_Eva~",
                        columns: x => new { x.TenantId, x.EvaluationId },
                        principalTable: "performance_evaluations",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "performance_tasks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    ObjectiveId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Quality = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_tasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_tasks_performance_objectives_TenantId_Objective~",
                        columns: x => new { x.TenantId, x.ObjectiveId },
                        principalTable: "performance_objectives",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_benefits_import_quarantine_records_BatchId_RowNumber",
                table: "benefits_import_quarantine_records",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_benefits_import_staging_rows_BatchId_RowNumber",
                table: "benefits_import_staging_rows",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_benefits_legacy_archive_BatchId_RowNumber",
                table: "benefits_legacy_archive",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_competencies_TenantId_EvaluationId",
                table: "performance_competencies",
                columns: new[] { "TenantId", "EvaluationId" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_evaluations_PayrollEntryId",
                table: "performance_evaluations",
                column: "PayrollEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_performance_evaluations_PeriodId",
                table: "performance_evaluations",
                column: "PeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_performance_evaluations_TenantId_PayrollEntryId",
                table: "performance_evaluations",
                columns: new[] { "TenantId", "PayrollEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_evaluations_TenantId_PeriodId_PayrollEntryId",
                table: "performance_evaluations",
                columns: new[] { "TenantId", "PeriodId", "PayrollEntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_performance_objectives_TenantId_EvaluationId",
                table: "performance_objectives",
                columns: new[] { "TenantId", "EvaluationId" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_tasks_TenantId_ObjectiveId",
                table: "performance_tasks",
                columns: new[] { "TenantId", "ObjectiveId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "benefits_import_quarantine_records");

            migrationBuilder.DropTable(
                name: "benefits_import_staging_rows");

            migrationBuilder.DropTable(
                name: "benefits_legacy_archive");

            migrationBuilder.DropTable(
                name: "performance_competencies");

            migrationBuilder.DropTable(
                name: "performance_tasks");

            migrationBuilder.DropTable(
                name: "performance_objectives");

            migrationBuilder.DropTable(
                name: "performance_evaluations");
        }
    }
}