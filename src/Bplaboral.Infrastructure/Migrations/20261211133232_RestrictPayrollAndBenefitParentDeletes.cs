using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictPayrollAndBenefitParentDeletes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_benefits_periods_PeriodId",
                table: "benefits");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_departments_DepartmentId",
                table: "payroll_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_job_roles_JobRoleId",
                table: "payroll_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_periods_PeriodId",
                table: "payroll_entries");

            migrationBuilder.AddForeignKey(
                name: "FK_benefits_periods_PeriodId",
                table: "benefits",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_departments_DepartmentId",
                table: "payroll_entries",
                column: "DepartmentId",
                principalTable: "departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_job_roles_JobRoleId",
                table: "payroll_entries",
                column: "JobRoleId",
                principalTable: "job_roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_periods_PeriodId",
                table: "payroll_entries",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_benefits_periods_PeriodId",
                table: "benefits");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_departments_DepartmentId",
                table: "payroll_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_job_roles_JobRoleId",
                table: "payroll_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_payroll_entries_periods_PeriodId",
                table: "payroll_entries");

            migrationBuilder.AddForeignKey(
                name: "FK_benefits_periods_PeriodId",
                table: "benefits",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_departments_DepartmentId",
                table: "payroll_entries",
                column: "DepartmentId",
                principalTable: "departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_job_roles_JobRoleId",
                table: "payroll_entries",
                column: "JobRoleId",
                principalTable: "job_roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_payroll_entries_periods_PeriodId",
                table: "payroll_entries",
                column: "PeriodId",
                principalTable: "periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}