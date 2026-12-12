using System.Formats.Tar;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Application.Abstractions.Storage;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Backups.BackupsApi;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Backups;

/// <summary>Spec 20 §8: restoring (S6, S7, S9, S10). Each test makes its own data; a restore resets the whole database and the files.</summary>
[Collection(BackupsCollection.Name)]
public sealed class RestoreTests(BackupApiFactory factory)
{
    private sealed record Data(Guid ProjectId, string Prefix, Guid FileId, string Key, byte[] Bytes);

    private async Task<Data> MakeDataAsync(HttpClient admin, byte seed)
    {
        var (projectId, root, prefix, _) = await CreateProjectAsync(admin);
        var bytes = Bytes(3000 + seed, seed);
        var (fileId, _, _) = await UploadedAsync(admin, "bom-node", root, $"data-{seed}.pdf", bytes);
        await using var scope = factory.Services.CreateAsyncScope();
        var key = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Attachments.AsNoTracking()
            .Where(a => a.Id == fileId).Select(a => a.StorageKey).SingleAsync();
        return new Data(projectId, prefix, fileId, key, bytes);
    }

    private async Task<HashSet<string>> BucketKeysAsync()
    {
        var storage = factory.Services.GetRequiredService<IFileStorage>();
        var keys = new HashSet<string>();
        string? token = null;
        do
        {
            var page = (await storage.ListKeysAsync(token, CancellationToken.None)).Value;
            keys.UnionWith(page.Items.Select(i => i.Key));
            token = page.NextToken;
        }
        while (token is not null);
        return keys;
    }

    [Fact]
    public async Task S6_a_restore_brings_back_the_data_and_files_of_the_backup_and_removes_what_came_after()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var a = await MakeDataAsync(admin, 11);
        var backup = await CreateReadyAsync(admin);

        var b = await MakeDataAsync(admin, 22);
        Assert.Contains(b.Key, await BucketKeysAsync());

        var since = DateTimeOffset.UtcNow;
        var response = await RestoreAsync(admin, backup.GetProperty("id").GetGuid(), backup.GetProperty("name").GetString()!);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var safetyId = (await response.JsonAsync()).GetProperty("restoreBackupId").GetGuid();

        var outcome = await WaitForRestoreAsync(anonymous, since);
        Assert.True(outcome.GetProperty("status").GetString() == "succeeded", outcome.ToString());
        Assert.Equal(safetyId, outcome.GetProperty("safetyBackupId").GetGuid());

