using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:CollationDefinition:natural_text", "und-u-kn-true,und-u-kn-true,icu,True");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                schema: "inventory",
                table: "materials",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                collation: "natural_text",
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_date_at",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "date", "at" },
                descending: new bool[0],
                filter: "is_deleted = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_stock_movements_date_at",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:CollationDefinition:natural_text", "und-u-kn-true,und-u-kn-true,icu,True");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                schema: "inventory",
                table: "materials",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldCollation: "natural_text");
        }
    }
}
