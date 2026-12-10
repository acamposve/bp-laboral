using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddValuationScaleVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "RecalculatedFromId",
                table: "job_valuations",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ScaleVersion",
                table: "job_valuations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecalculatedFromId",
                table: "job_valuations");

            migrationBuilder.DropColumn(
                name: "ScaleVersion",
                table: "job_valuations");
        }
    }
}