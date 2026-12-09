using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InfluenceRoleBoth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes",
                sql: "influence_role IS NULL OR influence_role IN ('influencer', 'affected', 'both')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes",
                sql: "influence_role IS NULL OR influence_role IN ('influencer', 'affected')");
        }
    }
}
