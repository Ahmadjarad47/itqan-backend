using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AssembleDecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_decision",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_decision",
                schema: "bom",
                table: "nodes",
                sql: "decision IS NULL OR decision IN ('make', 'buy', 'assemble')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_decision",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_decision",
                schema: "bom",
                table: "nodes",
                sql: "decision IS NULL OR decision IN ('make', 'buy')");
        }
    }
}
