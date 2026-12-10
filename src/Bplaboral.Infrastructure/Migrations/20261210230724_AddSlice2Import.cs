using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSlice2Import : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "imported_valuations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    JobRoleId = table.Column<long>(type: "bigint", nullable: false),
                    LegacyScore = table.Column<int>(type: "integer", nullable: false),
                    LegacyGrade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Acreditacion = table.Column<bool>(type: "boolean", nullable: false),
                    SourceBatchId = table.Column<long>(type: "bigint", nullable: false),
                    ImportedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imported_valuations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imported_valuations_job_roles_TenantId_JobRoleId",
                        columns: x => new { x.TenantId, x.JobRoleId },
                        principalTable: "job_roles",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "slice2_import_quarantine",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    EntityType = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    RawPayload = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_slice2_import_quarantine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_slice2_import_quarantine_legacy_import_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "slice2_import_staging_rows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BatchId = table.Column<long>(type: "bigint", nullable: false),
                    RowNumber = table.Column<int>(type: "integer", nullable: false),
                    EntityType = table.Column<int>(type: "integer", nullable: false),
                    LegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    ParentLegacyRowId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: true),
                    Grade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Acreditacion = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_slice2_import_staging_rows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_slice2_import_staging_rows_legacy_import_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "legacy_import_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_imported_valuations_TenantId_JobRoleId_SourceBatchId",
                table: "imported_valuations",
                columns: new[] { "TenantId", "JobRoleId", "SourceBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_slice2_import_quarantine_BatchId_RowNumber",
                table: "slice2_import_quarantine",
                columns: new[] { "BatchId", "RowNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_slice2_import_staging_rows_BatchId_EntityType_LegacyRowId",
                table: "slice2_import_staging_rows",
                columns: new[] { "BatchId", "EntityType", "LegacyRowId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "imported_valuations");

            migrationBuilder.DropTable(
                name: "slice2_import_quarantine");

            migrationBuilder.DropTable(
                name: "slice2_import_staging_rows");
        }
    }
}