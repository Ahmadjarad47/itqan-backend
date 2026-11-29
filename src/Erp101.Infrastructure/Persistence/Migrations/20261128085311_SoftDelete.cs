using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_workstations_code",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropIndex(
                name: "ix_warehouses_code",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "ix_tasks_number",
                schema: "tasks",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ix_suppliers_name",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_stock_locations_material_id_warehouse_id_shelf_id",
                schema: "inventory",
                table: "stock_locations");

            migrationBuilder.DropIndex(
                name: "ix_shelves_warehouse_id_code",
                schema: "inventory",
                table: "shelves");

            migrationBuilder.DropIndex(
                name: "ix_serial_units_model_id_number",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropIndex(
                name: "ix_serial_units_serial",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropIndex(
                name: "ix_roles_is_administrator",
                schema: "people",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_roles_name",
                schema: "people",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_requisitions_number",
                schema: "inventory",
                table: "requisitions");

            migrationBuilder.DropIndex(
                name: "ix_purchase_stages_request_id_key",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropIndex(
                name: "ix_purchase_requests_node_id",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropIndex(
                name: "ix_purchase_requests_number",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropIndex(
                name: "ix_projects_code",
                schema: "org",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_project_models_code",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropIndex(
                name: "ix_programs_code",
                schema: "org",
                table: "programs");

            migrationBuilder.DropIndex(
                name: "ix_operations_node_id_sequence",
                schema: "production",
                table: "operations");

            migrationBuilder.DropIndex(
                name: "ix_operation_consumables_operation_id_material_id",
                schema: "production",
                table: "operation_consumables");

            migrationBuilder.DropIndex(
                name: "ix_nodes_code",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropIndex(
                name: "ux_nodes_project_root",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropIndex(
                name: "ix_node_materials_node_id_material_id",
                schema: "bom",
                table: "node_materials");

            migrationBuilder.DropIndex(
                name: "ix_materials_code",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropIndex(
                name: "ix_field_definitions_entity_label",
                schema: "custom",
                table: "field_definitions");

            migrationBuilder.DropIndex(
                name: "ix_departments_name",
                schema: "people",
                table: "departments");

            migrationBuilder.DropIndex(
                name: "ix_catalog_options_list_code",
                schema: "inventory",
                table: "catalog_options");

            migrationBuilder.DropIndex(
                name: "ix_attachments_storage_key",
                schema: "files",
                table: "attachments");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "production",
                table: "workstations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "production",
                table: "workstations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "production",
                table: "workstations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "warehouses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "tasks",
                table: "tasks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "tasks",
                table: "tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "tasks",
                table: "tasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "tasks",
                table: "task_progress",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "tasks",
                table: "task_progress",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "tasks",
                table: "task_progress",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "tasks",
                table: "task_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "tasks",
                table: "task_messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "tasks",
                table: "task_messages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "tasks",
                table: "task_events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "tasks",
                table: "task_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "tasks",
                table: "task_events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "procurement",
                table: "suppliers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "procurement",
                table: "suppliers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "procurement",
                table: "suppliers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "procurement",
                table: "supplier_quotes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "procurement",
                table: "supplier_quotes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "procurement",
                table: "supplier_quotes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "procurement",
                table: "supplier_contacts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "procurement",
                table: "supplier_contacts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "procurement",
                table: "supplier_contacts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "stock_movements",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "stock_movements",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "stock_locations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "stock_locations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "stock_locations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "shelves",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "shelves",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "shelves",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "org",
                table: "serial_units",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "org",
                table: "serial_units",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "org",
                table: "serial_units",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "people",
                table: "roles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "people",
                table: "roles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "people",
                table: "roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "requisitions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "requisitions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "requisitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "requisition_lines",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "requisition_lines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "requisition_lines",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "procurement",
                table: "purchase_stages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "procurement",
                table: "purchase_stages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "procurement",
                table: "purchase_stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "procurement",
                table: "purchase_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "procurement",
                table: "purchase_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "procurement",
                table: "purchase_requests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "org",
                table: "projects",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "org",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "org",
                table: "projects",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "org",
                table: "project_models",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "org",
                table: "project_models",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "org",
                table: "project_models",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "org",
                table: "programs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "org",
                table: "programs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "org",
                table: "programs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "production",
                table: "operations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "production",
                table: "operations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "production",
                table: "operations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "production",
                table: "operation_inputs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "production",
                table: "operation_inputs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "production",
                table: "operation_inputs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "production",
                table: "operation_consumables",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "production",
                table: "operation_consumables",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "production",
                table: "operation_consumables",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "bom",
                table: "nodes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "bom",
                table: "nodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "bom",
                table: "nodes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "bom",
                table: "node_materials",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "bom",
                table: "node_materials",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "bom",
                table: "node_materials",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "materials",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "materials",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "materials",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "custom",
                table: "field_definitions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "custom",
                table: "field_definitions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "custom",
                table: "field_definitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "people",
                table: "departments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "people",
                table: "departments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "people",
                table: "departments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "org",
                table: "company_profile",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "org",
                table: "company_profile",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "org",
                table: "company_profile",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "inventory",
                table: "catalog_options",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "inventory",
                table: "catalog_options",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "inventory",
                table: "catalog_options",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "files",
                table: "attachments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by",
                schema: "files",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "files",
                table: "attachments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_workstations_code",
                schema: "production",
                table: "workstations",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_warehouses_code",
                schema: "inventory",
                table: "warehouses",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_number",
                schema: "tasks",
                table: "tasks",
                column: "number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_name",
                schema: "procurement",
                table: "suppliers",
                column: "name",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_stock_locations_material_id_warehouse_id_shelf_id",
                schema: "inventory",
                table: "stock_locations",
                columns: new[] { "material_id", "warehouse_id", "shelf_id" },
                unique: true,
                filter: "is_deleted = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_shelves_warehouse_id_code",
                schema: "inventory",
                table: "shelves",
                columns: new[] { "warehouse_id", "code" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_serial_units_model_id_number",
                schema: "org",
                table: "serial_units",
                columns: new[] { "model_id", "number" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_serial_units_serial",
                schema: "org",
                table: "serial_units",
                column: "serial",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_roles_is_administrator",
                schema: "people",
                table: "roles",
                column: "is_administrator",
                unique: true,
                filter: "(is_administrator) AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                schema: "people",
                table: "roles",
                column: "name",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_number",
                schema: "inventory",
                table: "requisitions",
                column: "number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_stages_request_id_key",
                schema: "procurement",
                table: "purchase_stages",
                columns: new[] { "request_id", "key" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_node_id",
                schema: "procurement",
                table: "purchase_requests",
                column: "node_id",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_requests_number",
                schema: "procurement",
                table: "purchase_requests",
                column: "number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_projects_code",
                schema: "org",
                table: "projects",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_project_models_code",
                schema: "org",
                table: "project_models",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_programs_code",
                schema: "org",
                table: "programs",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_operations_node_id_sequence",
                schema: "production",
                table: "operations",
                columns: new[] { "node_id", "sequence" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_operation_consumables_operation_id_material_id",
                schema: "production",
                table: "operation_consumables",
                columns: new[] { "operation_id", "material_id" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_nodes_code",
                schema: "bom",
                table: "nodes",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ux_nodes_project_root",
                schema: "bom",
                table: "nodes",
                column: "project_id",
                unique: true,
                filter: "(parent_id IS NULL) AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_node_materials_node_id_material_id",
                schema: "bom",
                table: "node_materials",
                columns: new[] { "node_id", "material_id" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_materials_code",
                schema: "inventory",
                table: "materials",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_field_definitions_entity_label",
                schema: "custom",
                table: "field_definitions",
                columns: new[] { "entity", "label" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_departments_name",
                schema: "people",
                table: "departments",
                column: "name",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_options_list_code",
                schema: "inventory",
                table: "catalog_options",
                columns: new[] { "list", "code" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_storage_key",
                schema: "files",
                table: "attachments",
                column: "storage_key",
                unique: true,
                filter: "is_deleted = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_workstations_code",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropIndex(
                name: "ix_warehouses_code",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropIndex(
                name: "ix_tasks_number",
                schema: "tasks",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ix_suppliers_name",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_stock_locations_material_id_warehouse_id_shelf_id",
                schema: "inventory",
                table: "stock_locations");

            migrationBuilder.DropIndex(
                name: "ix_shelves_warehouse_id_code",
                schema: "inventory",
                table: "shelves");

            migrationBuilder.DropIndex(
                name: "ix_serial_units_model_id_number",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropIndex(
                name: "ix_serial_units_serial",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropIndex(
                name: "ix_roles_is_administrator",
                schema: "people",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_roles_name",
                schema: "people",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_requisitions_number",
                schema: "inventory",
                table: "requisitions");

            migrationBuilder.DropIndex(
                name: "ix_purchase_stages_request_id_key",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropIndex(
                name: "ix_purchase_requests_node_id",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropIndex(
                name: "ix_purchase_requests_number",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropIndex(
                name: "ix_projects_code",
                schema: "org",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_project_models_code",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropIndex(
                name: "ix_programs_code",
                schema: "org",
                table: "programs");

            migrationBuilder.DropIndex(
                name: "ix_operations_node_id_sequence",
                schema: "production",
                table: "operations");

            migrationBuilder.DropIndex(
                name: "ix_operation_consumables_operation_id_material_id",
                schema: "production",
                table: "operation_consumables");

            migrationBuilder.DropIndex(
                name: "ix_nodes_code",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropIndex(
                name: "ux_nodes_project_root",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropIndex(
                name: "ix_node_materials_node_id_material_id",
                schema: "bom",
                table: "node_materials");

            migrationBuilder.DropIndex(
                name: "ix_materials_code",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropIndex(
                name: "ix_field_definitions_entity_label",
                schema: "custom",
                table: "field_definitions");

            migrationBuilder.DropIndex(
                name: "ix_departments_name",
                schema: "people",
                table: "departments");

            migrationBuilder.DropIndex(
                name: "ix_catalog_options_list_code",
                schema: "inventory",
                table: "catalog_options");

            migrationBuilder.DropIndex(
                name: "ix_attachments_storage_key",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "warehouses");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "tasks",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "tasks",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "tasks",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "tasks",
                table: "task_progress");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "tasks",
                table: "task_progress");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "tasks",
                table: "task_progress");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "tasks",
                table: "task_messages");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "tasks",
                table: "task_messages");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "tasks",
                table: "task_messages");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "tasks",
                table: "task_events");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "tasks",
                table: "task_events");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "tasks",
                table: "task_events");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "procurement",
                table: "supplier_quotes");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "procurement",
                table: "supplier_quotes");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "procurement",
                table: "supplier_quotes");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "procurement",
                table: "supplier_contacts");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "procurement",
                table: "supplier_contacts");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "procurement",
                table: "supplier_contacts");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "stock_locations");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "stock_locations");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "stock_locations");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "shelves");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "shelves");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "shelves");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "org",
                table: "serial_units");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "people",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "people",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "people",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "requisitions");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "requisitions");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "requisitions");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "requisition_lines");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "requisition_lines");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "requisition_lines");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "org",
                table: "project_models");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "org",
                table: "programs");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "org",
                table: "programs");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "org",
                table: "programs");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "production",
                table: "operation_inputs");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "production",
                table: "operation_inputs");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "production",
                table: "operation_inputs");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "production",
                table: "operation_consumables");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "production",
                table: "operation_consumables");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "production",
                table: "operation_consumables");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "bom",
                table: "node_materials");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "bom",
                table: "node_materials");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "bom",
                table: "node_materials");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "materials");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "custom",
                table: "field_definitions");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "custom",
                table: "field_definitions");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "custom",
                table: "field_definitions");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "people",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "people",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "people",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "org",
                table: "company_profile");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "org",
                table: "company_profile");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "org",
                table: "company_profile");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "inventory",
                table: "catalog_options");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "inventory",
                table: "catalog_options");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "inventory",
                table: "catalog_options");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "deleted_by",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "files",
                table: "attachments");

            migrationBuilder.CreateIndex(
                name: "ix_workstations_code",
                schema: "production",
                table: "workstations",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_warehouses_code",
                schema: "inventory",
                table: "warehouses",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tasks_number",
                schema: "tasks",
                table: "tasks",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_name",
                schema: "procurement",
                table: "suppliers",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_locations_material_id_warehouse_id_shelf_id",
                schema: "inventory",
                table: "stock_locations",
                columns: new[] { "material_id", "warehouse_id", "shelf_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_shelves_warehouse_id_code",
                schema: "inventory",
                table: "shelves",
                columns: new[] { "warehouse_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_serial_units_model_id_number",
                schema: "org",
                table: "serial_units",
                columns: new[] { "model_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_serial_units_serial",
                schema: "org",
                table: "serial_units",
                column: "serial",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_is_administrator",
                schema: "people",
                table: "roles",
                column: "is_administrator",
                unique: true,
                filter: "is_administrator");

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                schema: "people",
                table: "roles",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_requisitions_number",
                schema: "inventory",
                table: "requisitions",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_stages_request_id_key",
                schema: "procurement",
                table: "purchase_stages",
                columns: new[] { "request_id", "key" },
                unique: true);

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
                name: "ix_projects_code",
                schema: "org",
                table: "projects",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_models_code",
                schema: "org",
                table: "project_models",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_programs_code",
                schema: "org",
                table: "programs",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operations_node_id_sequence",
                schema: "production",
                table: "operations",
                columns: new[] { "node_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operation_consumables_operation_id_material_id",
                schema: "production",
                table: "operation_consumables",
                columns: new[] { "operation_id", "material_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nodes_code",
                schema: "bom",
                table: "nodes",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_nodes_project_root",
                schema: "bom",
                table: "nodes",
                column: "project_id",
                unique: true,
                filter: "parent_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_node_materials_node_id_material_id",
                schema: "bom",
                table: "node_materials",
                columns: new[] { "node_id", "material_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_materials_code",
                schema: "inventory",
                table: "materials",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_definitions_entity_label",
                schema: "custom",
                table: "field_definitions",
                columns: new[] { "entity", "label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_departments_name",
                schema: "people",
                table: "departments",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_catalog_options_list_code",
                schema: "inventory",
                table: "catalog_options",
                columns: new[] { "list", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_storage_key",
                schema: "files",
                table: "attachments",
                column: "storage_key",
                unique: true);
        }
    }
}
