using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollEntryDeactivation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeactivatedAtUtc",
                table: "payroll_entries",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DeactivatedByUserId",
                table: "payroll_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "payroll_entries",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeactivatedAtUtc",
                table: "payroll_entries");

            migrationBuilder.DropColumn(
                name: "DeactivatedByUserId",
                table: "payroll_entries");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "payroll_entries");
        }
    }
}