using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBenefitLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_benefits_TenantId_Id",
                table: "benefits",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "organizational_levels",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizational_levels", x => x.Id);
                    table.UniqueConstraint("AK_organizational_levels_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_organizational_levels_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "benefit_level_assignments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    BenefitId = table.Column<long>(type: "bigint", nullable: false),
                    LevelId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_benefit_level_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_benefit_level_assignments_benefits_TenantId_BenefitId",
                        columns: x => new { x.TenantId, x.BenefitId },
                        principalTable: "benefits",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_benefit_level_assignments_organizational_levels_TenantId_Le~",
                        columns: x => new { x.TenantId, x.LevelId },
                        principalTable: "organizational_levels",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "benefit_level_audits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    BenefitId = table.Column<long>(type: "bigint", nullable: false),
                    LevelId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    ActorUserId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_benefit_level_audits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_benefit_level_audits_benefits_TenantId_BenefitId",
                        columns: x => new { x.TenantId, x.BenefitId },
                        principalTable: "benefits",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_benefit_level_audits_organizational_levels_TenantId_LevelId",
                        columns: x => new { x.TenantId, x.LevelId },
                        principalTable: "organizational_levels",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_benefit_level_assignments_TenantId_BenefitId_LevelId",
                table: "benefit_level_assignments",
                columns: new[] { "TenantId", "BenefitId", "LevelId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_benefit_level_assignments_TenantId_LevelId",
                table: "benefit_level_assignments",
                columns: new[] { "TenantId", "LevelId" });

            migrationBuilder.CreateIndex(
                name: "IX_benefit_level_audits_TenantId_BenefitId_CreatedAtUtc",
                table: "benefit_level_audits",
                columns: new[] { "TenantId", "BenefitId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_benefit_level_audits_TenantId_LevelId",
                table: "benefit_level_audits",
                columns: new[] { "TenantId", "LevelId" });

            migrationBuilder.CreateIndex(
                name: "IX_organizational_levels_TenantId_NormalizedName",
                table: "organizational_levels",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organizational_levels_TenantId_Order",
                table: "organizational_levels",
                columns: new[] { "TenantId", "Order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "benefit_level_assignments");

            migrationBuilder.DropTable(
                name: "benefit_level_audits");

            migrationBuilder.DropTable(
                name: "organizational_levels");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_benefits_TenantId_Id",
                table: "benefits");
        }
    }
}