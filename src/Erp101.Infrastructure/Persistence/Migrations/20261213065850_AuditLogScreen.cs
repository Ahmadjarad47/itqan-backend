using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditLogScreen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_roles_permissions_known",
                schema: "people",
                table: "roles");

            migrationBuilder.AddCheckConstraint(
                name: "ck_roles_permissions_known",
                schema: "people",
                table: "roles",
                sql: "permissions <@ ARRAY['dashboard.view', 'projects.view', 'projects.manage', 'bom.edit', 'bom.decide', 'costing.view', 'costing.simulate', 'procurement.view', 'procurement.manage', 'suppliers.manage', 'inventory.view', 'inventory.manage', 'warehouses.manage', 'production.view', 'routing.edit', 'tasks.manage', 'tasks.own', 'admin.roles', 'admin.users', 'admin.fields', 'admin.audit']::text[]");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_at",
                schema: "public",
                table: "audit_log",
                column: "at");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_entity_at",
                schema: "public",
                table: "audit_log",
                columns: new[] { "entity", "at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_roles_permissions_known",
                schema: "people",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_audit_log_at",
                schema: "public",
                table: "audit_log");

            migrationBuilder.DropIndex(
                name: "ix_audit_log_entity_at",
                schema: "public",
                table: "audit_log");

            migrationBuilder.AddCheckConstraint(
                name: "ck_roles_permissions_known",
                schema: "people",
                table: "roles",
                sql: "permissions <@ ARRAY['dashboard.view', 'projects.view', 'projects.manage', 'bom.edit', 'bom.decide', 'costing.view', 'costing.simulate', 'procurement.view', 'procurement.manage', 'suppliers.manage', 'inventory.view', 'inventory.manage', 'warehouses.manage', 'production.view', 'routing.edit', 'tasks.manage', 'tasks.own', 'admin.roles', 'admin.users', 'admin.fields']::text[]");
        }
    }
}
