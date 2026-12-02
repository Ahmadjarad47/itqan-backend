using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VersionsAndProductionOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "production_order_id",
                schema: "org",
                table: "serial_units",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "configuration_key",
                schema: "org",
                table: "project_models",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "influence_role",
                schema: "bom",
                table: "nodes",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "variability",
                schema: "bom",
                table: "nodes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "variability_criteria",
                schema: "bom",
                table: "nodes",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "variability_note",
                schema: "bom",
                table: "nodes",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "reserved",
                schema: "inventory",
                table: "materials",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "model_configuration_items",
                schema: "org",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parent_node_id = table.Column<Guid>(type: "uuid", nullable: true),
                    node_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    node_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    version_number = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_model_configuration_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_model_configuration_items_project_models_model_id",
                        column: x => x.model_id,
                        principalSchema: "org",
                        principalTable: "project_models",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "node_impacts",
                schema: "bom",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    influencer_node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    affected_node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    matrix_revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_node_impacts", x => x.id);
                    table.CheckConstraint("ck_node_impacts_distinct", "influencer_node_id <> affected_node_id");
                    table.ForeignKey(
                        name: "fk_node_impacts_nodes_affected_node_id",
                        column: x => x.affected_node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_node_impacts_nodes_influencer_node_id",
                        column: x => x.influencer_node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_node_impacts_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "node_versions",
                schema: "bom",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: true),
                    retired = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_node_versions", x => x.id);
                    table.CheckConstraint("ck_node_versions_number", "number > 0");
                    table.ForeignKey(
                        name: "fk_node_versions_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_node_versions_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "production_orders",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    contract_ref = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    contract_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reservations_revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_production_orders", x => x.id);
                    table.CheckConstraint("ck_production_orders_quantity", "quantity BETWEEN 1 AND 50");
                    table.CheckConstraint("ck_production_orders_status", "status IN ('reserved', 'in-production', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_production_orders_project_models_model_id",
                        column: x => x.model_id,
                        principalSchema: "org",
                        principalTable: "project_models",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_production_orders_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "version_compatibility",
                schema: "bom",
                columns: table => new
                {
                    influencer_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    affected_version_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_version_compatibility", x => new { x.influencer_version_id, x.affected_version_id });
                    table.ForeignKey(
                        name: "fk_version_compatibility_node_versions_affected_version_id",
                        column: x => x.affected_version_id,
                        principalSchema: "bom",
                        principalTable: "node_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_version_compatibility_node_versions_influencer_version_id",
                        column: x => x.influencer_version_id,
                        principalSchema: "bom",
                        principalTable: "node_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    material_id = table.Column<Guid>(type: "uuid", nullable: false),
                    required = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    reserved = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    consumed = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    released = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_quantities", "required >= 0 AND reserved >= 0 AND consumed >= 0 AND released >= 0");
                    table.ForeignKey(
                        name: "fk_reservations_materials_material_id",
                        column: x => x.material_id,
                        principalSchema: "inventory",
                        principalTable: "materials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_production_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "inventory",
                        principalTable: "production_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_serial_units_production_order_id",
                schema: "org",
                table: "serial_units",
                column: "production_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_models_project_id_configuration_key",
                schema: "org",
                table: "project_models",
                columns: new[] { "project_id", "configuration_key" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes",
                sql: "influence_role IS NULL OR influence_role IN ('influencer', 'affected')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nodes_variability",
                schema: "bom",
                table: "nodes",
                sql: "variability IS NULL OR variability IN ('fixed', 'variable')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_materials_reserved",
                schema: "inventory",
                table: "materials",
                sql: "reserved >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_model_configuration_items_model_id",
                schema: "org",
                table: "model_configuration_items",
                column: "model_id");

            migrationBuilder.CreateIndex(
                name: "ix_model_configuration_items_version_id",
                schema: "org",
                table: "model_configuration_items",
                column: "version_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_impacts_affected_node_id",
                schema: "bom",
                table: "node_impacts",
                column: "affected_node_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_impacts_influencer_node_id_affected_node_id",
                schema: "bom",
                table: "node_impacts",
                columns: new[] { "influencer_node_id", "affected_node_id" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_node_impacts_project_id",
                schema: "bom",
                table: "node_impacts",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_versions_material_id",
                schema: "bom",
                table: "node_versions",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_versions_node_id_number",
                schema: "bom",
                table: "node_versions",
                columns: new[] { "node_id", "number" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_production_orders_model_id",
                schema: "inventory",
                table: "production_orders",
                column: "model_id");

            migrationBuilder.CreateIndex(
                name: "ix_production_orders_number",
                schema: "inventory",
                table: "production_orders",
                column: "number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_production_orders_project_id_status",
                schema: "inventory",
                table: "production_orders",
                columns: new[] { "project_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_material_id",
                schema: "inventory",
                table: "reservations",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_order_id_material_id",
                schema: "inventory",
                table: "reservations",
                columns: new[] { "order_id", "material_id" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_version_compatibility_affected_version_id",
                schema: "bom",
                table: "version_compatibility",
                column: "affected_version_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_configuration_items",
                schema: "org");

            migrationBuilder.DropTable(
                name: "node_impacts",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "reservations",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "version_compatibility",
                schema: "bom");

            migrationBuilder.DropTable(
                name: "production_orders",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "node_versions",
                schema: "bom");

            migrationBuilder.DropIndex(
                name: "ix_serial_units_production_order_id",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropIndex(
                name: "ix_project_models_project_id_configuration_key",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_influence_role",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_nodes_variability",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_materials_reserved",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropColumn(
                name: "production_order_id",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropColumn(
                name: "configuration_key",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropColumn(
                name: "influence_role",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "variability",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "variability_criteria",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "variability_note",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "reserved",
                schema: "inventory",
                table: "materials");
        }
    }
}
