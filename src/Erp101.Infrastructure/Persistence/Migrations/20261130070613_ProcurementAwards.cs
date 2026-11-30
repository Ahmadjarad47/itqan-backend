using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp101.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProcurementAwards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_attachments_owner_type_owner_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.AddColumn<decimal>(
                name: "offered_quantity",
                schema: "procurement",
                table: "supplier_quotes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "rfq_number",
                schema: "procurement",
                table: "supplier_contacts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "skipped",
                schema: "procurement",
                table: "purchase_stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "sub_id",
                schema: "files",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "eta_revisions",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    award_id = table.Column<Guid>(type: "uuid", nullable: true),
                    previous_date = table.Column<DateOnly>(type: "date", nullable: true),
                    new_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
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
                    table.PrimaryKey("pk_eta_revisions", x => x.id);
                    table.ForeignKey(
                        name: "fk_eta_revisions_purchase_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "number_counters",
                schema: "procurement",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    value = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_number_counters", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "purchase_awards",
                schema: "procurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quote_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    po_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    po_date = table.Column<DateOnly>(type: "date", nullable: true),
                    po_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    eta = table.Column<DateOnly>(type: "date", nullable: true),
                    revised_eta = table.Column<DateOnly>(type: "date", nullable: true),
                    arrived_on = table.Column<DateOnly>(type: "date", nullable: true),
                    arrival_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    quality_result = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    quality_date = table.Column<DateOnly>(type: "date", nullable: true),
                    quality_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    corrective_action = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    received_on = table.Column<DateOnly>(type: "date", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_awards", x => x.id);
                    table.CheckConstraint("ck_purchase_awards_quality_result", "quality_result IS NULL OR quality_result IN ('passed', 'failed')");
                    table.CheckConstraint("ck_purchase_awards_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_purchase_awards_purchase_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "procurement",
                        principalTable: "purchase_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_purchase_awards_supplier_quote_quote_id",
                        column: x => x.quote_id,
                        principalSchema: "procurement",
                        principalTable: "supplier_quotes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_purchase_awards_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalSchema: "procurement",
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Spec 11 §2: old requests keep their supplier, price, dates and checks, now on one award each.
            migrationBuilder.Sql(
                """
                UPDATE procurement.supplier_quotes q SET offered_quantity = r.quantity
                FROM procurement.purchase_requests r WHERE r.id = q.request_id;

                WITH numbered AS (
                    SELECT id, EXTRACT(YEAR FROM contacted_at)::int AS year,
                           ROW_NUMBER() OVER (PARTITION BY EXTRACT(YEAR FROM contacted_at) ORDER BY id) AS n
                    FROM procurement.supplier_contacts)
                UPDATE procurement.supplier_contacts c
                SET rfq_number = 'RFQ-' || x.year || '-' || LPAD(x.n::text, GREATEST(3, LENGTH(x.n::text)), '0')
                FROM numbered x WHERE x.id = c.id;

                INSERT INTO procurement.number_counters (key, value)
                SELECT 'RFQ-' || EXTRACT(YEAR FROM contacted_at)::int, COUNT(*)
                FROM procurement.supplier_contacts GROUP BY 1;

                WITH source AS (
                    SELECT r.*, q.supplier_id AS quote_supplier_id,
                           (SELECT s.date FROM procurement.purchase_stages s WHERE s.request_id = r.id AND s.key = 'po-created' AND s.done) AS po_on,
                           (SELECT s.date FROM procurement.purchase_stages s WHERE s.request_id = r.id AND s.key = 'delivered' AND s.done) AS delivered_on,
                           (SELECT s.date FROM procurement.purchase_stages s WHERE s.request_id = r.id AND s.key = 'quality-control' AND s.done) AS checked_on,
                           (SELECT s.date FROM procurement.purchase_stages s WHERE s.request_id = r.id AND s.key = 'warehouse-receipt' AND s.done) AS stocked_on
                    FROM procurement.purchase_requests r
                    JOIN procurement.supplier_quotes q ON q.id = r.chosen_quote_id AND q.request_id = r.id AND NOT q.is_deleted),
                numbered AS (
                    SELECT id, ROW_NUMBER() OVER (PARTITION BY EXTRACT(YEAR FROM po_on) ORDER BY number) AS n
                    FROM source WHERE po_on IS NOT NULL)
                INSERT INTO procurement.purchase_awards (
                    id, request_id, quote_id, supplier_id, quantity, po_number, po_date, po_note, eta, revised_eta, arrived_on, arrival_note,
                    quality_result, quality_date, quality_note, corrective_action, received_on, is_deleted, deleted_at, deleted_by)
                SELECT gen_random_uuid(), s.id, s.chosen_quote_id, s.quote_supplier_id, s.quantity,
                       CASE WHEN s.po_on IS NULL THEN NULL
                            ELSE 'PO-' || EXTRACT(YEAR FROM s.po_on)::int || '-' || LPAD(n.n::text, GREATEST(3, LENGTH(n.n::text)), '0') END,
                       s.po_on, '', s.eta, s.revised_eta, s.delivered_on, '',
                       s.quality_result, s.checked_on, '', s.corrective_action, s.stocked_on, s.is_deleted, s.deleted_at, s.deleted_by
                FROM source s LEFT JOIN numbered n ON n.id = s.id;

                INSERT INTO procurement.number_counters (key, value)
                SELECT 'PO-' || EXTRACT(YEAR FROM po_date)::int, COUNT(*)
                FROM procurement.purchase_awards WHERE po_number IS NOT NULL GROUP BY 1;

                UPDATE files.attachments f SET sub_id = a.id
                FROM procurement.purchase_awards a
                WHERE f.owner_type = 'purchase' AND f.owner_id = a.request_id AND f.sub_key IN ('po-created', 'delivered', 'quality-control');
                """);

            migrationBuilder.DropColumn(
                name: "chosen_quote_id",
                schema: "procurement",
                table: "purchase_requests");

            migrationBuilder.AddCheckConstraint(
                name: "ck_supplier_quotes_offered_quantity",
                schema: "procurement",
                table: "supplier_quotes",
                sql: "offered_quantity > 0");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_contacts_rfq_number",
                schema: "procurement",
                table: "supplier_contacts",
                column: "rfq_number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_owner_type_owner_id_sub_key_sub_id",
                schema: "files",
                table: "attachments",
                columns: new[] { "owner_type", "owner_id", "sub_key", "sub_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_attachments_sub_id_needs_stage",
                schema: "files",
                table: "attachments",
                sql: "sub_id IS NULL OR sub_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_eta_revisions_request_id",
                schema: "procurement",
                table: "eta_revisions",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_awards_po_number",
                schema: "procurement",
                table: "purchase_awards",
                column: "po_number",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_awards_quote_id",
                schema: "procurement",
                table: "purchase_awards",
                column: "quote_id",
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_awards_request_id",
                schema: "procurement",
                table: "purchase_awards",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_awards_supplier_id",
                schema: "procurement",
                table: "purchase_awards",
                column: "supplier_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eta_revisions",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "number_counters",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "purchase_awards",
                schema: "procurement");

            migrationBuilder.DropCheckConstraint(
                name: "ck_supplier_quotes_offered_quantity",
                schema: "procurement",
                table: "supplier_quotes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_contacts_rfq_number",
                schema: "procurement",
                table: "supplier_contacts");

            migrationBuilder.DropIndex(
                name: "ix_attachments_owner_type_owner_id_sub_key_sub_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_attachments_sub_id_needs_stage",
                schema: "files",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "offered_quantity",
                schema: "procurement",
                table: "supplier_quotes");

            migrationBuilder.DropColumn(
                name: "rfq_number",
                schema: "procurement",
                table: "supplier_contacts");

            migrationBuilder.DropColumn(
                name: "skipped",
                schema: "procurement",
                table: "purchase_stages");

            migrationBuilder.DropColumn(
                name: "sub_id",
                schema: "files",
                table: "attachments");

            migrationBuilder.AddColumn<Guid>(
                name: "chosen_quote_id",
                schema: "procurement",
                table: "purchase_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_owner_type_owner_id",
                schema: "files",
                table: "attachments",
                columns: new[] { "owner_type", "owner_id" });
        }
    }
}
