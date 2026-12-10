using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bplaboral.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddJobRoleHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ParentJobRoleId",
                table: "job_roles",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_roles_TenantId_ParentJobRoleId",
                table: "job_roles",
                columns: new[] { "TenantId", "ParentJobRoleId" });

            migrationBuilder.AddForeignKey(
                name: "FK_job_roles_job_roles_TenantId_ParentJobRoleId",
                table: "job_roles",
                columns: new[] { "TenantId", "ParentJobRoleId" },
                principalTable: "job_roles",
                principalColumns: new[] { "TenantId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_job_roles_job_roles_TenantId_ParentJobRoleId",
                table: "job_roles");

            migrationBuilder.DropIndex(
                name: "IX_job_roles_TenantId_ParentJobRoleId",
                table: "job_roles");

            migrationBuilder.DropColumn(
                name: "ParentJobRoleId",
                table: "job_roles");
        }
    }
}