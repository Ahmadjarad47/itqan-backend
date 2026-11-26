using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Procurement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.EnsureSchema(
                name: "procurement");

            migrationBuilder.AddColumn<Guid>(
                name: "purchase_id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supplier_id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "suppliers",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    contact_person = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_suppliers", x => x.id);
                    table.CheckConstraint("ck_suppliers_rating", "rating BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "purchase_requests",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    node_id = table.Column<Guid>(type: "uuid", nullable: true),
                    material_id = table.Column<Guid>(type: "uuid", nullable: true),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    priority = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    chosen_quote_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    eta = table.Column<DateOnly>(type: "date", nullable: true),
                    revised_eta = table.Column<DateOnly>(type: "date", nullable: true),
                    quality_result = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    corrective_action = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    mcdm = table.Column<string>(type: "jsonb", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_requests", x => x.id);
                    table.CheckConstraint("ck_purchase_requests_priority", "priority IN ('normal', 'high', 'urgent')");
                    table.CheckConstraint("ck_purchase_requests_quality_result", "quality_result IS NULL OR quality_result IN ('passed', 'failed')");
                    table.CheckConstraint("ck_purchase_requests_quantity", "quantity > 0");
                    table.CheckConstraint("ck_purchase_requests_unit", "unit IN ('pcs', 'kg', 'm', 'm2', 'l', 'set', 'pack')");
                    table.CheckConstraint("ck_purchase_requests_unit_price", "unit_price IS NULL OR unit_price >= 0");
                    table.ForeignKey(
                        name: "fk_purchase_requests_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_purchase_requests_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_purchase_requests_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_purchase_requests_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalSchema: "procurement",
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_requests_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalSchema: "inventory",
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "purchase_stages",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    done = table.Column<bool>(type: "boolean", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_stages", x => x.id);
                    table.CheckConstraint("ck_purchase_stages_key", "key IN ('technical-info', 'market-research', 'rfq-sent', 'options-presented', 'mcdm-decision', 'po-created', 'lead-time', 'delivered', 'quality-control', 'warehouse-receipt')");
                    table.CheckConstraint("ck_purchase_stages_position", "position BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "fk_purchase_stages_purchase_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "supplier_contacts",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contacted_at = table.Column<DateOnly>(type: "date", nullable: false),
                    channel = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    expected_reply_date = table.Column<DateOnly>(type: "date", nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    replied = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_contacts", x => x.id);
                    table.CheckConstraint("ck_supplier_contacts_channel", "channel IN ('email', 'phone', 'whatsapp', 'visit', 'portal', 'other')");
                    table.ForeignKey(
                        name: "fk_supplier_contacts_purchase_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_supplier_contacts_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalSchema: "procurement",
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "supplier_quotes",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    lead_time_days = table.Column<int>(type: "integer", nullable: false),
                    shipping_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    payment_terms = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    warranty = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                    received_at = table.Column<DateOnly>(type: "date", nullable: true),
                    channel = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_quotes", x => x.id);
                    table.CheckConstraint("ck_supplier_quotes_amounts", "unit_price >= 0 AND shipping_cost >= 0 AND lead_time_days >= 0");
                    table.CheckConstraint("ck_supplier_quotes_channel", "channel IN ('email', 'phone', 'whatsapp', 'visit', 'portal', 'other')");
                    table.ForeignKey(
                        name: "fk_supplier_quotes_purchase_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_supplier_quotes_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalSchema: "procurement",
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_purchase_id",
                schema: "inventory",
                table: "stock_movements",
                column: "purchase_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_supplier_id",
                schema: "inventory",
                table: "stock_movements",
                column: "supplier_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                schema: "inventory",
                table: "stock_movements",
                sql: "source IS NULL OR source IN ('invoice', 'opening', 'return', 'other', 'supply')");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_material_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_node_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "node_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_number",
                schema: "procurement",
                table: "purchase_requests",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_project_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_supplier_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_warehouse_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_stages_request_id_key",
                schema: "procurement",
                table: "purchase_stages",
                columns: new[] { "request_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_contacts_request_id",
                schema: "procurement",
                table: "supplier_contacts",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_contacts_supplier_id",
                schema: "procurement",
                table: "supplier_contacts",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_quotes_request_id",
                schema: "procurement",
                table: "supplier_quotes",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_quotes_supplier_id",
                schema: "procurement",
                table: "supplier_quotes",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_name",
                schema: "procurement",
                table: "suppliers",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_purchase_requests_purchase_id",
                schema: "inventory",
                table: "stock_movements",
                column: "purchase_id",
                principalSchema: "procurement",
                principalTable: "purchase_requests",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_suppliers_supplier_id",
                schema: "inventory",
                table: "stock_movements",
                column: "supplier_id",
                principalSchema: "procurement",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_purchase_requests_purchase_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_suppliers_supplier_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "purchase_stages",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "supplier_contacts",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "supplier_quotes",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "purchase_requests",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "suppliers",
                schema: "procurement");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_purchase_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_supplier_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "purchase_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "supplier_id",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                schema: "inventory",
                table: "stock_movements",
                sql: "source IS NULL OR source IN ('invoice', 'opening', 'return', 'other')");
        }
    }
}
