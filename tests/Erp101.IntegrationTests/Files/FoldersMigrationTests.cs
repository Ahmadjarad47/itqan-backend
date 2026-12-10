using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 18 §7 and D6: after the ComponentFolders migration every component file sits in the folder of its kind, pictures stay out, DWG files are pending.</summary>
[Collection(ApiCollection.Name)]
public sealed class FoldersMigrationTests(ApiFactory factory)
{
    private const string Database = "erp101_folders_backfill";

    [Fact]
    public async Task Existing_component_files_move_into_one_folder_per_old_section_D6()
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
        await migrator.MigrateAsync("FileTypeRules");

        // Two components and a material; the owners themselves are left out on purpose (the migration only reads files.attachments).
        const string nodeA = "aaaaaaaa-0000-0000-0000-00000000000a";
        const string nodeB = "aaaaaaaa-0000-0000-0000-00000000000b";
        await ExecuteAsync(
            connection,
            $"""
            SET session_replication_role = replica;

            INSERT INTO files.attachments (id, owner_type, owner_id, sub_key, kind, file_name, content_type, size, storage_key, is_deleted, created_at) VALUES
              ('bbbbbbbb-0000-0000-0000-000000000001', 'bom-node', '{nodeA}', NULL, 'drawing2d', 'plan.pdf', 'application/pdf', 10, 'bom-node/a/1', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000002', 'bom-node', '{nodeA}', NULL, 'drawing2d', 'Plan.DWG', 'application/octet-stream', 10, 'bom-node/a/2', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000003', 'bom-node', '{nodeA}', NULL, 'model3d', 'part.step', 'application/octet-stream', 10, 'bom-node/a/3', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000004', 'bom-node', '{nodeA}', NULL, 'image', 'pic.png', 'image/png', 10, 'bom-node/a/4', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000005', 'bom-node', '{nodeA}', NULL, 'document', 'old.dwg', 'application/octet-stream', 10, 'bom-node/a/5', true, now()),
              ('bbbbbbbb-0000-0000-0000-000000000006', 'bom-node', '{nodeB}', NULL, 'quality', 'qc.xlsx', 'application/octet-stream', 10, 'bom-node/b/6', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000007', 'bom-node', '{nodeB}', NULL, 'document', 'notes.zip', 'application/octet-stream', 10, 'bom-node/b/7', false, now()),
              ('bbbbbbbb-0000-0000-0000-000000000008', 'material', '{nodeB}', NULL, 'document', 'card.pdf', 'application/pdf', 10, 'material/b/8', false, now());
            """);

        await migrator.MigrateAsync();

        // One folder per component and old section that has live files; the picture, the deleted file and the material's file add none.
        Assert.Equal(
            "رسم ثنائي الأبعاد|نموذج ثلاثي الأبعاد",
            await ScalarAsync(connection, $"SELECT string_agg(name, '|' ORDER BY name COLLATE \"C\") FROM files.folders WHERE owner_id = '{nodeA}' AND parent_id IS NULL AND NOT is_deleted"));
        Assert.Equal(
            "استمارة مراقبة الجودة|مستندات",
            await ScalarAsync(connection, $"SELECT string_agg(name, '|' ORDER BY name COLLATE \"C\") FROM files.folders WHERE owner_id = '{nodeB}' AND parent_id IS NULL AND NOT is_deleted"));

        // Each file sits in the folder of its kind; pictures, deleted files and other owners' files stay out.
        Assert.Equal(
            "رسم ثنائي الأبعاد,رسم ثنائي الأبعاد,نموذج ثلاثي الأبعاد,,,استمارة مراقبة الجودة,مستندات,",
            await ScalarAsync(connection, "SELECT string_agg(coalesce(f.name, ''), ',' ORDER BY a.id) FROM files.attachments a LEFT JOIN files.folders f ON f.id = a.folder_id"));

        // DWG files that are still there wait for their DXF copy; nothing else changes.
        Assert.Equal(
            "bbbbbbbb-0000-0000-0000-000000000002",
            await ScalarAsync(connection, "SELECT string_agg(id::text, ',') FROM files.attachments WHERE preview_status = 'pending'"));
        Assert.Equal("8", await ScalarAsync(connection, "SELECT count(*)::text FROM files.attachments WHERE preview_key IS NULL AND size = 10"));

        // The rows are valid for the new unique index: no two folders of a component share a name.
        Assert.Equal("4", await ScalarAsync(connection, "SELECT count(DISTINCT (owner_id, lower(name)))::text FROM files.folders"));

        // Down undoes it: no folders table, no folder column, the files keep their kind.
        await migrator.MigrateAsync("FileTypeRules");
        Assert.Equal("0", await ScalarAsync(connection, "SELECT count(*)::text FROM information_schema.tables WHERE table_schema = 'files' AND table_name = 'folders'"));
        Assert.Equal("0", await ScalarAsync(connection, "SELECT count(*)::text FROM information_schema.columns WHERE table_schema = 'files' AND table_name = 'attachments' AND column_name IN ('folder_id', 'preview_status', 'preview_key')"));
        Assert.Equal("8", await ScalarAsync(connection, "SELECT count(*)::text FROM files.attachments"));
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (await command.ExecuteScalarAsync())?.ToString();
    }
}
