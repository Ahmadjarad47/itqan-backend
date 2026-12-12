using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BoughtPriceFromWarehouse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // B8: a bought component is priced by the warehouse materials assigned to it, so it keeps no price of its own.
            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_purchase_unit_price",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "purchase_unit_price",
                schema: "bom",
                table: "nodes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "purchase_unit_price",
                schema: "bom",
                table: "nodes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_purchase_unit_price",
                schema: "bom",
                table: "nodes",
                sql: "purchase_unit_price IS NULL OR purchase_unit_price >= 0");
        }
    }
}
