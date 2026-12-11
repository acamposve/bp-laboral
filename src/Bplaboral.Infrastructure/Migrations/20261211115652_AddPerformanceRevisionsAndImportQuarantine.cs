using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceRevisionsAndImportQuarantine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "performance_evaluation_revisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    EvaluationId = table.Column<long>(type: "bigint", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ObjectiveScore = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    CompetencyScore = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    SalaryBaseSnapshot = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_evaluation_revisions", x => x.Id);
                    table.UniqueConstraint("AK_performance_evaluation_revisions_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_performance_evaluation_revisions_performance_evaluations_Te~",
                        columns: x => new { x.TenantId, x.EvaluationId },
                        principalTable: "performance_evaluations",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "performance_import_quarantine_records",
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
                    table.PrimaryKey("PK_performance_import_quarantine_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_import_quarantine_records_legacy_import_batches~",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "performance_import_staging_rows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodId = table.Column<long>(type: "bigint", nullable: false),
                    PayrollEntryId = table.Column<long>(type: "bigint", nullable: false),
                    ObjectiveScore = table.Column<decimal>(type: "numeric(7,2)", nullable: false),
                    CompetencyScore = table.Column<decimal>(type: "numeric(7,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_import_staging_rows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_import_staging_rows_legacy_import_batches_Batch~",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_performance_evaluation_revisions_TenantId_EvaluationId_Sequ~",
                table: "performance_evaluation_revisions",
                columns: new[] { "TenantId", "EvaluationId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_performance_import_quarantine_records_BatchId_RowNumber",
                table: "performance_import_quarantine_records",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_import_staging_rows_BatchId_RowNumber",
                table: "performance_import_staging_rows",
                columns: new[] { "BatchId", "RowNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "performance_evaluation_revisions");

            migrationBuilder.DropTable(
                name: "performance_import_quarantine_records");

            migrationBuilder.DropTable(
                name: "performance_import_staging_rows");
        }
    }
}