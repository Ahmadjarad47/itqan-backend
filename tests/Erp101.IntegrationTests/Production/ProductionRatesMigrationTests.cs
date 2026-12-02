using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Erp101.IntegrationTests.Production;

/// <summary>Spec 12, scenario 1: after the migration every operation costs what it did, and each station has its price as its first rate.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProductionRatesMigrationTests(ApiFactory factory)
{
    private const string Database = "erp101_rates_backfill";

    [Fact]
    public async Task Station_prices_become_rate_history_and_floor_operations_keep_their_price()
    {
        await using (var server = new NpgsqlConnection(factory.DatabaseConnectionString))
        {
            await server.OpenAsync();
            await using var create = new NpgsqlCommand($"DROP DATABASE IF EXISTS {Database}", server);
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
        await migrator.MigrateAsync("ProcurementAwards");

        // The references (department, component) are left out on purpose: the migration only reads these two tables.
        await using (var seed = new NpgsqlConnection(connection))
        {
            await seed.OpenAsync();
            await using var command = new NpgsqlCommand(
                """
                SET session_replication_role = replica;

                INSERT INTO production.workstations (id, code, name, hourly_rate, department_id, is_deleted, created_at)
                VALUES ('aaaaaaaa-0000-0000-0000-000000000001', 'WS-1', 'Lathe', 45.5, '00000000-0000-0000-0000-000000000001', false, now());

                INSERT INTO production.operations
                  (id, node_id, sequence, name, description, location, workstation_id, company_hourly_rate, subcontractor, external_unit_cost,
                   earliest_start, latest_finish, planned_hours, actual_hours, setup_minutes, run_minutes_per_unit, instructions, progress_mode,
                   progress_percent, completed_quantity, completed, on_time, delay_reason, qc_status, qc_note, inputs_revision, is_deleted, created_at)
                VALUES
                  ('bbbbbbbb-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000009', 10, 'turn', '', 'internal',
                   'aaaaaaaa-0000-0000-0000-000000000001', 0, '', 0, '2026-01-01', '2026-01-02', 8, 0, 60, 30, '', 'percent', 0, 0, false, true,
                   '', 'pending', '', 0, false, now()),
                  ('bbbbbbbb-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000009', 20, 'paint', '', 'external',
                   NULL, 0, 'Acme', 12, '2026-01-03', '2026-01-04', 8, 0, 0, 0, '', 'percent', 0, 0, false, true,
                   '', 'pending', '', 0, false, now());
                """,
                seed);
            await command.ExecuteNonQueryAsync();
        }

        await migrator.MigrateAsync();

        Assert.Equal("45.5000|2000-01-01", await ScalarAsync(connection, "SELECT rate::text || '|' || effective_from::text FROM production.workstation_rates"));
        Assert.Equal(
            "45.5000|0.0000|hourly",
            await ScalarAsync(connection, "SELECT machine_hourly_rate::text || '|' || worker_hourly_rate::text || '|' || cost_mode FROM production.operations WHERE sequence = 10"));
        Assert.Equal(
            "0.0000|hourly",
            await ScalarAsync(connection, "SELECT machine_hourly_rate::text || '|' || cost_mode FROM production.operations WHERE sequence = 20")); // not on the floor: no machine price
        Assert.Equal("0", await ScalarAsync(connection, "SELECT count(*)::text FROM information_schema.columns WHERE table_schema = 'production' AND table_name = 'workstations' AND column_name = 'hourly_rate'"));
    }

    private static async Task<string?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (await command.ExecuteScalarAsync())?.ToString();
    }
}
