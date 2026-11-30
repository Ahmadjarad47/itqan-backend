using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Erp101.IntegrationTests.Procurement;

/// <summary>Spec 11, scenario 10: a part 06 request keeps its supplier, price, dates and checks on one award after the migration.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProcurementAwardsMigrationTests(ApiFactory factory)
{
    private const string Database = "erp101_awards_backfill";

    [Fact]
    public async Task Old_requests_move_onto_an_award_with_numbers_and_files()
    {
        await using (var server = new NpgsqlConnection(factory.DatabaseConnectionString))
        {
            await server.OpenAsync();
            await using var create = new NpgsqlCommand($"DROP DATABASE IF EXISTS {Database}; ", server);
            await create.ExecuteNonQueryAsync();
            create.CommandText = $"CREATE DATABASE {Database}";
            await create.ExecuteNonQueryAsync();
        }

        var connection = new NpgsqlConnectionStringBuilder(factory.DatabaseConnectionString) { Database = Database }.ConnectionString;
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "public"))
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new ApplicationDbContext(options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("StockMovementDocumentIndex");

        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO procurement.suppliers (id, name, category, rating, contact_person, phone, email, city, custom_fields, is_deleted, created_at)
            VALUES ('11111111-1111-1111-1111-111111111111', 'S', 'c', 4, '', '', '', '', '{{}}', false, now());

            INSERT INTO procurement.purchase_requests
              (id, number, title, quantity, unit, priority, corrective_action, mcdm, revision, custom_fields, chosen_quote_id, supplier_id,
               unit_price, eta, quality_result, is_deleted, created_at)
            VALUES ('22222222-2222-2222-2222-222222222222', 'PR-2026-001', 'T', 5, 'pcs', 'normal', '', '{{"criteria":[],"scores":{{}}}}', 1, '{{}}',
               '33333333-3333-3333-3333-333333333333', '11111111-1111-1111-1111-111111111111', 8, '2026-05-01', 'passed', false, now());

            INSERT INTO procurement.supplier_quotes
              (id, request_id, supplier_id, unit_price, lead_time_days, shipping_cost, payment_terms, warranty, channel, note, is_deleted)
            VALUES ('33333333-3333-3333-3333-333333333333', '22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111',
               8, 7, 0, '', '', 'email', '', false);

            INSERT INTO procurement.supplier_contacts (id, request_id, supplier_id, contacted_at, channel, note, replied, is_deleted)
            VALUES ('44444444-4444-4444-4444-444444444444', '22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111',
               '2026-03-02', 'email', '', true, false);

            INSERT INTO procurement.purchase_stages (id, request_id, key, position, done, date, note, is_deleted)
            SELECT gen_random_uuid(), '22222222-2222-2222-2222-222222222222', k.key, k.position, k.position <= 8,
                   CASE WHEN k.position <= 8 THEN DATE '2026-04-01' + k.position::int END, '', false
            FROM unnest(ARRAY['technical-info','market-research','rfq-sent','options-presented','mcdm-decision','po-created','lead-time',
                              'delivered','quality-control','warehouse-receipt']) WITH ORDINALITY AS k(key, position);

            INSERT INTO files.attachments
              (id, owner_type, owner_id, sub_key, kind, file_name, content_type, size, storage_key, is_deleted, created_at)
            VALUES (gen_random_uuid(), 'purchase', '22222222-2222-2222-2222-222222222222', 'po-created', 'document', 'po.pdf',
               'application/pdf', 1, 'purchase/x/y', false, now());
            """);

        await migrator.MigrateAsync();

        var award = await ScalarAsync(connection,
            """
            SELECT concat_ws('|', quantity::int, po_number, po_date, eta, arrived_on, quality_result, received_on IS NULL)
            FROM procurement.purchase_awards
            """);
        Assert.Equal("5|PO-2026-001|2026-04-07|2026-05-01|2026-04-09|passed|t", award);
        Assert.Equal("RFQ-2026-001", await ScalarAsync(connection, "SELECT rfq_number FROM procurement.supplier_contacts"));
        Assert.Equal("5", await ScalarAsync(connection, "SELECT offered_quantity::int::text FROM procurement.supplier_quotes"));
        Assert.Equal(
            "PO-2026:1,RFQ-2026:1",
            await ScalarAsync(connection, "SELECT string_agg(key || ':' || value, ',' ORDER BY key) FROM procurement.number_counters"));
        Assert.Equal("t", await ScalarAsync(connection,
            "SELECT (f.sub_id = a.id)::text::char FROM files.attachments f, procurement.purchase_awards a"));
    }

    private static async Task<string?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (await command.ExecuteScalarAsync())?.ToString();
    }
}
