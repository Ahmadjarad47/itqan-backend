using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LineKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "kind",
                schema: "production",
                table: "lines",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "internal");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lines_kind",
                schema: "production",
                table: "lines",
                sql: "kind IN ('internal', 'external')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_lines_kind",
                schema: "production",
                table: "lines");

            migrationBuilder.DropColumn(
                name: "kind",
                schema: "production",
                table: "lines");
        }
    }
}
