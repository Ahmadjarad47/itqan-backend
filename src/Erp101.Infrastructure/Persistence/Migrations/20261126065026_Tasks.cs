using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Tasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tasks");

            migrationBuilder.CreateTable(
                name: "tasks",
                schema: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kind = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: true),
                    node_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_stage = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    department_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assignee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    archived = table.Column<bool>(type: "boolean", nullable: false),
                    seen_by_assignee = table.Column<bool>(type: "boolean", nullable: false),
                    reject_reason = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    reject_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    target_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tasks", x => x.id);
                    table.CheckConstraint("ck_tasks_dates", "end_date >= start_date");
                    table.CheckConstraint("ck_tasks_kind", "kind IN ('operation', 'purchase', 'custom')");
                    table.CheckConstraint("ck_tasks_links", "(kind = 'operation' AND node_id IS NOT NULL AND operation_id IS NOT NULL AND purchase_id IS NULL AND purchase_stage IS NULL) OR (kind = 'purchase' AND node_id IS NOT NULL AND purchase_id IS NOT NULL AND purchase_stage IS NOT NULL AND operation_id IS NULL) OR (kind = 'custom' AND operation_id IS NULL AND purchase_id IS NULL AND purchase_stage IS NULL AND title <> '')");
                    table.CheckConstraint("ck_tasks_purchase_stage", "purchase_stage IS NULL OR purchase_stage IN ('technical-info', 'market-research', 'rfq-sent', 'options-presented', 'mcdm-decision', 'po-created', 'lead-time', 'delivered', 'quality-control', 'warehouse-receipt')");
                    table.CheckConstraint("ck_tasks_reject_reason", "reject_reason IS NULL OR reject_reason IN ('time', 'department', 'other')");
                    table.CheckConstraint("ck_tasks_status", "status IN ('sent', 'accepted', 'rejected', 'active', 'completed')");
                    table.CheckConstraint("ck_tasks_target", "target_quantity > 0");
                    table.ForeignKey(
                        name: "fk_tasks_departments_department_id",
                        column: x => x.department_id,
                        principalSchema: "people",
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tasks_employees_assignee_id",
                        column: x => x.assignee_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tasks_employees_created_by_id",
                        column: x => x.created_by_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_tasks_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "bom",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tasks_operations_operation_id",
                        column: x => x.operation_id,
                        principalSchema: "production",
                        principalTable: "operations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tasks_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "org",
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tasks_purchase_requests_purchase_id",
                        column: x => x.purchase_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_chat_reads",
                schema: "tasks",
                columns: table => new
                {
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_task_chat_reads", x => new { x.task_id, x.employee_id });
                    table.ForeignKey(
                        name: "fk_task_chat_reads_employees_employee_id",
                        column: x => x.employee_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_task_chat_reads_tasks_task_id",
                        column: x => x.task_id,
                        principalSchema: "tasks",
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_events",
                schema: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_task_events", x => x.id);
                    table.CheckConstraint("ck_task_events_status", "status IN ('sent', 'accepted', 'rejected', 'active', 'completed')");
                    table.ForeignKey(
                        name: "fk_task_events_employees_by_id",
                        column: x => x.by_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_task_events_tasks_task_id",
                        column: x => x.task_id,
                        principalSchema: "tasks",
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_messages",
                schema: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_task_messages", x => x.id);
                    table.CheckConstraint("ck_task_messages_text", "length(text) BETWEEN 1 AND 2000");
                    table.ForeignKey(
                        name: "fk_task_messages_employees_author_id",
                        column: x => x.author_id,
                        principalSchema: "people",
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_task_messages_tasks_task_id",
                        column: x => x.task_id,
                        principalSchema: "tasks",
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_progress",
                schema: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    quality_ok = table.Column<bool>(type: "boolean", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_task_progress", x => x.id);
                    table.CheckConstraint("ck_task_progress_quantity", "completed_quantity >= 0");
                    table.ForeignKey(
                        name: "fk_task_progress_tasks_task_id",
                        column: x => x.task_id,
                        principalSchema: "tasks",
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_task_chat_reads_employee_id",
                schema: "tasks",
                table: "task_chat_reads",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_events_by_id",
                schema: "tasks",
                table: "task_events",
                column: "by_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_events_task_id",
                schema: "tasks",
                table: "task_events",
                column: "task_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_messages_author_id",
                schema: "tasks",
                table: "task_messages",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_messages_task_id_at",
                schema: "tasks",
                table: "task_messages",
                columns: new[] { "task_id", "at" });

            migrationBuilder.CreateIndex(
                name: "ix_task_progress_task_id",
                schema: "tasks",
                table: "task_progress",
                column: "task_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_assignee_id_status",
                schema: "tasks",
                table: "tasks",
                columns: new[] { "assignee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_tasks_created_by_id",
                schema: "tasks",
                table: "tasks",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_department_id",
                schema: "tasks",
                table: "tasks",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_node_id",
                schema: "tasks",
                table: "tasks",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_number",
                schema: "tasks",
                table: "tasks",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tasks_operation_id",
                schema: "tasks",
                table: "tasks",
                column: "operation_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_project_id",
                schema: "tasks",
                table: "tasks",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_purchase_id",
                schema: "tasks",
                table: "tasks",
                column: "purchase_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "task_chat_reads",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "task_events",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "task_messages",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "task_progress",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "tasks",
                schema: "tasks");
        }
    }
}
