using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceTaskDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AchievedPercent",
                table: "performance_tasks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DueDate",
                table: "performance_tasks",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvaluatedOpinion",
                table: "performance_tasks",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImprovementPlan",
                table: "performance_tasks",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "StartDate",
                table: "performance_tasks",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupervisorOpinion",
                table: "performance_tasks",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_performance_tasks_TenantId_Id",
                table: "performance_tasks",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateTable(
                name: "performance_task_revisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TenantId = table.Column<long>(type: "bigint", nullable: false),
                    TaskId = table.Column<long>(type: "bigint", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Comment = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_task_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_task_revisions_performance_tasks_TenantId_TaskId",
                        columns: x => new { x.TenantId, x.TaskId },
                        principalTable: "performance_tasks",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_performance_task_revisions_TenantId_TaskId_Sequence",
                table: "performance_task_revisions",
                columns: new[] { "TenantId", "TaskId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "performance_task_revisions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_performance_tasks_TenantId_Id",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "AchievedPercent",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "EvaluatedOpinion",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "ImprovementPlan",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "StartDate",
                table: "performance_tasks");

            migrationBuilder.DropColumn(
                name: "SupervisorOpinion",
                table: "performance_tasks");
        }
    }
}