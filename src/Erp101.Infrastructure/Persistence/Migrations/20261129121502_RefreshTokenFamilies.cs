using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RefreshTokenFamilies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "family_id",
                schema: "people",
                table: "refresh_tokens",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "security_stamp",
                schema: "people",
                table: "refresh_tokens",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Each existing token is its own family. Their empty security stamp matches no employee, so everyone signs in once.
            migrationBuilder.Sql("UPDATE people.refresh_tokens SET family_id = id;");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_family_id",
                schema: "people",
                table: "refresh_tokens",
                column: "family_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_family_id",
                schema: "people",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "family_id",
                schema: "people",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "security_stamp",
                schema: "people",
                table: "refresh_tokens");
        }
    }
}
