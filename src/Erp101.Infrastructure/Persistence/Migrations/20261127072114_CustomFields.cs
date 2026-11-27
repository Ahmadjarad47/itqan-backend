using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "custom");

            migrationBuilder.AddColumn<string>(
                name: "custom_fields",
                schema: "procurement",
                table: "suppliers",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "custom_fields",
                schema: "procurement",
                table: "purchase_requests",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "custom_fields",
                schema: "production",
                table: "operations",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "custom_fields",
                schema: "bom",
                table: "nodes",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "custom_fields",
                schema: "inventory",
                table: "materials",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.CreateTable(
                name: "field_definitions",
                schema: "custom",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    required = table.Column<bool>(type: "boolean", nullable: false),
                    placeholder = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    show_in_list = table.Column<bool>(type: "boolean", nullable: false),
                    options = table.Column<string[]>(type: "text[]", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_field_definitions", x => x.id);
                    table.CheckConstraint("ck_field_definitions_entity", "entity IN ('bom-node', 'supplier', 'purchase', 'material', 'operation')");
                    table.CheckConstraint("ck_field_definitions_options", "(type IN ('select', 'multiselect') AND cardinality(options) BETWEEN 1 AND 50) OR (type NOT IN ('select', 'multiselect') AND cardinality(options) = 0)");
                    table.CheckConstraint("ck_field_definitions_position", "position >= 1");
                    table.CheckConstraint("ck_field_definitions_type", "type IN ('text', 'textarea', 'number', 'date', 'select', 'multiselect', 'checkbox', 'url')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_field_definitions_entity_label",
                schema: "custom",
                table: "field_definitions",
                columns: new[] { "entity", "label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_field_definitions_entity_position",
                schema: "custom",
                table: "field_definitions",
                columns: new[] { "entity", "position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "field_definitions",
                schema: "custom");

            migrationBuilder.DropColumn(
                name: "custom_fields",
                schema: "procurement",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "custom_fields",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.DropColumn(
                name: "custom_fields",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "custom_fields",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "custom_fields",
                schema: "inventory",
                table: "materials");
        }
    }
}
