using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ComponentFolders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "folder_id",
                schema: "files",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "preview_key",
                schema: "files",
                table: "attachments",
                type: "character varying(220)",
                maxLength: 220,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "preview_status",
                schema: "files",
                table: "attachments",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "none");

            migrationBuilder.CreateTable(
                name: "folders",
                schema: "files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    name_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true, computedColumnSql: "lower(name)", stored: true),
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
                    table.PrimaryKey("pk_folders", x => x.id);
                    table.CheckConstraint("ck_folders_owner_type", "owner_type = 'bom-node'");
                    table.ForeignKey(
                        name: "fk_folders_folders_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "files",
                        principalTable: "folders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_attachments_folder_id",
                schema: "files",
                table: "attachments",
                column: "folder_id");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_owner_id_folder_id",
                schema: "files",
                table: "attachments",
                columns: new[] { "owner_id", "folder_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_folder_only_on_nodes",
                schema: "files",
                table: "attachments",
                sql: "folder_id IS NULL OR owner_type = 'bom-node'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_preview_status",
                schema: "files",
                table: "attachments",
                sql: "preview_status IN ('none', 'pending', 'ready', 'failed')");

            migrationBuilder.CreateIndex(
                name: "ix_folders_owner_type_owner_id",
                schema: "files",
                table: "folders",
                columns: new[] { "owner_type", "owner_id" });

            migrationBuilder.CreateIndex(
                name: "ix_folders_parent_id",
                schema: "files",
                table: "folders",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ux_folders_siblings",
                schema: "files",
                table: "folders",
                columns: new[] { "owner_id", "parent_id", "name_key" },
                unique: true,
                filter: "is_deleted = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_folders_folder_id",
                schema: "files",
                table: "attachments",
                column: "folder_id",
                principalSchema: "files",
                principalTable: "folders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // D6 (spec 18): every component with files gets one folder per old section that has files, and each file moves into the folder of
            // its kind. Pictures (kind 'image') stay outside folders. No file, size or object key changes.
            migrationBuilder.Sql(
                """
                INSERT INTO files.folders (id, owner_type, owner_id, parent_id, name, is_deleted, created_at)
                SELECT gen_random_uuid(), 'bom-node', s.owner_id, NULL, s.name, false, now()
                FROM (
                    SELECT DISTINCT a.owner_id,
                        CASE a.kind
                            WHEN 'drawing2d' THEN 'رسم ثنائي الأبعاد'
                            WHEN 'model3d' THEN 'نموذج ثلاثي الأبعاد'
                            WHEN 'quality' THEN 'استمارة مراقبة الجودة'
                            ELSE 'مستندات'
                        END AS name
                    FROM files.attachments a
                    WHERE a.owner_type = 'bom-node' AND a.is_deleted = false AND a.kind IN ('drawing2d', 'model3d', 'quality', 'document')
                ) s;
                """);

            migrationBuilder.Sql(
                """
                UPDATE files.attachments a
                SET folder_id = f.id
                FROM files.folders f
                WHERE a.owner_type = 'bom-node' AND a.is_deleted = false AND a.kind IN ('drawing2d', 'model3d', 'quality', 'document')
                  AND f.owner_id = a.owner_id AND f.parent_id IS NULL AND f.is_deleted = false
                  AND f.name = CASE a.kind
                        WHEN 'drawing2d' THEN 'رسم ثنائي الأبعاد'
                        WHEN 'model3d' THEN 'نموذج ثلاثي الأبعاد'
                        WHEN 'quality' THEN 'استمارة مراقبة الجودة'
                        ELSE 'مستندات'
                    END;
                """);

            // V1: existing DWG files are converted after the deploy.
            migrationBuilder.Sql(
                """
                UPDATE files.attachments SET preview_status = 'pending' WHERE is_deleted = false AND lower(file_name) LIKE '%.dwg';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_folders_folder_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropTable(
                name: "folders",
                schema: "files");

            migrationBuilder.DropIndex(
                name: "ix_attachments_folder_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropIndex(
                name: "ix_attachments_owner_id_folder_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_folder_only_on_nodes",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_preview_status",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "folder_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "preview_key",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "preview_status",
                schema: "files",
                table: "attachments");
        }
    }
}
