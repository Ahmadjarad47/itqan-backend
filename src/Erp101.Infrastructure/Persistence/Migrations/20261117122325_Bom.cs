using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Bom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "bom");

            migrationBuilder.CreateTable(
                name: "nodes",
                schema: "bom",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    discipline = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    decision = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    purchase_unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nodes", x => x.id);
                    table.CheckConstraint("ck_nodes_decision", "decision IS NULL OR decision IN ('make', 'buy')");
                    table.CheckConstraint("ck_nodes_discipline", "discipline IN ('mechanical', 'electrical', 'electronic', 'pneumatic', 'hydraulic', 'software', 'other')");
                    table.CheckConstraint("ck_nodes_purchase_unit_price", "purchase_unit_price IS NULL OR purchase_unit_price >= 0");
                    table.CheckConstraint("ck_nodes_quantity", "quantity > 0");
                    table.CheckConstraint("ck_nodes_unit", "unit IN ('pcs', 'kg', 'm', 'm2', 'l', 'set', 'pack')");
                    table.ForeignKey(
                        name: "fk_nodes_employees_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_nodes_nodes_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_nodes_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_nodes_code",
                schema: "bom",
                table: "nodes",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nodes_owner_id",
                schema: "bom",
                table: "nodes",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_nodes_parent_id",
                schema: "bom",
                table: "nodes",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_nodes_project_id_parent_id",
                schema: "bom",
                table: "nodes",
                columns: new[] { "project_id", "parent_id" });

            migrationBuilder.CreateIndex(
                name: "ux_nodes_project_root",
                schema: "bom",
                table: "nodes",
                column: "project_id",
                unique: true,
                filter: "parent_id IS NULL");

            // Spec 03 §6, B1: projects created before this part get their root (level 0) node, so no project is
            // left without a tree. Same values as a new project's root; discipline mechanical, empty description.
            migrationBuilder.Sql("""
                INSERT INTO bom.nodes (id, project_id, parent_id, code, name, description, discipline, owner_id,
                                       quantity, unit, decision, purchase_unit_price, created_at)
                SELECT gen_random_uuid(), p.id, NULL, p.code, p.name, '', 'mechanical', NULL, 1, 'pcs', 'make', NULL, now()
                FROM org.projects p
                WHERE NOT EXISTS (SELECT 1 FROM bom.nodes n WHERE n.project_id = p.id AND n.parent_id IS NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "nodes",
                schema: "bom");
        }
    }
}
