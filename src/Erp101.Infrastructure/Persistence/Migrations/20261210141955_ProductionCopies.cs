using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductionCopies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "copy_number",
                schema: "org",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kind",
                schema: "org",
                table: "projects",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "template");

            migrationBuilder.AddColumn<Guid>(
                name: "source_project_id",
                schema: "org",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "current_version_id",
                schema: "bom",
                table: "nodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_projects_kind",
                schema: "org",
                table: "projects",
                column: "kind");

            migrationBuilder.CreateIndex(
                name: "ix_projects_source_project_id_copy_number",
                schema: "org",
                table: "projects",
                columns: new[] { "source_project_id", "copy_number" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_kind",
                schema: "org",
                table: "projects",
                sql: "kind IN ('template', 'production')");

            migrationBuilder.AddForeignKey(
                name: "fk_projects_projects_source_project_id",
                schema: "org",
                table: "projects",
                column: "source_project_id",
                principalSchema: "org",
                principalTable: "projects",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            // Spec 19, K1: every variable component gets its highest-numbered active version as current.
            migrationBuilder.Sql(@"
                UPDATE bom.nodes n
                SET current_version_id = (
                    SELECT v.id FROM bom.node_versions v
                    WHERE v.node_id = n.id AND v.retired = false AND v.is_deleted = false
                    ORDER BY v.number DESC LIMIT 1)
                WHERE n.variability = 'variable' AND n.is_deleted = false;");

            // Only in the database, not in the EF model: a node and its versions point at each other, which EF cannot order when both are
            // inserted by one save (the production copy). DEFERRABLE INITIALLY DEFERRED: checked at commit, after both rows exist.
            migrationBuilder.Sql(@"
                ALTER TABLE bom.nodes
                ADD CONSTRAINT fk_nodes_node_versions_current_version_id
                FOREIGN KEY (current_version_id) REFERENCES bom.node_versions (id)
                ON DELETE SET NULL DEFERRABLE INITIALLY DEFERRED;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_nodes_node_versions_current_version_id",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropForeignKey(
                name: "fk_projects_projects_source_project_id",
                schema: "org",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_projects_kind",
                schema: "org",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_projects_source_project_id_copy_number",
                schema: "org",
                table: "projects");

            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_kind",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "copy_number",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "kind",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "source_project_id",
                schema: "org",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "current_version_id",
                schema: "bom",
                table: "nodes");
        }
    }
}
