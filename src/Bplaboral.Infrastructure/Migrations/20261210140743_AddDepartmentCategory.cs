using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_departments_TenantId_Name",
                table: "departments");

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "stored_documents",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "interest_links",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "glossary_entries",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "departments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "departments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "departments",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "company_salary_scales",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "companies",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "app_users",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateIndex(
                name: "IX_departments_TenantId_Category_NormalizedName",
                table: "departments",
                columns: new[] { "TenantId", "Category", "NormalizedName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_departments_TenantId_Category_NormalizedName",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "stored_documents");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "interest_links");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "glossary_entries");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "company_salary_scales");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "app_users");

            migrationBuilder.CreateIndex(
                name: "IX_departments_TenantId_Name",
                table: "departments",
                columns: new[] { "TenantId", "Name" },
                unique: true);
        }
    }
}