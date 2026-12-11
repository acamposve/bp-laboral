using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictPerformanceEvaluationParentDeletes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_performance_evaluations_payroll_entries_PayrollEntryId",
                table: "performance_evaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_performance_evaluations_periods_PeriodId",
                table: "performance_evaluations");

            migrationBuilder.AddForeignKey(
                name: "FK_performance_evaluations_payroll_entries_PayrollEntryId",
                table: "performance_evaluations",
                column: "PayrollEntryId",
                principalTable: "payroll_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_performance_evaluations_periods_PeriodId",
                table: "performance_evaluations",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_performance_evaluations_payroll_entries_PayrollEntryId",
                table: "performance_evaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_performance_evaluations_periods_PeriodId",
                table: "performance_evaluations");

            migrationBuilder.AddForeignKey(
                name: "FK_performance_evaluations_payroll_entries_PayrollEntryId",
                table: "performance_evaluations",
                column: "PayrollEntryId",
                principalTable: "payroll_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_performance_evaluations_periods_PeriodId",
                table: "performance_evaluations",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}