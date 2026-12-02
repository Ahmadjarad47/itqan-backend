using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductionLinesAndRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_workstations_hourly_rate",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_operations_non_negative",
                schema: "production",
                table: "operations");

            migrationBuilder.AddColumn<Guid>(
                name: "line_id",
                schema: "production",
                table: "workstations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "rates_revision",
                schema: "production",
                table: "workstations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "cost_mode",
                schema: "production",
                table: "operations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "hourly"); // spec 12: every existing operation stays costed by the hour

            migrationBuilder.AddColumn<Guid>(
                name: "group_id",
                schema: "production",
                table: "operations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "lump_unit_cost",
                schema: "production",
                table: "operations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "machine_hourly_rate",
                schema: "production",
                table: "operations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "worker_hourly_rate",
                schema: "production",
                table: "operations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "lines",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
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
                    table.PrimaryKey("pk_lines", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "operation_groups",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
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
                    table.PrimaryKey("pk_operation_groups", x => x.id);
                    table.CheckConstraint("ck_operation_groups_unit_cost", "unit_cost >= 0");
                    table.ForeignKey(
                        name: "fk_operation_groups_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workstation_rates",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    workstation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("pk_workstation_rates", x => x.id);
                    table.CheckConstraint("ck_workstation_rates_rate", "rate >= 0");
                    table.ForeignKey(
                        name: "fk_workstation_rates_workstations_workstation_id",
                        column: x => x.workstation_id,
                        principalSchema: "production",
                        principalTable: "workstations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Spec 12: each station's price becomes its first row of price history (from the baseline date, so it covers every date), and each
            // operation done on the factory floor keeps the price its station had, so no cost changes.
            migrationBuilder.Sql(
                """
                INSERT INTO production.workstation_rates (id, workstation_id, rate, effective_from, is_deleted, created_at)
                SELECT gen_random_uuid(), id, hourly_rate, DATE '2000-01-01', is_deleted, now() FROM production.workstations;

                UPDATE production.operations o SET machine_hourly_rate = w.hourly_rate
                FROM production.workstations w
                WHERE w.id = o.workstation_id AND o.location = 'internal';
                """);

            migrationBuilder.DropColumn(
                name: "hourly_rate",
                schema: "production",
                table: "workstations");

            migrationBuilder.CreateIndex(
                name: "ix_workstations_line_id",
                schema: "production",
                table: "workstations",
                column: "line_id");

            migrationBuilder.CreateIndex(
                name: "ix_operations_group_id",
                schema: "production",
                table: "operations",
                column: "group_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operations_cost_mode",
                schema: "production",
                table: "operations",
                sql: "cost_mode IN ('hourly', 'lump')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operations_non_negative",
                schema: "production",
                table: "operations",
                sql: "company_hourly_rate >= 0 AND lump_unit_cost >= 0 AND machine_hourly_rate >= 0 AND worker_hourly_rate >= 0 AND external_unit_cost >= 0 AND planned_hours >= 0 AND actual_hours >= 0 AND setup_minutes >= 0 AND run_minutes_per_unit >= 0 AND completed_quantity >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_lines_code",
                schema: "production",
                table: "lines",
                column: "code",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_operation_groups_node_id",
                schema: "production",
                table: "operation_groups",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "ix_workstation_rates_workstation_id_effective_from",
                schema: "production",
                table: "workstation_rates",
                columns: new[] { "workstation_id", "effective_from" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.AddForeignKey(
                name: "fk_operations_operation_groups_group_id",
                schema: "production",
                table: "operations",
                column: "group_id",
                principalSchema: "production",
                principalTable: "operation_groups",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_workstations_lines_line_id",
                schema: "production",
                table: "workstations",
                column: "line_id",
                principalSchema: "production",
                principalTable: "lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_operations_operation_groups_group_id",
                schema: "production",
                table: "operations");

            migrationBuilder.DropForeignKey(
                name: "fk_workstations_lines_line_id",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropTable(
                name: "lines",
                schema: "production");

            migrationBuilder.DropTable(
                name: "operation_groups",
                schema: "production");

            migrationBuilder.DropTable(
                name: "workstation_rates",
                schema: "production");

            migrationBuilder.DropIndex(
                name: "ix_workstations_line_id",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropIndex(
                name: "ix_operations_group_id",
                schema: "production",
                table: "operations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_operations_cost_mode",
                schema: "production",
                table: "operations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_operations_non_negative",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "line_id",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropColumn(
                name: "rates_revision",
                schema: "production",
                table: "workstations");

            migrationBuilder.DropColumn(
                name: "cost_mode",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "group_id",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "lump_unit_cost",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "machine_hourly_rate",
                schema: "production",
                table: "operations");

            migrationBuilder.DropColumn(
                name: "worker_hourly_rate",
                schema: "production",
                table: "operations");

            migrationBuilder.AddColumn<decimal>(
                name: "hourly_rate",
                schema: "production",
                table: "workstations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "ck_workstations_hourly_rate",
                schema: "production",
                table: "workstations",
                sql: "hourly_rate >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operations_non_negative",
                schema: "production",
                table: "operations",
                sql: "company_hourly_rate >= 0 AND external_unit_cost >= 0 AND planned_hours >= 0 AND actual_hours >= 0 AND setup_minutes >= 0 AND run_minutes_per_unit >= 0 AND completed_quantity >= 0");
        }
    }
}
