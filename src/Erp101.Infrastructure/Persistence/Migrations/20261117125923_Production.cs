using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Production : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "production");

            migrationBuilder.CreateTable(
                name: "workstations",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    hourly_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    department_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workstations", x => x.id);
                    table.CheckConstraint("ck_workstations_hourly_rate", "hourly_rate >= 0");
                    table.ForeignKey(
                        name: "fk_workstations_departments_department_id",
                        column: x => x.department_id,
                        principalSchema: "people",
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operations",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    location = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    workstation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true),
                    company_hourly_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    subcontractor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    external_unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    earliest_start = table.Column<DateOnly>(type: "date", nullable: false),
                    latest_finish = table.Column<DateOnly>(type: "date", nullable: false),
                    planned_hours = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    actual_hours = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    setup_minutes = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    run_minutes_per_unit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    instructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    progress_mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    progress_percent = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    completed_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    completed = table.Column<bool>(type: "boolean", nullable: false),
                    actual_finish = table.Column<DateOnly>(type: "date", nullable: true),
                    on_time = table.Column<bool>(type: "boolean", nullable: false),
                    delay_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    qc_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    qc_note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    rework_sequence = table.Column<int>(type: "integer", nullable: true),
                    inputs_revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operations", x => x.id);
                    table.CheckConstraint("ck_operations_location", "location IN ('internal', 'company', 'external')");
                    table.CheckConstraint("ck_operations_non_negative", "company_hourly_rate >= 0 AND external_unit_cost >= 0 AND planned_hours >= 0 AND actual_hours >= 0 AND setup_minutes >= 0 AND run_minutes_per_unit >= 0 AND completed_quantity >= 0");
                    table.CheckConstraint("ck_operations_progress", "progress_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_operations_progress_mode", "progress_mode IN ('percent', 'quantity')");
                    table.CheckConstraint("ck_operations_qc_status", "qc_status IN ('pending', 'passed', 'rejected')");
                    table.CheckConstraint("ck_operations_sequence", "sequence >= 1");
                    table.CheckConstraint("ck_operations_window", "earliest_start <= latest_finish");
                    table.ForeignKey(
                        name: "fk_operations_departments_department_id",
                        column: x => x.department_id,
                        principalSchema: "people",
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_operations_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_operations_workstations_workstation_id",
                        column: x => x.workstation_id,
                        principalSchema: "production",
                        principalTable: "workstations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operation_inputs",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ref_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_operation_inputs", x => x.id);
                    table.CheckConstraint("ck_operation_inputs_kind", "kind IN ('component', 'operation')");
                    table.CheckConstraint("ck_operation_inputs_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_operation_inputs_operations_operation_id",
                        column: x => x.operation_id,
                        principalSchema: "production",
                        principalTable: "operations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_operation_inputs_operation_id",
                schema: "production",
                table: "operation_inputs",
                column: "operation_id");

            migrationBuilder.CreateIndex(
                name: "ix_operation_inputs_ref_id",
                schema: "production",
                table: "operation_inputs",
                column: "ref_id");

            migrationBuilder.CreateIndex(
                name: "ix_operations_department_id",
                schema: "production",
                table: "operations",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_operations_earliest_start_latest_finish",
                schema: "production",
                table: "operations",
                columns: new[] { "earliest_start", "latest_finish" });

            migrationBuilder.CreateIndex(
                name: "ix_operations_node_id_sequence",
                schema: "production",
                table: "operations",
                columns: new[] { "node_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operations_workstation_id",
                schema: "production",
                table: "operations",
                column: "workstation_id");

            migrationBuilder.CreateIndex(
                name: "ix_workstations_code",
                schema: "production",
                table: "workstations",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_workstations_department_id",
                schema: "production",
                table: "workstations",
                column: "department_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "operation_inputs",
                schema: "production");

            migrationBuilder.DropTable(
                name: "operations",
                schema: "production");

            migrationBuilder.DropTable(
                name: "workstations",
                schema: "production");
        }
    }
}
