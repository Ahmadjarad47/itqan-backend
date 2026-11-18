using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Requisitions_ProductionMaterials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_operation_inputs_kind",
                schema: "production",
                table: "operation_inputs");

            migrationBuilder.AddColumn<Guid>(
                name: "operation_id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "requisition_id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "consumables_posted",
                schema: "production",
                table: "operations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "materials_revision",
                schema: "bom",
                table: "nodes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "node_materials",
                schema: "bom",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_node_materials", x => x.id);
                    table.CheckConstraint("ck_node_materials_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_node_materials_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_node_materials_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "operation_consumables",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operation_consumables", x => x.id);
                    table.CheckConstraint("ck_operation_consumables_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_operation_consumables_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_operation_consumables_operations_operation_id",
                        column: x => x.operation_id,
                        principalSchema: "production",
                        principalTable: "operations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "requisitions",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    origin = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    requester = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    request_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    delivered_at = table.Column<DateOnly>(type: "date", nullable: true),
                    lines_revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_requisitions", x => x.id);
                    table.CheckConstraint("ck_requisitions_dates", "due_date >= request_date");
                    table.CheckConstraint("ck_requisitions_origin", "origin IN ('system', 'paper')");
                    table.CheckConstraint("ck_requisitions_requester", "department_id IS NOT NULL OR requester <> ''");
                    table.CheckConstraint("ck_requisitions_status", "status IN ('new', 'preparing', 'ready', 'delivered', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_requisitions_departments_department_id",
                        column: x => x.department_id,
                        principalSchema: "people",
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_requisitions_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_requisitions_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "requisition_lines",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    requisition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_requisition_lines", x => x.id);
                    table.CheckConstraint("ck_requisition_lines_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_requisition_lines_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_requisition_lines_requisitions_requisition_id",
                        column: x => x.requisition_id,
                        principalSchema: "inventory",
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_operation_id",
                schema: "inventory",
                table: "stock_movements",
                column: "operation_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_requisition_id",
                schema: "inventory",
                table: "stock_movements",
                column: "requisition_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "type IN ('receipt', 'issue', 'writeoff', 'transfer', 'adjustment', 'consumption')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operation_inputs_kind",
                schema: "production",
                table: "operation_inputs",
                sql: "kind IN ('component', 'operation', 'material')");

            migrationBuilder.CreateIndex(
                name: "ix_node_materials_material_id",
                schema: "bom",
                table: "node_materials",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_materials_node_id_material_id",
                schema: "bom",
                table: "node_materials",
                columns: new[] { "node_id", "material_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operation_consumables_material_id",
                schema: "production",
                table: "operation_consumables",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_operation_consumables_operation_id_material_id",
                schema: "production",
                table: "operation_consumables",
                columns: new[] { "operation_id", "material_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_requisition_lines_material_id",
                schema: "inventory",
                table: "requisition_lines",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_requisition_lines_requisition_id",
                schema: "inventory",
                table: "requisition_lines",
                column: "requisition_id");

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_department_id",
                schema: "inventory",
                table: "requisitions",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_number",
                schema: "inventory",
                table: "requisitions",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_project_id",
                schema: "inventory",
                table: "requisitions",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_status",
                schema: "inventory",
                table: "requisitions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_warehouse_id",
                schema: "inventory",
                table: "requisitions",
                column: "warehouse_id");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_operations_operation_id",
                schema: "inventory",
                table: "stock_movements",
                column: "operation_id",
                principalSchema: "production",
                principalTable: "operations",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_requisitions_requisition_id",
                schema: "inventory",
                table: "stock_movements",
                column: "requisition_id",
                principalSchema: "inventory",
                principalTable: "requisitions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_operations_operation_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_requisitions_requisition_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "node_materials",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "operation_consumables",
                schema: "production");

            migrationBuilder.DropTable(
                name: "requisition_lines",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "requisitions",
                schema: "inventory");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_operation_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_requisition_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_operation_inputs_kind",
                schema: "production",
                table: "operation_inputs");

            migrationBuilder.DropColumn(
                name: "operation_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "requisition_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "consumables_posted",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "materials_revision",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_type",
                schema: "inventory",
                table: "stock_movements",
                sql: "type IN ('receipt', 'issue', 'writeoff', 'transfer', 'adjustment')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operation_inputs_kind",
                schema: "production",
                table: "operation_inputs",
                sql: "kind IN ('component', 'operation')");
        }
    }
}
