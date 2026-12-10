using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceCatalogAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "catalog_items",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE catalog_items SET \"NormalizedName\" = lower(trim(\"Name\"));");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_items_TenantId_CatalogType_NormalizedName",
                table: "catalog_items",
                columns: new[] { "TenantId", "CatalogType", "NormalizedName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_catalog_items_TenantId_CatalogType_NormalizedName",
                table: "catalog_items");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "catalog_items");
        }
    }
}