        // Everyone signs in again, the administrator included.
        using var after = await factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await after.GetAsync(U($"/api/v1/projects/{a.ProjectId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await after.GetAsync(U($"/api/v1/projects/{b.ProjectId}"))).StatusCode);
        var download = await after.GetAsync(U($"/api/v1/files/{a.FileId}/content"));
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(a.Bytes, await download.Content.ReadAsByteArrayAsync());
        Assert.NotEqual(HttpStatusCode.OK, (await after.GetAsync(U($"/api/v1/files/{b.FileId}/content"))).StatusCode);
        var keys = await BucketKeysAsync();
        Assert.Contains(a.Key, keys);
        Assert.DoesNotContain(b.Key, keys);

        // B8: the state before the restore was kept, and it contains B.
        var list = (await (await after.GetAsync(U(BasePath))).JsonAsync()).GetProperty("items").EnumerateArray().ToList();
        var safety = list.Single(m => m.GetProperty("id").GetGuid() == safetyId);
        Assert.Equal("before-restore", safety.GetProperty("kind").GetString());
        Assert.Equal("ready", safety.GetProperty("status").GetString());
        var entries = await ReadArchiveAsync(ArchivePath(factory, safety));
        Assert.Contains("files/" + b.Key, entries.Keys);
        Assert.Equal(b.Bytes, entries["files/" + b.Key]);

        var dump = Path.Combine(Path.GetTempPath(), $"erp101-s6-{Guid.NewGuid():N}.dump");
        var sql = dump + ".sql";
        try
        {
            await File.WriteAllBytesAsync(dump, entries["database.dump"]);
            var (code, output) = await RunPgToolAsync("pg_restore", "--data-only", "--file=" + sql, dump);
            Assert.True(code == 0, output);
            var text = await File.ReadAllTextAsync(sql);
            Assert.Contains(b.Prefix + "-100", text, StringComparison.Ordinal);
            Assert.Contains(a.Prefix + "-100", text, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(dump);
            File.Delete(sql);
        }

        // The restored backup itself is still there and the system works (a new backup can be made).
        Assert.Contains(list, m => m.GetProperty("id").GetGuid() == backup.GetProperty("id").GetGuid());
        await CreateReadyAsync(after);
    }

    [Fact]
    public async Task S6b_a_restore_empties_the_database_first_so_what_a_newer_version_added_does_not_survive()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var a = await MakeDataAsync(admin, 44);
        var backup = await CreateReadyAsync(admin);

        // What a migration added after the backup would have made: a schema, a table in a module schema, one in public.
        var b = await MakeDataAsync(admin, 55);
        await ExecuteSqlAsync("CREATE SCHEMA zz_newer; CREATE TABLE zz_newer.t(id int); CREATE TABLE people.zz_extra(id int); CREATE TABLE public.zz_public(id int);");
        Assert.Equal(3L, await ScalarAsync("SELECT count(*) FROM information_schema.tables WHERE table_name IN ('t', 'zz_extra', 'zz_public') AND table_schema IN ('zz_newer', 'people', 'public')"));

        var since = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.Accepted, (await RestoreAsync(admin, backup.GetProperty("id").GetGuid(), backup.GetProperty("name").GetString()!)).StatusCode);
        var outcome = await WaitForRestoreAsync(anonymous, since);

        Assert.True(outcome.GetProperty("status").GetString() == "succeeded", outcome.ToString());
        Assert.Equal(0L, await ScalarAsync("SELECT count(*) FROM information_schema.tables WHERE table_name IN ('t', 'zz_extra', 'zz_public') AND table_schema IN ('zz_newer', 'people', 'public')"));
        Assert.Equal(0L, await ScalarAsync("SELECT count(*) FROM pg_namespace WHERE nspname = 'zz_newer'"));
        using var after = await factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await after.GetAsync(U($"/api/v1/projects/{a.ProjectId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await after.GetAsync(U($"/api/v1/projects/{b.ProjectId}"))).StatusCode);
        var keys = await BucketKeysAsync();
        Assert.Contains(a.Key, keys);
        Assert.DoesNotContain(b.Key, keys);
    }

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var connection = new Npgsql.NpgsqlConnection(factory.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new Npgsql.NpgsqlConnection(factory.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public async Task S7_during_a_restore_other_requests_get_503_and_after_it_old_tokens_are_refused()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var backup = await CreateReadyAsync(admin);

        // A second session of the same employee, with its refresh token.
        using var raw = factory.CreateClient();
        var login = await raw.PostAsJsonAsync(U("/api/v1/auth/login"), new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var oldRefresh = RefreshTokenFrom(login);
        var oldAccess = (await login.JsonAsync()).GetProperty("accessToken").GetString()!;
        raw.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", oldAccess);

        var since = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.Accepted, (await RestoreAsync(admin, backup.GetProperty("id").GetGuid(), backup.GetProperty("name").GetString()!)).StatusCode);

        HttpResponseMessage? refused = null;
        var sawActiveStatus = false;
        var statusAnsweredDuring = false;
        JsonElement outcome = default;
        var until = DateTime.UtcNow.AddSeconds(180);
        while (DateTime.UtcNow < until)
        {
            var status = await (await anonymous.GetAsync(U("/api/v1/system/maintenance"))).JsonAsync();
            if (status.GetProperty("active").GetBoolean())
            {
                sawActiveStatus = true;
                Assert.Equal("restore", status.GetProperty("operation").GetString());
                var response = await raw.GetAsync(U("/api/v1/projects"));
                if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                {
                    refused ??= response;
                    statusAnsweredDuring = true;
                }
            }
            else if (status.TryGetProperty("outcome", out var o) && o.ValueKind == JsonValueKind.Object && o.GetProperty("finishedAt").GetDateTimeOffset() >= since)
            {
                outcome = o;
                break;
            }

            await Task.Delay(20);
        }

        Assert.True(sawActiveStatus, "the maintenance status was never active");
        Assert.NotNull(refused);
        Assert.Equal("System.Maintenance", await refused!.ProblemCodeAsync());
        Assert.True(refused.Headers.RetryAfter is not null);
        Assert.True(statusAnsweredDuring);
        Assert.Equal("succeeded", outcome.GetProperty("status").GetString());

        // The health check answers during maintenance too (here: after), and the old sessions are over.
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(U("/health"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await raw.GetAsync(U("/api/v1/projects"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync(U(BasePath))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(anonymous, oldRefresh)).StatusCode);
        using var again = await factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync(U(BasePath))).StatusCode);
    }

    [Fact]
    public async Task S9_a_restore_whose_dump_is_broken_leaves_the_database_alone_and_reports_failed()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var backup = await CreateReadyAsync(admin);
        var after = await MakeDataAsync(admin, 33);

        // The archive keeps its files and manifest; its database.dump is garbage.
        var path = ArchivePath(factory, backup);
        var entries = await ReadArchiveAsync(path);
        await using (var file = File.Create(path))
        await using (var tar = new TarWriter(file, TarEntryFormat.Pax))
        {
            foreach (var (name, content) in entries)
            {
                var bytes = name == "database.dump" ? "this is not a dump"u8.ToArray() : content;
                await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(bytes) });
            }
        }

        var since = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.Accepted, (await RestoreAsync(admin, backup.GetProperty("id").GetGuid(), backup.GetProperty("name").GetString()!)).StatusCode);
        var outcome = await WaitForRestoreAsync(anonymous, since);

        Assert.Equal("failed", outcome.GetProperty("status").GetString());
        Assert.False(string.IsNullOrEmpty(outcome.GetProperty("message").GetString()));
        var status = await (await anonymous.GetAsync(U("/api/v1/system/maintenance"))).JsonAsync();
        Assert.False(status.GetProperty("active").GetBoolean());

        // The database is as it was, and nobody was signed out: the same token still works.
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/projects/{after.ProjectId}"))).StatusCode);
        Assert.Contains(after.Key, await BucketKeysAsync());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U(BasePath))).StatusCode);

        // And the system is free: another backup runs.
        await CreateReadyAsync(admin);
    }

    [Fact]
    public async Task S10_the_audit_log_after_a_restore_holds_the_restore_entry()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var backup = await CreateReadyAsync(admin);
        var id = backup.GetProperty("id").GetGuid();
        var adminId = (await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync()).GetProperty("id").GetGuid();

        var since = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.Accepted, (await RestoreAsync(admin, id, backup.GetProperty("name").GetString()!)).StatusCode);
        Assert.Equal("succeeded", (await WaitForRestoreAsync(anonymous, since)).GetProperty("status").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rows = await db.Set<AuditLogEntry>().AsNoTracking().Where(e => e.Entity == "system.backups" && e.EntityId == id).ToListAsync();
        var restored = Assert.Single(rows, r => r.After!.Contains("\"restored\"", StringComparison.Ordinal));
        Assert.Equal(adminId, restored.UserId);
        Assert.True(restored.At >= since);
        Assert.Contains("succeeded", restored.After, StringComparison.Ordinal);
    }
}
