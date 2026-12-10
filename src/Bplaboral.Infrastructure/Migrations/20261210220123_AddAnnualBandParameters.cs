using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAnnualBandParameters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AnnualGrowthRate",
                table: "salary_band_parameters",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AnnualMinimumSalary",
                table: "salary_band_parameters",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AnnualProgressionRate",
                table: "salary_band_parameters",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnnualGrowthRate",
                table: "salary_band_parameters");

            migrationBuilder.DropColumn(
                name: "AnnualMinimumSalary",
                table: "salary_band_parameters");

            migrationBuilder.DropColumn(
                name: "AnnualProgressionRate",
                table: "salary_band_parameters");
        }
    }
}