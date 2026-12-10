using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FileTypeRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "file_type_rules",
                schema: "files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    extensions = table.Column<string[]>(type: "text[]", nullable: false),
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
                    table.PrimaryKey("pk_file_type_rules", x => x.id);
                    table.CheckConstraint("ck_file_type_rules_kind", "kind IN ('drawing2d', 'model3d', 'quality', 'document')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_file_type_rules_kind",
                schema: "files",
                table: "file_type_rules",
                column: "kind",
                unique: true,
                filter: "is_deleted = false");

            // Seed: today's built-in lists (spec 17). Fixed ids, so an existing database gets the same rows on upgrade.
            var seededAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
            migrationBuilder.InsertData(
                schema: "files",
                table: "file_type_rules",
                columns: new[] { "id", "kind", "extensions", "is_deleted", "created_at" },
                values: new object[,]
                {
                    { new Guid("01970000-0000-7000-8017-000000000001"), "drawing2d", new[] { "pdf", "dxf", "dwg" }, false, seededAt },
                    { new Guid("01970000-0000-7000-8017-000000000002"), "model3d", new[] { "step", "stp", "iges", "igs", "sldprt" }, false, seededAt },
                    { new Guid("01970000-0000-7000-8017-000000000003"), "quality", new[] { "pdf", "docx", "xlsx" }, false, seededAt },
                    { new Guid("01970000-0000-7000-8017-000000000004"), "document", new[] { "pdf", "docx", "xlsx", "png", "jpg", "zip" }, false, seededAt },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "file_type_rules",
                schema: "files");
        }
    }
}
