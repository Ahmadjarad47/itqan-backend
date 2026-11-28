using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Pictures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_kind",
                schema: "files",
                table: "attachments");

            migrationBuilder.AddColumn<Guid>(
                name: "image_id",
                schema: "bom",
                table: "nodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_nodes_image_id",
                schema: "bom",
                table: "nodes",
                column: "image_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_image_only_on_nodes",
                schema: "files",
                table: "attachments",
                sql: "kind <> 'image' OR owner_type = 'bom-node'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_kind",
                schema: "files",
                table: "attachments",
                sql: "kind IN ('drawing2d', 'model3d', 'quality', 'document', 'image')");

            migrationBuilder.AddForeignKey(
                name: "fk_nodes_attachments_image_id",
                schema: "bom",
                table: "nodes",
                column: "image_id",
                principalSchema: "files",
                principalTable: "attachments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_nodes_attachments_image_id",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropIndex(
                name: "ix_nodes_image_id",
                schema: "bom",
                table: "nodes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_image_only_on_nodes",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_kind",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "image_id",
                schema: "bom",
                table: "nodes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_kind",
                schema: "files",
                table: "attachments",
                sql: "kind IN ('drawing2d', 'model3d', 'quality', 'document')");
        }
    }
}
